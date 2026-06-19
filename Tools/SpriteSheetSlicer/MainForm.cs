using System.ComponentModel;
using System.Text.Json;
using SkiaSharp;
using DrawingColor = System.Drawing.Color;

namespace SpriteSheetSlicer;

public sealed class MainForm : Form
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly BindingList<SliceRect> _rectangles = new();
    private readonly ImageCanvas _canvas = new();
    private readonly Panel _viewport = new();
    private readonly DataGridView _rectGrid = new();
    private readonly ToolStripStatusLabel _statusLabel = new();
    private readonly ToolStripButton _drawRectButton = new("Draw Rect");
    private readonly NumericUpDown _zoomInput = new();
    private readonly NumericUpDown _columnsInput = new();
    private readonly NumericUpDown _rowsInput = new();
    private readonly NumericUpDown _marginXInput = new();
    private readonly NumericUpDown _marginYInput = new();
    private readonly NumericUpDown _spacingXInput = new();
    private readonly NumericUpDown _spacingYInput = new();
    private readonly NumericUpDown _paddingInput = new();
    private readonly TextBox _baseNameInput = new();
    private readonly CheckBox _cleanupEnabledInput = new();
    private readonly CheckBox _previewCleanupInput = new();
    private readonly Panel _colorSwatch = new();
    private readonly NumericUpDown _toleranceInput = new();
    private readonly NumericUpDown _edgeSoftnessInput = new();
    private readonly CheckBox _despeckleInput = new();
    private readonly NumericUpDown _despecklePassesInput = new();
    private readonly Label _imageLabel = new();

    private SKBitmap? _sourceImage;
    private Bitmap? _displayBitmap;
    private CleanupSettings _cleanup = new();
    private string? _imagePath;
    private string? _projectPath;
    private int _selectedIndex = -1;
    private bool _updatingGrid;
    private bool _updatingCleanupControls;
    private bool _updatingSelection;

    public MainForm()
    {
        Text = "Sprite Sheet Slicer";
        Width = 1400;
        Height = 900;
        MinimumSize = new Size(1000, 650);
        KeyPreview = true;

        _canvas.Rectangles = _rectangles;

        BuildUi();
        WireEvents();
        ApplyCleanupSettingsToControls();
        RefreshGrid();
        UpdateTitle();
        SetStatus("Open an image to start.");
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _sourceImage?.Dispose();
            _displayBitmap?.Dispose();
        }

        base.Dispose(disposing);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        Keys code = keyData & Keys.KeyCode;
        bool ctrl = (keyData & Keys.Control) == Keys.Control;
        bool shift = (keyData & Keys.Shift) == Keys.Shift;

        if (ctrl && code == Keys.O)
        {
            OpenImageDialog();
            return true;
        }

        if (ctrl && code == Keys.S)
        {
            SaveProject(false);
            return true;
        }

        if (ctrl && code == Keys.E)
        {
            ExportRectangles(false);
            return true;
        }

        if (code == Keys.Delete && !_rectGrid.IsCurrentCellInEditMode)
        {
            DeleteSelectedRectangle();
            return true;
        }

        if (code is Keys.Left or Keys.Right or Keys.Up or Keys.Down && !IsTextInputFocused())
        {
            int step = shift ? 10 : 1;
            int dx = code == Keys.Left ? -step : code == Keys.Right ? step : 0;
            int dy = code == Keys.Up ? -step : code == Keys.Down ? step : 0;
            MoveSelectedRectangle(dx, dy);
            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    private void BuildUi()
    {
        ToolStrip toolStrip = new()
        {
            GripStyle = ToolStripGripStyle.Hidden,
            ImageScalingSize = new Size(16, 16)
        };

        ToolStripButton openImageButton = new("Open Image");
        ToolStripButton loadProjectButton = new("Load Project");
        ToolStripButton saveProjectButton = new("Save Project");
        ToolStripButton exportAllButton = new("Export All");
        ToolStripButton exportSelectedButton = new("Export Selected");
        ToolStripButton addButton = new("Add");
        ToolStripButton duplicateButton = new("Duplicate");
        ToolStripButton deleteButton = new("Delete");
        ToolStripButton pickColorButton = new("Pick BG Color");

        _drawRectButton.CheckOnClick = true;

        toolStrip.Items.AddRange(
        [
            openImageButton,
            loadProjectButton,
            saveProjectButton,
            new ToolStripSeparator(),
            addButton,
            duplicateButton,
            deleteButton,
            _drawRectButton,
            new ToolStripSeparator(),
            pickColorButton,
            new ToolStripSeparator(),
            exportSelectedButton,
            exportAllButton
        ]);

        openImageButton.Click += (_, _) => OpenImageDialog();
        loadProjectButton.Click += (_, _) => LoadProjectDialog();
        saveProjectButton.Click += (_, _) => SaveProject(false);
        exportAllButton.Click += (_, _) => ExportRectangles(false);
        exportSelectedButton.Click += (_, _) => ExportRectangles(true);
        addButton.Click += (_, _) => AddDefaultRectangle();
        duplicateButton.Click += (_, _) => DuplicateSelectedRectangle();
        deleteButton.Click += (_, _) => DeleteSelectedRectangle();
        pickColorButton.Click += (_, _) => BeginColorPick();

        _viewport.Dock = DockStyle.Fill;
        _viewport.AutoScroll = true;
        _viewport.BackColor = DrawingColor.FromArgb(35, 35, 35);
        _canvas.Location = Point.Empty;
        _viewport.Controls.Add(_canvas);

        SplitContainer splitContainer = new()
        {
            Dock = DockStyle.Fill,
            SplitterWidth = 6,
            SplitterDistance = 980
        };
        splitContainer.Panel1.Controls.Add(_viewport);
        splitContainer.Panel2.Controls.Add(BuildSidePanel());

        StatusStrip statusStrip = new();
        statusStrip.Items.Add(_statusLabel);

        Controls.Add(splitContainer);
        Controls.Add(statusStrip);
        Controls.Add(toolStrip);
        toolStrip.Dock = DockStyle.Top;
        statusStrip.Dock = DockStyle.Bottom;
    }

    private Control BuildSidePanel()
    {
        FlowLayoutPanel panel = new()
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(8)
        };

        panel.Resize += (_, _) =>
        {
            foreach (Control child in panel.Controls)
            {
                child.Width = Math.Max(260, panel.ClientSize.Width - 24);
            }
        };

        panel.Controls.Add(BuildImageGroup());
        panel.Controls.Add(BuildGridGroup());
        panel.Controls.Add(BuildRectangleGroup());
        panel.Controls.Add(BuildCleanupGroup());
        panel.Controls.Add(BuildExportGroup());

        foreach (Control child in panel.Controls)
        {
            child.Width = 330;
        }

        return panel;
    }

    private Control BuildImageGroup()
    {
        GroupBox group = new()
        {
            Text = "Image",
            Height = 92
        };

        TableLayoutPanel layout = MakeTable(2, 2);
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 78));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        _imageLabel.AutoEllipsis = true;
        _imageLabel.Text = "(none)";
        _imageLabel.Dock = DockStyle.Fill;

        _zoomInput.Minimum = 0.10m;
        _zoomInput.Maximum = 8.00m;
        _zoomInput.DecimalPlaces = 2;
        _zoomInput.Increment = 0.25m;
        _zoomInput.Value = 1.00m;
        _zoomInput.Dock = DockStyle.Left;
        _zoomInput.Width = 90;

        layout.Controls.Add(new Label { Text = "File", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 0);
        layout.Controls.Add(_imageLabel, 1, 0);
        layout.Controls.Add(new Label { Text = "Zoom", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 1);
        layout.Controls.Add(_zoomInput, 1, 1);
        group.Controls.Add(layout);
        return group;
    }

    private Control BuildGridGroup()
    {
        GroupBox group = new()
        {
            Text = "Starting Grid",
            Height = 190
        };

        TableLayoutPanel layout = MakeTable(4, 4);
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));

        ConfigureIntegerInput(_columnsInput, 1, 256, 4);
        ConfigureIntegerInput(_rowsInput, 1, 256, 4);
        ConfigureIntegerInput(_marginXInput, 0, 20000, 0);
        ConfigureIntegerInput(_marginYInput, 0, 20000, 0);
        ConfigureIntegerInput(_spacingXInput, 0, 20000, 0);
        ConfigureIntegerInput(_spacingYInput, 0, 20000, 0);
        ConfigureIntegerInput(_paddingInput, 0, 20000, 0);

        Button generateButton = new() { Text = "Generate Grid", Dock = DockStyle.Fill };
        generateButton.Click += (_, _) => GenerateGrid();

        AddLabelAndControl(layout, "Cols", _columnsInput, 0, 0);
        AddLabelAndControl(layout, "Rows", _rowsInput, 2, 0);
        AddLabelAndControl(layout, "Margin X", _marginXInput, 0, 1);
        AddLabelAndControl(layout, "Margin Y", _marginYInput, 2, 1);
        AddLabelAndControl(layout, "Spacing X", _spacingXInput, 0, 2);
        AddLabelAndControl(layout, "Spacing Y", _spacingYInput, 2, 2);
        AddLabelAndControl(layout, "Padding", _paddingInput, 0, 3);
        layout.Controls.Add(generateButton, 2, 3);
        layout.SetColumnSpan(generateButton, 2);

        group.Controls.Add(layout);
        return group;
    }

    private Control BuildRectangleGroup()
    {
        GroupBox group = new()
        {
            Text = "Rectangles",
            Height = 340
        };

        TableLayoutPanel layout = new()
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(8)
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));

        _rectGrid.Dock = DockStyle.Fill;
        _rectGrid.AllowUserToAddRows = false;
        _rectGrid.AllowUserToDeleteRows = false;
        _rectGrid.MultiSelect = false;
        _rectGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _rectGrid.EditMode = DataGridViewEditMode.EditOnKeystrokeOrF2;
        _rectGrid.RowHeadersVisible = false;
        _rectGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _rectGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Index", HeaderText = "#", ReadOnly = true, FillWeight = 45 });
        _rectGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "X", HeaderText = "X" });
        _rectGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Y", HeaderText = "Y" });
        _rectGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Width", HeaderText = "W" });
        _rectGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Height", HeaderText = "H" });

        FlowLayoutPanel buttons = new()
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };
        Button addButton = new() { Text = "Add", Width = 62 };
        Button duplicateButton = new() { Text = "Dup", Width = 62 };
        Button deleteButton = new() { Text = "Delete", Width = 62 };
        Button sortButton = new() { Text = "Sort L->R", Width = 82 };
        addButton.Click += (_, _) => AddDefaultRectangle();
        duplicateButton.Click += (_, _) => DuplicateSelectedRectangle();
        deleteButton.Click += (_, _) => DeleteSelectedRectangle();
        sortButton.Click += (_, _) => SortRectanglesTopToBottom();
        buttons.Controls.AddRange([addButton, duplicateButton, deleteButton, sortButton]);

        layout.Controls.Add(_rectGrid, 0, 0);
        layout.Controls.Add(buttons, 0, 1);
        group.Controls.Add(layout);
        return group;
    }

    private Control BuildCleanupGroup()
    {
        GroupBox group = new()
        {
            Text = "Background Cleanup",
            Height = 244
        };

        TableLayoutPanel layout = MakeTable(2, 7);
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 118));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        _cleanupEnabledInput.Text = "Use on export";
        _cleanupEnabledInput.AutoSize = true;
        _previewCleanupInput.Text = "Preview";
        _previewCleanupInput.AutoSize = true;

        FlowLayoutPanel checks = new()
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };
        checks.Controls.Add(_cleanupEnabledInput);
        checks.Controls.Add(_previewCleanupInput);

        _colorSwatch.BorderStyle = BorderStyle.FixedSingle;
        _colorSwatch.Width = 54;
        _colorSwatch.Height = 22;
        _colorSwatch.BackColor = DrawingColor.FromArgb(_cleanup.BackgroundR, _cleanup.BackgroundG, _cleanup.BackgroundB);

        Button pickButton = new() { Text = "Pick from image", Dock = DockStyle.Fill };
        pickButton.Click += (_, _) => BeginColorPick();

        ConfigureIntegerInput(_toleranceInput, 0, 255, _cleanup.Tolerance);
        ConfigureIntegerInput(_edgeSoftnessInput, 0, 255, _cleanup.EdgeSoftness);
        ConfigureIntegerInput(_despecklePassesInput, 1, 3, _cleanup.DespecklePasses);
        _despeckleInput.Text = "Despeckle/cleanup";
        _despeckleInput.AutoSize = true;

        layout.Controls.Add(checks, 0, 0);
        layout.SetColumnSpan(checks, 2);
        layout.Controls.Add(new Label { Text = "BG color", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 1);
        layout.Controls.Add(_colorSwatch, 1, 1);
        layout.Controls.Add(new Label { Text = "", AutoSize = true }, 0, 2);
        layout.Controls.Add(pickButton, 1, 2);
        AddLabelAndControl(layout, "Tolerance", _toleranceInput, 0, 3);
        AddLabelAndControl(layout, "Edge softness", _edgeSoftnessInput, 0, 4);
        layout.Controls.Add(_despeckleInput, 0, 5);
        layout.SetColumnSpan(_despeckleInput, 2);
        AddLabelAndControl(layout, "Passes", _despecklePassesInput, 0, 6);

        group.Controls.Add(layout);
        return group;
    }

    private Control BuildExportGroup()
    {
        GroupBox group = new()
        {
            Text = "Export",
            Height = 124
        };

        TableLayoutPanel layout = MakeTable(2, 3);
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 88));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        _baseNameInput.Dock = DockStyle.Fill;

        FlowLayoutPanel buttons = new()
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };
        Button selectedButton = new() { Text = "Selected", Width = 86 };
        Button allButton = new() { Text = "All", Width = 86 };
        selectedButton.Click += (_, _) => ExportRectangles(true);
        allButton.Click += (_, _) => ExportRectangles(false);
        buttons.Controls.Add(selectedButton);
        buttons.Controls.Add(allButton);

        layout.Controls.Add(new Label { Text = "Base name", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 0);
        layout.Controls.Add(_baseNameInput, 1, 0);
        layout.Controls.Add(buttons, 1, 1);
        group.Controls.Add(layout);
        return group;
    }

    private void WireEvents()
    {
        _canvas.SelectionChanged += SelectRectangle;
        _canvas.RectanglesChanged += () =>
        {
            RefreshGrid();
            _canvas.Invalidate();
        };
        _canvas.RectCreated += rect => AddRectangle(rect, true);
        _canvas.ImagePixelClicked += PickBackgroundColorAt;

        _rectGrid.SelectionChanged += (_, _) =>
        {
            if (_updatingGrid || _updatingSelection || _rectGrid.SelectedRows.Count == 0)
            {
                return;
            }

            SelectRectangle(_rectGrid.SelectedRows[0].Index);
        };
        _rectGrid.CellEndEdit += (_, args) => ApplyGridRowEdit(args.RowIndex);
        _rectGrid.DataError += (_, args) => args.ThrowException = false;

        _drawRectButton.CheckedChanged += (_, _) =>
        {
            _canvas.DrawRectMode = _drawRectButton.Checked;
            SetStatus(_drawRectButton.Checked ? "Drag on the image to create a new rectangle." : "Draw rectangle mode off.");
        };

        _zoomInput.ValueChanged += (_, _) =>
        {
            _canvas.Zoom = (float)_zoomInput.Value;
            _canvas.UpdateCanvasSize();
            _canvas.Invalidate();
        };

        _cleanupEnabledInput.CheckedChanged += (_, _) => UpdateCleanupFromControls(true);
        _previewCleanupInput.CheckedChanged += (_, _) => UpdateCleanupFromControls(true);
        _colorSwatch.Click += (_, _) => PickCleanupColorDialog();
        _toleranceInput.ValueChanged += (_, _) => UpdateCleanupFromControls(true);
        _edgeSoftnessInput.ValueChanged += (_, _) => UpdateCleanupFromControls(true);
        _despeckleInput.CheckedChanged += (_, _) => UpdateCleanupFromControls(true);
        _despecklePassesInput.ValueChanged += (_, _) => UpdateCleanupFromControls(true);
    }

    private static TableLayoutPanel MakeTable(int columns, int rows)
    {
        TableLayoutPanel layout = new()
        {
            Dock = DockStyle.Fill,
            ColumnCount = columns,
            RowCount = rows,
            Padding = new Padding(8)
        };

        for (int i = 0; i < rows; i++)
        {
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        }

        return layout;
    }

    private static void ConfigureIntegerInput(NumericUpDown input, int minimum, int maximum, int value)
    {
        input.Minimum = minimum;
        input.Maximum = maximum;
        input.Value = Math.Clamp(value, minimum, maximum);
        input.DecimalPlaces = 0;
        input.Increment = 1;
        input.Dock = DockStyle.Fill;
        input.TextAlign = HorizontalAlignment.Right;
    }

    private static void AddLabelAndControl(TableLayoutPanel layout, string labelText, Control control, int column, int row)
    {
        Label label = new()
        {
            Text = labelText,
            AutoSize = true,
            Anchor = AnchorStyles.Left
        };
        layout.Controls.Add(label, column, row);
        layout.Controls.Add(control, column + 1, row);
    }

    private void OpenImageDialog()
    {
        using OpenFileDialog dialog = new()
        {
            Title = "Open sprite sheet image",
            Filter = "Image files|*.png;*.jpg;*.jpeg;*.webp;*.bmp;*.gif;*.tif;*.tiff|All files|*.*"
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            LoadImage(dialog.FileName, true);
        }
    }

    private bool LoadImage(string path, bool clearRectangles)
    {
        try
        {
            SKBitmap? decoded = SKBitmap.Decode(path);
            if (decoded == null)
            {
                throw new InvalidOperationException("The file could not be decoded as an image.");
            }

            SKBitmap image = ImageBitmapConverter.CloneBitmap(decoded);
            decoded.Dispose();

            _sourceImage?.Dispose();
            _sourceImage = image;
            _imagePath = path;
            _imageLabel.Text = path;
            _baseNameInput.Text = Path.GetFileNameWithoutExtension(path);

            if (clearRectangles)
            {
                _rectangles.Clear();
                SelectRectangle(-1);
            }

            RefreshDisplayBitmap();
            RefreshGrid();
            UpdateTitle();
            SetStatus($"Loaded {Path.GetFileName(path)} ({image.Width}x{image.Height}).");
            return true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Could not open image:\n{ex.Message}", "Open Image", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }
    }

    private void RefreshDisplayBitmap()
    {
        if (_sourceImage == null)
        {
            Bitmap? oldBitmap = _displayBitmap;
            _displayBitmap = null;
            _canvas.SetImage(null);
            oldBitmap?.Dispose();
            return;
        }

        Cursor previousCursor = Cursor;
        Cursor = Cursors.WaitCursor;
        try
        {
            Bitmap newBitmap;
            if (_cleanup.Enabled && _cleanup.PreviewCleanup)
            {
                using SKBitmap preview = CleanupProcessor.Apply(_sourceImage, _cleanup);
                newBitmap = ImageBitmapConverter.ToBitmap(preview);
            }
            else
            {
                newBitmap = ImageBitmapConverter.ToBitmap(_sourceImage);
            }

            Bitmap? oldBitmap = _displayBitmap;
            _displayBitmap = newBitmap;
            _canvas.SetImage(_displayBitmap);
            _canvas.Zoom = (float)_zoomInput.Value;
            _canvas.UpdateCanvasSize();
            oldBitmap?.Dispose();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Could not update preview:\n{ex.Message}", "Preview", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            Cursor = previousCursor;
        }
    }

    private void GenerateGrid()
    {
        if (_sourceImage == null)
        {
            MessageBox.Show(this, "Open an image first.", "Generate Grid", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (_rectangles.Count > 0)
        {
            DialogResult result = MessageBox.Show(
                this,
                "Replace existing rectangles with the generated grid?",
                "Generate Grid",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);
            if (result != DialogResult.Yes)
            {
                return;
            }
        }

        int columns = (int)_columnsInput.Value;
        int rows = (int)_rowsInput.Value;
        int marginX = (int)_marginXInput.Value;
        int marginY = (int)_marginYInput.Value;
        int spacingX = (int)_spacingXInput.Value;
        int spacingY = (int)_spacingYInput.Value;
        int padding = (int)_paddingInput.Value;

        int availableWidth = _sourceImage.Width - (marginX * 2) - (spacingX * (columns - 1));
        int availableHeight = _sourceImage.Height - (marginY * 2) - (spacingY * (rows - 1));

        if (availableWidth <= 0 || availableHeight <= 0)
        {
            MessageBox.Show(this, "Margins and spacing leave no usable image area.", "Generate Grid", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        double cellWidth = availableWidth / (double)columns;
        double cellHeight = availableHeight / (double)rows;
        if (cellWidth - (padding * 2) < 1 || cellHeight - (padding * 2) < 1)
        {
            MessageBox.Show(this, "Padding is too large for the generated cells.", "Generate Grid", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        _rectangles.Clear();
        for (int row = 0; row < rows; row++)
        {
            for (int column = 0; column < columns; column++)
            {
                int x = (int)Math.Round(marginX + (column * (cellWidth + spacingX)) + padding);
                int y = (int)Math.Round(marginY + (row * (cellHeight + spacingY)) + padding);
                int width = (int)Math.Round(cellWidth - (padding * 2));
                int height = (int)Math.Round(cellHeight - (padding * 2));
                SliceRect rect = new() { X = x, Y = y, Width = width, Height = height };
                ClampRectToImage(rect);
                _rectangles.Add(rect);
            }
        }

        SelectRectangle(_rectangles.Count > 0 ? 0 : -1);
        RefreshGrid();
        _canvas.Invalidate();
        SetStatus($"Generated {_rectangles.Count} grid rectangles.");
    }

    private void AddDefaultRectangle()
    {
        if (_sourceImage == null)
        {
            MessageBox.Show(this, "Open an image first.", "Add Rectangle", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        int defaultWidth = Math.Min(64, _sourceImage.Width);
        int defaultHeight = Math.Min(64, _sourceImage.Height);
        Point scroll = _viewport.AutoScrollPosition;
        int centerX = (int)((-scroll.X + (_viewport.ClientSize.Width / 2.0)) / Math.Max(0.01f, _canvas.Zoom));
        int centerY = (int)((-scroll.Y + (_viewport.ClientSize.Height / 2.0)) / Math.Max(0.01f, _canvas.Zoom));

        SliceRect rect = new()
        {
            X = centerX - (defaultWidth / 2),
            Y = centerY - (defaultHeight / 2),
            Width = defaultWidth,
            Height = defaultHeight
        };
        AddRectangle(rect, true);
    }

    private void AddRectangle(SliceRect rect, bool select)
    {
        ClampRectToImage(rect);
        _rectangles.Add(rect);
        if (select)
        {
            SelectRectangle(_rectangles.Count - 1);
        }

        RefreshGrid();
        _canvas.Invalidate();
        SetStatus($"Added rectangle #{_rectangles.Count:000}.");
    }

    private void DuplicateSelectedRectangle()
    {
        if (_selectedIndex < 0 || _selectedIndex >= _rectangles.Count)
        {
            return;
        }

        SliceRect rect = _rectangles[_selectedIndex].Clone();
        rect.X += 8;
        rect.Y += 8;
        AddRectangle(rect, true);
    }

    private void DeleteSelectedRectangle()
    {
        if (_selectedIndex < 0 || _selectedIndex >= _rectangles.Count)
        {
            return;
        }

        int deletedIndex = _selectedIndex;
        _rectangles.RemoveAt(_selectedIndex);
        int nextIndex = _rectangles.Count == 0 ? -1 : Math.Min(deletedIndex, _rectangles.Count - 1);
        SelectRectangle(nextIndex);
        RefreshGrid();
        _canvas.Invalidate();
        SetStatus("Deleted selected rectangle.");
    }

    private void MoveSelectedRectangle(int dx, int dy)
    {
        if (_sourceImage == null || _selectedIndex < 0 || _selectedIndex >= _rectangles.Count)
        {
            return;
        }

        SliceRect rect = _rectangles[_selectedIndex];
        rect.X += dx;
        rect.Y += dy;
        ClampRectToImage(rect);
        RefreshGrid();
        _canvas.Invalidate();
    }

    private void SortRectanglesTopToBottom()
    {
        List<SliceRect> sorted = _rectangles
            .OrderBy(rect => rect.Y)
            .ThenBy(rect => rect.X)
            .ToList();

        _rectangles.Clear();
        foreach (SliceRect rect in sorted)
        {
            _rectangles.Add(rect);
        }

        SelectRectangle(_rectangles.Count > 0 ? 0 : -1);
        RefreshGrid();
        _canvas.Invalidate();
        SetStatus("Sorted rectangles left-to-right/top-to-bottom.");
    }

    private void ClampRectToImage(SliceRect rect)
    {
        rect.Width = Math.Max(1, rect.Width);
        rect.Height = Math.Max(1, rect.Height);

        if (_sourceImage == null)
        {
            return;
        }

        rect.Width = Math.Min(rect.Width, _sourceImage.Width);
        rect.Height = Math.Min(rect.Height, _sourceImage.Height);
        rect.X = Math.Clamp(rect.X, 0, Math.Max(0, _sourceImage.Width - rect.Width));
        rect.Y = Math.Clamp(rect.Y, 0, Math.Max(0, _sourceImage.Height - rect.Height));
    }

    private void SelectRectangle(int index)
    {
        if (index < -1 || index >= _rectangles.Count)
        {
            index = -1;
        }

        _selectedIndex = index;
        _canvas.SelectedIndex = index;

        if (!_updatingGrid)
        {
            _updatingSelection = true;
            try
            {
                _rectGrid.ClearSelection();
                if (index >= 0 && index < _rectGrid.Rows.Count)
                {
                    _rectGrid.Rows[index].Selected = true;
                    _rectGrid.CurrentCell = _rectGrid.Rows[index].Cells[0];
                }
            }
            finally
            {
                _updatingSelection = false;
            }
        }

        _canvas.Invalidate();
    }

    private void RefreshGrid()
    {
        _updatingGrid = true;
        try
        {
            _rectGrid.Rows.Clear();
            for (int i = 0; i < _rectangles.Count; i++)
            {
                SliceRect rect = _rectangles[i];
                _rectGrid.Rows.Add((i + 1).ToString("000"), rect.X, rect.Y, rect.Width, rect.Height);
            }

            if (_selectedIndex >= 0 && _selectedIndex < _rectGrid.Rows.Count)
            {
                _rectGrid.Rows[_selectedIndex].Selected = true;
                _rectGrid.CurrentCell = _rectGrid.Rows[_selectedIndex].Cells[0];
            }
        }
        finally
        {
            _updatingGrid = false;
        }
    }

    private void ApplyGridRowEdit(int rowIndex)
    {
        if (_updatingGrid || rowIndex < 0 || rowIndex >= _rectangles.Count)
        {
            return;
        }

        SliceRect rect = _rectangles[rowIndex];
        if (!TryReadCellInt(rowIndex, "X", out int x) ||
            !TryReadCellInt(rowIndex, "Y", out int y) ||
            !TryReadCellInt(rowIndex, "Width", out int width) ||
            !TryReadCellInt(rowIndex, "Height", out int height))
        {
            RefreshGrid();
            return;
        }

        rect.X = x;
        rect.Y = y;
        rect.Width = width;
        rect.Height = height;
        ClampRectToImage(rect);
        RefreshGrid();
        SelectRectangle(rowIndex);
        _canvas.Invalidate();
    }

    private bool TryReadCellInt(int rowIndex, string columnName, out int value)
    {
        object? raw = _rectGrid.Rows[rowIndex].Cells[columnName].Value;
        return int.TryParse(Convert.ToString(raw), out value);
    }

    private void BeginColorPick()
    {
        if (_sourceImage == null)
        {
            MessageBox.Show(this, "Open an image first.", "Pick Background Color", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        _canvas.PickColorMode = true;
        _drawRectButton.Checked = false;
        SetStatus("Click a background pixel in the image.");
    }

    private void PickBackgroundColorAt(int x, int y)
    {
        if (_sourceImage == null)
        {
            return;
        }

        try
        {
            SKColor pixel = GetSourcePixel(x, y);
            _cleanup.BackgroundR = pixel.Red;
            _cleanup.BackgroundG = pixel.Green;
            _cleanup.BackgroundB = pixel.Blue;
            _cleanup.Enabled = true;
            _canvas.PickColorMode = false;
            ApplyCleanupSettingsToControls();
            RefreshDisplayBitmap();
            SetStatus($"Picked background color RGB({pixel.Red}, {pixel.Green}, {pixel.Blue}).");
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Could not pick color:\n{ex.Message}", "Pick Background Color", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private SKColor GetSourcePixel(int x, int y)
    {
        if (_sourceImage == null)
        {
            return default;
        }

        x = Math.Clamp(x, 0, _sourceImage.Width - 1);
        y = Math.Clamp(y, 0, _sourceImage.Height - 1);
        return _sourceImage.GetPixel(x, y);
    }

    private void PickCleanupColorDialog()
    {
        using ColorDialog dialog = new()
        {
            Color = DrawingColor.FromArgb(_cleanup.BackgroundR, _cleanup.BackgroundG, _cleanup.BackgroundB)
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            _cleanup.BackgroundR = dialog.Color.R;
            _cleanup.BackgroundG = dialog.Color.G;
            _cleanup.BackgroundB = dialog.Color.B;
            ApplyCleanupSettingsToControls();
            RefreshDisplayBitmap();
        }
    }

    private void ApplyCleanupSettingsToControls()
    {
        _updatingCleanupControls = true;
        try
        {
            _cleanupEnabledInput.Checked = _cleanup.Enabled;
            _previewCleanupInput.Checked = _cleanup.PreviewCleanup;
            _colorSwatch.BackColor = DrawingColor.FromArgb(_cleanup.BackgroundR, _cleanup.BackgroundG, _cleanup.BackgroundB);
            _toleranceInput.Value = Math.Clamp(_cleanup.Tolerance, (int)_toleranceInput.Minimum, (int)_toleranceInput.Maximum);
            _edgeSoftnessInput.Value = Math.Clamp(_cleanup.EdgeSoftness, (int)_edgeSoftnessInput.Minimum, (int)_edgeSoftnessInput.Maximum);
            _despeckleInput.Checked = _cleanup.Despeckle;
            _despecklePassesInput.Value = Math.Clamp(_cleanup.DespecklePasses, (int)_despecklePassesInput.Minimum, (int)_despecklePassesInput.Maximum);
        }
        finally
        {
            _updatingCleanupControls = false;
        }
    }

    private void UpdateCleanupFromControls(bool refreshPreview)
    {
        if (_updatingCleanupControls)
        {
            return;
        }

        _cleanup.Enabled = _cleanupEnabledInput.Checked;
        _cleanup.PreviewCleanup = _previewCleanupInput.Checked;
        _cleanup.Tolerance = (int)_toleranceInput.Value;
        _cleanup.EdgeSoftness = (int)_edgeSoftnessInput.Value;
        _cleanup.Despeckle = _despeckleInput.Checked;
        _cleanup.DespecklePasses = (int)_despecklePassesInput.Value;

        if (refreshPreview && _sourceImage != null)
        {
            RefreshDisplayBitmap();
        }
    }

    private void ExportRectangles(bool selectedOnly)
    {
        if (_sourceImage == null)
        {
            MessageBox.Show(this, "Open an image first.", "Export", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        List<int> indices = selectedOnly
            ? (_selectedIndex >= 0 ? [_selectedIndex] : [])
            : Enumerable.Range(0, _rectangles.Count).ToList();

        if (indices.Count == 0)
        {
            MessageBox.Show(this, selectedOnly ? "No rectangle is selected." : "There are no rectangles to export.", "Export", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        string baseName = MakeSafeFileName(_baseNameInput.Text);
        if (string.IsNullOrWhiteSpace(baseName))
        {
            baseName = _imagePath == null ? "Sprite" : Path.GetFileNameWithoutExtension(_imagePath);
            baseName = MakeSafeFileName(baseName);
        }

        using FolderBrowserDialog dialog = new()
        {
            Description = "Choose output folder",
            UseDescriptionForTitle = true,
            SelectedPath = _imagePath == null
                ? Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)
                : Path.GetDirectoryName(_imagePath) ?? Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        string outputFolder = dialog.SelectedPath ?? string.Empty;
        if (string.IsNullOrWhiteSpace(outputFolder))
        {
            MessageBox.Show(this, "No output folder was selected.", "Export", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        Cursor previousCursor = Cursor;
        Cursor = Cursors.WaitCursor;
        try
        {
            int exported = 0;
            for (int outputIndex = 0; outputIndex < indices.Count; outputIndex++)
            {
                SliceRect slice = _rectangles[indices[outputIndex]];
                Rectangle clamped = slice.ClampedTo(_sourceImage.Width, _sourceImage.Height);
                using SKBitmap crop = ImageBitmapConverter.CropBitmap(_sourceImage, clamped);

                if (_cleanup.Enabled)
                {
                    CleanupProcessor.ApplyInPlace(crop, _cleanup);
                }

                string outputPath = Path.Combine(outputFolder, $"{baseName}_{outputIndex + 1:000}.png");
                ImageBitmapConverter.SavePng(crop, outputPath);
                exported++;
            }

            SetStatus($"Exported {exported} PNG file(s) to {outputFolder}.");
            MessageBox.Show(this, $"Exported {exported} PNG file(s).", "Export", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Export failed:\n{ex.Message}", "Export", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            Cursor = previousCursor;
        }
    }

    private static string MakeSafeFileName(string value)
    {
        string trimmed = value.Trim();
        foreach (char invalid in Path.GetInvalidFileNameChars())
        {
            trimmed = trimmed.Replace(invalid, '_');
        }

        return trimmed;
    }

    private void SaveProject(bool saveAs)
    {
        if (saveAs || string.IsNullOrWhiteSpace(_projectPath))
        {
            using SaveFileDialog dialog = new()
            {
                Title = "Save slicer project",
                Filter = "Sprite slicer project|*.spriteslicer.json|JSON files|*.json|All files|*.*",
                FileName = _imagePath == null ? "sprite_sheet.spriteslicer.json" : $"{Path.GetFileNameWithoutExtension(_imagePath)}.spriteslicer.json"
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            _projectPath = dialog.FileName;
        }

        try
        {
            ProjectData data = new()
            {
                ImagePath = _imagePath,
                Rectangles = _rectangles.Select(rect => rect.Clone()).ToList(),
                Cleanup = _cleanup.Clone()
            };

            string json = JsonSerializer.Serialize(data, JsonOptions);
            File.WriteAllText(_projectPath, json);
            UpdateTitle();
            SetStatus($"Saved project {Path.GetFileName(_projectPath)}.");
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Could not save project:\n{ex.Message}", "Save Project", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void LoadProjectDialog()
    {
        using OpenFileDialog dialog = new()
        {
            Title = "Load slicer project",
            Filter = "Sprite slicer project|*.spriteslicer.json|JSON files|*.json|All files|*.*"
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            LoadProject(dialog.FileName);
        }
    }

    private void LoadProject(string path)
    {
        try
        {
            string json = File.ReadAllText(path);
            ProjectData? data = JsonSerializer.Deserialize<ProjectData>(json, JsonOptions);
            if (data == null)
            {
                throw new InvalidOperationException("Project file is empty or invalid.");
            }

            _cleanup = data.Cleanup ?? new CleanupSettings();
            ApplyCleanupSettingsToControls();

            _rectangles.Clear();
            _projectPath = path;

            string? imageToLoad = data.ImagePath;
            if (string.IsNullOrWhiteSpace(imageToLoad) || !File.Exists(imageToLoad))
            {
                imageToLoad = PromptForReplacementImage(data.ImagePath);
            }

            if (!string.IsNullOrWhiteSpace(imageToLoad))
            {
                LoadImage(imageToLoad, false);
            }

            foreach (SliceRect rect in data.Rectangles)
            {
                SliceRect copy = rect.Clone();
                ClampRectToImage(copy);
                _rectangles.Add(copy);
            }

            SelectRectangle(_rectangles.Count > 0 ? 0 : -1);
            RefreshGrid();
            _canvas.Invalidate();
            UpdateTitle();
            SetStatus($"Loaded project {Path.GetFileName(path)}.");
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Could not load project:\n{ex.Message}", "Load Project", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private string? PromptForReplacementImage(string? missingPath)
    {
        string message = string.IsNullOrWhiteSpace(missingPath)
            ? "The project does not contain an image path. Choose the source image?"
            : $"The project image was not found:\n{missingPath}\n\nChoose a replacement image?";

        DialogResult result = MessageBox.Show(this, message, "Load Project", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (result != DialogResult.Yes)
        {
            return null;
        }

        using OpenFileDialog dialog = new()
        {
            Title = "Choose source image",
            Filter = "Image files|*.png;*.jpg;*.jpeg;*.webp;*.bmp;*.gif;*.tif;*.tiff|All files|*.*"
        };

        return dialog.ShowDialog(this) == DialogResult.OK ? dialog.FileName : null;
    }

    private bool IsTextInputFocused()
    {
        if (_rectGrid.IsCurrentCellInEditMode)
        {
            return true;
        }

        return HasFocusedInput(this);
    }

    private static bool HasFocusedInput(Control control)
    {
        if (control.Focused && control is TextBoxBase or NumericUpDown or ComboBox)
        {
            return true;
        }

        foreach (Control child in control.Controls)
        {
            if (HasFocusedInput(child))
            {
                return true;
            }
        }

        return false;
    }

    private void UpdateTitle()
    {
        string imageName = _imagePath == null ? "No image" : Path.GetFileName(_imagePath);
        string projectName = _projectPath == null ? "Unsaved project" : Path.GetFileName(_projectPath);
        Text = $"Sprite Sheet Slicer - {imageName} - {projectName}";
    }

    private void SetStatus(string message)
    {
        _statusLabel.Text = message;
    }
}
