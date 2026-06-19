using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Rendering.Universal;

namespace CuteGoreShooter
{
public partial class HUDController : MonoBehaviour
    {
        public Transform heartsRoot;
        public Image heartPrefab;
        public Sprite heartFullSprite;
        public Sprite heartEmptySprite;
        public Image progressFill;
        public Sprite progressFillSprite;
        public Text progressLabel;
        public Text bossLabel;
        public Image bossSkullIcon;
        public Sprite[] bossSkullFrames;
        public float bossSkullFramesPerSecond = 8f;
        public Transform inventoryRoot;
        public GameObject inventorySlotPrefab;
        public Text floatingTextPrefab;
        public Text bossWarningText;
        public Color progressFillColor = new Color(1f, 0.12f, 0.1f, 0.96f);
        public float progressRightIconPadding = 78f;

        private UpgradeInventory inventory;
        private readonly List<GameObject> spawnedInventorySlots = new List<GameObject>();
        private static Sprite roundedProgressSprite;
        private Coroutine bossSkullRoutine;

        private void Awake()
        {
            ConfigureProgressFill();
        }

        public void SetHearts(int current, int max, bool shield)
        {
            if (heartsRoot == null || heartPrefab == null)
            {
                return;
            }
            for (int i = heartsRoot.childCount - 1; i >= 0; i--)
            {
                Destroy(heartsRoot.GetChild(i).gameObject);
            }
            for (int i = 0; i < max; i++)
            {
                Image image = Instantiate(heartPrefab, heartsRoot);
                image.gameObject.SetActive(true);
                image.sprite = i < current
                    ? (heartFullSprite != null ? heartFullSprite : heartPrefab.sprite)
                    : (heartEmptySprite != null ? heartEmptySprite : heartPrefab.sprite);
                image.color = Color.white;
            }
            if (shield)
            {
                Image image = Instantiate(heartPrefab, heartsRoot);
                image.gameObject.SetActive(true);
                image.sprite = heartFullSprite != null ? heartFullSprite : heartPrefab.sprite;
                image.color = new Color(0.35f, 0.85f, 1f, 0.92f);
            }
        }

        public void SetProgress(float normalized)
        {
            if (progressFill != null)
            {
                ConfigureProgressFill();
                progressFill.fillAmount = Mathf.Clamp01(normalized);
                progressFill.color = progressFillSprite != null ? Color.white : progressFillColor;
            }
            if (progressLabel != null)
            {
                progressLabel.text = normalized >= 0.99f ? "BOSS" : Mathf.RoundToInt(normalized * 100f) + "%";
            }
        }

        public void BeginBossIntro()
        {
            if (bossWarningText != null)
            {
                bossWarningText.text = "BOSS WARNING";
                bossWarningText.enabled = true;
                StartCoroutine(HideBossWarning());
            }
            if (bossLabel != null)
            {
                bossLabel.enabled = true;
                bossLabel.text = "ANGRY SKULL";
                bossLabel.color = Color.red;
            }
            StartBossSkullAnimation();
        }

        private IEnumerator HideBossWarning()
        {
            yield return new WaitForSeconds(2f);
            if (bossWarningText != null) bossWarningText.enabled = false;
        }

        public void SetBossHealth(float normalized)
        {
            if (progressFill != null)
            {
                ConfigureProgressFill();
                progressFill.fillAmount = Mathf.Clamp01(normalized);
                progressFill.color = progressFillSprite != null ? Color.white : progressFillColor;
            }
            if (progressLabel != null)
            {
                progressLabel.text = "BOSS " + Mathf.CeilToInt(normalized * 100f) + "%";
            }
            if (bossSkullIcon != null)
            {
                bossSkullIcon.enabled = normalized > 0f;
                bossSkullIcon.color = Color.Lerp(new Color(1f, 0.25f, 0.25f, 1f), Color.white, Mathf.Clamp01(normalized));
            }
        }

        public void SetInventory(UpgradeInventory newInventory)
        {
            inventory = newInventory;
            RefreshInventory();
        }

        public void RefreshInventory()
        {
            if (inventoryRoot == null || inventorySlotPrefab == null || inventory == null)
            {
                return;
            }
            foreach (GameObject slot in spawnedInventorySlots)
            {
                Destroy(slot);
            }
            spawnedInventorySlots.Clear();

            IReadOnlyList<UpgradeDefinition> uniqueUpgrades = inventory.UniqueCollected;
            int uniqueCount = uniqueUpgrades.Count;
            int count = Mathf.Max(6, uniqueCount);
            GridLayoutGroup grid = inventoryRoot.GetComponent<GridLayoutGroup>();
            if (grid != null)
            {
                float cell = uniqueCount > 6 ? Mathf.Clamp(46f - (uniqueCount - 6) * 2.5f, 26f, 46f) : 46f;
                grid.cellSize = new Vector2(cell, cell);
            }

            for (int i = 0; i < count; i++)
            {
                GameObject slot = Instantiate(inventorySlotPrefab, inventoryRoot);
                slot.SetActive(true);
                spawnedInventorySlots.Add(slot);
                Image icon = slot.transform.Find("Icon")?.GetComponent<Image>();
                Text stackText = slot.transform.Find("Stack")?.GetComponent<Text>();
                if (i < uniqueCount)
                {
                    UpgradeDefinition definition = uniqueUpgrades[i];
                    if (icon != null)
                    {
                        icon.sprite = definition.InventorySprite;
                        icon.color = definition.pickupColor;
                        icon.enabled = true;
                    }
                    if (stackText != null)
                    {
                        int stack = inventory.GetStacks(definition.type);
                        stackText.text = stack > 1 ? stack.ToString() : "";
                    }
                    StartCoroutine(PopSlot(slot.transform));
                }
                else
                {
                    if (icon != null) icon.enabled = false;
                    if (stackText != null) stackText.text = "";
                }
            }
        }

