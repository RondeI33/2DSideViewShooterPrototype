# Sprite Sheet Slicer

Small local WinForms tool for manually slicing sprite sheets and exporting PNG frames with transparency.

## Requirements

- Windows
- .NET 9 SDK or runtime

## Build and Run

From the repository root:

```powershell
dotnet restore "Tools\SpriteSheetSlicer\SpriteSheetSlicer.csproj"
dotnet build "Tools\SpriteSheetSlicer\SpriteSheetSlicer.csproj" -c Release
.\Tools\SpriteSheetSlicer\bin\Release\net9.0-windows\SpriteSheetSlicer.exe
```

The app uses SkiaSharp for image loading/export. PNG, JPG, and WebP are intended to work.

## Basic Use

- `Open Image` or `Ctrl+O` loads a sprite sheet.
- Use `Generate Grid` to create starting slice rectangles.
- Click/drag rectangles to move them; drag edges or handles to resize.
- Use `Draw Rect`, `Add`, `Duplicate`, or `Delete` to manage rectangles.
- Edit `X`, `Y`, `W`, and `H` directly in the rectangle table.
- Pick a background color from the image, then adjust tolerance, edge softness, and despeckle cleanup.
- `Export All`, `Export Selected`, or `Ctrl+E` writes numbered transparent PNGs.
- `Save Project` or `Ctrl+S` saves image path, rectangles, and cleanup settings as JSON.