        public void ShowFloatingText(string text, Color color)
        {
            if (floatingTextPrefab == null)
            {
                return;
            }
            Text instance = Instantiate(floatingTextPrefab, transform);
            instance.gameObject.SetActive(true);
            instance.text = text;
            instance.color = color;
            StartCoroutine(FloatAndFade(instance));
        }

        private void ConfigureProgressFill()
        {
            if (progressFill == null)
            {
                return;
            }

            RectTransform rect = progressFill.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(8f, 8f);
            rect.offsetMax = new Vector2(-Mathf.Max(8f, progressRightIconPadding), -8f);
            progressFill.sprite = progressFillSprite != null ? progressFillSprite : GetRoundedProgressSprite();
            progressFill.type = Image.Type.Filled;
            progressFill.fillMethod = Image.FillMethod.Horizontal;
            progressFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            progressFill.preserveAspect = false;
            progressFill.color = progressFillSprite != null ? Color.white : progressFillColor;
        }

        private static Sprite GetRoundedProgressSprite()
        {
            if (roundedProgressSprite != null)
            {
                return roundedProgressSprite;
            }

            const int width = 96;
            const int height = 24;
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "RuntimeRoundedProgressFill",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color[] pixels = new Color[width * height];
            float radius = (height - 1) * 0.5f;
            Vector2 center = new Vector2((width - 1) * 0.5f, (height - 1) * 0.5f);
            Vector2 half = new Vector2((width - 1) * 0.5f - radius, (height - 1) * 0.5f - radius);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    Vector2 q = new Vector2(Mathf.Abs(x - center.x), Mathf.Abs(y - center.y)) - half;
                    float outside = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude - radius;
                    float alpha = 1f - Mathf.SmoothStep(-1f, 1f, outside);
                    pixels[y * width + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            roundedProgressSprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            roundedProgressSprite.name = "RuntimeRoundedProgressFill";
            return roundedProgressSprite;
        }

        private IEnumerator FloatAndFade(Text text)
        {
            RectTransform rect = text.GetComponent<RectTransform>();
            Vector2 start = rect.anchoredPosition;
            float timer = 0f;
            while (timer < 1.1f)
            {
                timer += Time.unscaledDeltaTime;
                rect.anchoredPosition = start + Vector2.up * (timer * 54f);
                Color c = text.color;
                c.a = Mathf.Lerp(1f, 0f, timer / 1.1f);
                text.color = c;
                yield return null;
            }
            Destroy(text.gameObject);
        }

        private void StartBossSkullAnimation()
        {
            if (bossSkullIcon == null)
            {
                return;
            }
            bossSkullIcon.enabled = true;
            if (bossSkullFrames != null && bossSkullFrames.Length > 0 && bossSkullFrames[0] != null)
            {
                bossSkullIcon.sprite = bossSkullFrames[0];
            }
            if (bossSkullRoutine != null)
            {
                StopCoroutine(bossSkullRoutine);
            }
            bossSkullRoutine = StartCoroutine(AnimateBossSkull());
        }

        private IEnumerator AnimateBossSkull()
        {
            RectTransform rect = bossSkullIcon.rectTransform;
            Vector3 baseScale = rect.localScale;
            float frameTimer = 0f;
            int frame = 0;
            while (bossSkullIcon != null && bossSkullIcon.enabled)
            {
                float dt = Time.unscaledDeltaTime;
                frameTimer += dt * Mathf.Max(1f, bossSkullFramesPerSecond);
                if (bossSkullFrames != null && bossSkullFrames.Length > 1 && frameTimer >= 1f)
                {
                    int steps = Mathf.FloorToInt(frameTimer);
                    frameTimer -= steps;
                    frame = (frame + steps) % bossSkullFrames.Length;
                    if (bossSkullFrames[frame] != null)
                    {
                        bossSkullIcon.sprite = bossSkullFrames[frame];
                    }
                }

                float pulse = 1f + Mathf.Sin(Time.unscaledTime * 9f) * 0.075f;
                rect.localScale = baseScale * pulse;
                rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.unscaledTime * 6f) * 3f);
                yield return null;
            }
            if (rect != null)
            {
                rect.localScale = baseScale;
                rect.localRotation = Quaternion.identity;
            }
            bossSkullRoutine = null;
        }

        private IEnumerator PopSlot(Transform slot)
        {
            if (slot == null)
            {
                yield break;
            }

            Vector3 start = slot.localScale;
            float timer = 0f;
            const float duration = 0.16f;
            while (timer < duration)
            {
                timer += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(timer / duration);
                float scale = Mathf.Lerp(1.16f, 1f, t);
                if (slot != null)
                {
                    slot.localScale = start * scale;
                }
                yield return null;
            }
            if (slot != null)
            {
                slot.localScale = start;
            }
        }
    }
}
