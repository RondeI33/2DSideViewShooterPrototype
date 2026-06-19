#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using CuteGoreShooter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CuteGoreShooter.EditorTools
{
    public static class SingularSpriteAssignmentUtility
    {
        private const string ProcessedRoot = "Assets/GeneratedPreview/Processed";
        private const string UiHudSheetPath = ProcessedRoot + "/UI/UI_HUDMenuComponents_Sheet.png";
        private const string EnvironmentSheetPath = ProcessedRoot + "/Environment/Environment_TilesProps_Sheet.png";
        private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
        private const string DemoScenePath = "Assets/Scenes/DemoGame.unity";
        private const string PlayerBulletSpritePath = "Assets/Materials/PlayerBulletCoreSprite.png";
        private const string EnemyBulletSpritePath = "Assets/Materials/EnemyBulletCoreSprite.png";
        private const string BossBulletSpritePath = "Assets/Materials/BossBulletCoreSprite.png";

        [MenuItem("Tools/Cute Gore Shooter/Apply Singular Sprite Polish")]
        public static void ApplySingularSpritePolish()
        {
            StringBuilder report = new StringBuilder();
            ApplyManualSheetSlicing(report);
            ApplySingularImportSettings(report);
            ApplyUpgradeIcons(report);
            ApplyPlayerPrefab(report);
            ApplyEnemyPrefab("Assets/Prefabs/Enemies/Enemy_FlyingBlob.prefab", "Enemy fly", true, report);
            ApplyEnemyPrefab("Assets/Prefabs/Enemies/Enemy_GroundGoober.prefab", "Enemy land", false, report);
            ApplyBossPrefab(report);
            ApplyGameManagerPrefab(report);
            ApplyHudPrefab(report);
            ApplyProjectilePrefab("Assets/Prefabs/Projectiles/PlayerBullet.prefab", report);
            ApplyProjectilePrefab("Assets/Prefabs/Projectiles/EnemyBullet.prefab", report);
            ApplyProjectilePrefab("Assets/Prefabs/Projectiles/BossProjectile.prefab", report);
            EnsureMainMenuStartup(report);
            ApplySceneReferences(DemoScenePath, true, report);
            ApplySceneReferences(MainMenuScenePath, false, report);
            WriteDocumentation(report.ToString());
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(report.ToString());
        }

        private static void ApplyManualSheetSlicing(StringBuilder report)
        {
            MethodInfo method = typeof(CuteGoreShooterBuilder).GetMethod("ApplyManualSlicing", BindingFlags.NonPublic | BindingFlags.Static);
            if (method == null)
            {
                report.AppendLine("Sheet slicing restore skipped: builder method not found.");
                return;
            }

            try
            {
                method.Invoke(null, null);
                report.AppendLine("Sheet slicing restored for UI, environment, projectile, gore, and pickup fallback sheets.");
            }
            catch (Exception exception)
            {
                report.AppendLine("Sheet slicing restore failed: " + exception.GetBaseException().Message);
            }
        }

        private static void ApplySingularImportSettings(StringBuilder report)
        {
            int changed = 0;
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { ProcessedRoot });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string fileName = Path.GetFileNameWithoutExtension(path);
                if (fileName.IndexOf("_Sheet", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    continue;
                }

                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null)
                {
                    continue;
                }

                bool dirty = false;
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    dirty = true;
                }
                if (importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    dirty = true;
                }
                if (importer.mipmapEnabled)
                {
                    importer.mipmapEnabled = false;
                    dirty = true;
                }
                if (!importer.alphaIsTransparency)
                {
                    importer.alphaIsTransparency = true;
                    dirty = true;
                }
                if (importer.textureCompression != TextureImporterCompression.Uncompressed)
                {
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    dirty = true;
                }
                if (importer.filterMode != FilterMode.Point)
                {
                    importer.filterMode = FilterMode.Point;
                    dirty = true;
                }
                if (Mathf.Abs(importer.spritePixelsPerUnit - 100f) > 0.01f)
                {
                    importer.spritePixelsPerUnit = 100f;
                    dirty = true;
                }

                if (dirty)
                {
                    importer.SaveAndReimport();
                    changed++;
                }
            }
            report.AppendLine("Singular import settings normalized: " + changed + " texture(s).");
        }

        private static void ApplyUpgradeIcons(StringBuilder report)
        {
            foreach (UpgradeType type in Enum.GetValues(typeof(UpgradeType)))
            {
                string path = "Assets/ScriptableObjects/Upgrades/Upgrade_" + type + ".asset";
                UpgradeDefinition definition = AssetDatabase.LoadAssetAtPath<UpgradeDefinition>(path);
                if (definition == null)
                {
                    continue;
                }

                definition.pickupIcon = ResolveUpgradeIcon(type, true);
                definition.inventoryIcon = ResolveUpgradeIcon(type, false);
                if (definition.inventoryIcon != null)
                {
                    definition.icon = definition.inventoryIcon;
                }
                EditorUtility.SetDirty(definition);
                report.AppendLine("Upgrade " + type + ": pickup=" + NameOrMissing(definition.pickupIcon) + ", inventory=" + NameOrMissing(definition.inventoryIcon));
            }
        }

        private static Sprite ResolveUpgradeIcon(UpgradeType type, bool pickup)
        {
            string suffix = pickup ? "pickup" : "inventory";
            string key = string.Empty;
            switch (type)
            {
                case UpgradeType.Damage:
                    key = "Damage " + suffix;
                    break;
                case UpgradeType.ShotDelay:
                    key = "Shooting delay " + suffix;
                    break;
                case UpgradeType.Multibullet:
                    key = "Angled split " + suffix;
                    break;
                case UpgradeType.Bounce:
                    key = "Bounce " + suffix;
                    break;
                case UpgradeType.Pierce:
                    key = pickup ? "Pierce pickup" : "Pierce invenotry";
                    break;
                case UpgradeType.ExtraShot:
                    key = "Straight split " + suffix;
                    break;
                case UpgradeType.Shield:
                    key = "player block damage by getting hit into shield";
                    break;
            }

            return string.IsNullOrEmpty(key) ? null : First(ProcessedRoot, key);
        }

        private static void ApplyPlayerPrefab(StringBuilder report)
        {
            SavePrefab("Assets/Prefabs/Player/Player.prefab", root =>
            {
                PlayerController2D controller = root.GetComponent<PlayerController2D>();
                if (controller == null)
                {
                    return;
                }

                controller.idleFrames = Arr(ProcessedRoot + "/Player", "player wave");
                controller.runFrames = Arr(ProcessedRoot + "/Player", "player run right");
                controller.crouchFrames = Arr(ProcessedRoot + "/Player", "player crouch");
                controller.jumpFrames = Arr(ProcessedRoot + "/Player", "player jumping or in air");
                controller.slamFrames = Combine(Arr(ProcessedRoot + "/Player", "player slam"), Arr(ProcessedRoot + "/Player", "player activating bounce"));
                controller.ballFrames = Combine(Arr(ProcessedRoot + "/Player", "Ball transform"), Arr(ProcessedRoot + "/Player", "player transformed fully into ball mode"));
                controller.hitFrames = Arr(ProcessedRoot + "/Player", "player hit");
                controller.pickupFrames = Arr(ProcessedRoot + "/Player", "player pickup upgrade");
                controller.deathFrames = Arr(ProcessedRoot + "/Player", "Player eats star and dies");
                controller.aimFrames = BuildPlayerAimFrames(controller.aimFrames);

                SpriteRenderer renderer = root.GetComponentInChildren<SpriteRenderer>();
                if (renderer != null && controller.idleFrames.Length > 0)
                {
                    renderer.sprite = controller.idleFrames[0];
                }

                report.AppendLine("Player singular frames: idle=" + controller.idleFrames.Length + ", run=" + controller.runFrames.Length + ", crouch=" + controller.crouchFrames.Length + ", jump=" + controller.jumpFrames.Length + ", slam=" + controller.slamFrames.Length + ", hit=" + controller.hitFrames.Length + ", pickup=" + controller.pickupFrames.Length + ", death=" + controller.deathFrames.Length);
            }, report);
        }

        private static Sprite[] BuildPlayerAimFrames(Sprite[] fallback)
        {
            Sprite[] frames = fallback != null ? (Sprite[])fallback.Clone() : new Sprite[0];
            if (frames.Length < 17)
            {
                Array.Resize(ref frames, 17);
            }

            frames[0] = First(ProcessedRoot + "/Player", "Player Aim Right") ?? frames[0];
            frames[2] = First(ProcessedRoot + "/Player", "player aim up right") ?? frames[2];
            frames[8] = First(ProcessedRoot + "/Player", "player aim down") ?? frames[8];
            frames[14] = First(ProcessedRoot + "/Player", "player aim up") ?? frames[14];
            frames[16] = First(ProcessedRoot + "/Player", "Player aim down right") ?? frames[16];
            return frames;
        }

        private static void ApplyEnemyPrefab(string path, string prefix, bool flying, StringBuilder report)
        {
            SavePrefab(path, root =>
            {
                EnemyBase enemy = root.GetComponent<EnemyBase>();
                if (enemy == null)
                {
                    return;
                }

                enemy.spriteAnimator = root.GetComponent<SpriteFrameAnimator>();
                enemy.idleFrames = Arr(ProcessedRoot + "/Enemies", prefix + " idle");
                enemy.spawnFrames = Arr(ProcessedRoot + "/Enemies", prefix + (flying ? " spawn" : " Spawn"));
                enemy.shootFrames = Arr(ProcessedRoot + "/Enemies", prefix + (flying ? " shoot" : " Shoot"));
                enemy.hitFrames = Array.Empty<Sprite>();
                enemy.deathFrames = Arr(ProcessedRoot + "/Enemies", prefix + " die");

                if (enemy.spriteRenderer != null && enemy.idleFrames.Length > 0)
                {
                    enemy.spriteRenderer.sprite = enemy.idleFrames[0];
                }
                if (enemy.spriteAnimator != null && enemy.idleFrames.Length > 0)
                {
                    enemy.spriteAnimator.frames = enemy.idleFrames;
                }

                report.AppendLine(prefix + " singular frames: idle=" + enemy.idleFrames.Length + ", spawn=" + enemy.spawnFrames.Length + ", shoot=" + enemy.shootFrames.Length + ", hit=disabled, death=" + enemy.deathFrames.Length);
            }, report);
        }

        private static void ApplyBossPrefab(StringBuilder report)
        {
            SavePrefab("Assets/Prefabs/Boss/Boss_AbstractMeatMachine.prefab", root =>
            {
                BossController boss = root.GetComponent<BossController>();
                if (boss == null)
                {
                    return;
                }

                boss.spriteAnimator = root.GetComponent<SpriteFrameAnimator>();
                boss.idleFrames = Arr(ProcessedRoot + "/Boss", "bossIdle");
                boss.attackFrames = Arr(ProcessedRoot + "/Boss", "Boss Attack");
                boss.hitFrames = Array.Empty<Sprite>();
                boss.deathFrames = Arr(ProcessedRoot + "/Boss", "Boss die");

                if (boss.spriteRenderer != null && boss.idleFrames.Length > 0)
                {
                    boss.spriteRenderer.sprite = boss.idleFrames[0];
                }
                if (boss.spriteAnimator != null && boss.idleFrames.Length > 0)
                {
                    boss.spriteAnimator.frames = boss.idleFrames;
                }

                report.AppendLine("Boss singular frames: idle=" + boss.idleFrames.Length + ", attack=" + boss.attackFrames.Length + ", hit=disabled, death=" + boss.deathFrames.Length);
            }, report);
        }

        private static void ApplyGameManagerPrefab(StringBuilder report)
        {
            SavePrefab("Assets/Prefabs/Systems/GameManager.prefab", root => AssignVfx(root.GetComponent<VfxBootstrap>(), report), report);
        }

        private static void AssignVfx(VfxBootstrap vfx, StringBuilder report)
        {
            if (vfx == null)
            {
                return;
            }

            vfx.impactSprites = Array.Empty<Sprite>();
            vfx.sparkSprites = Array.Empty<Sprite>();
            vfx.muzzleFlashSprites = Array.Empty<Sprite>();
            vfx.bloodDropSprites = Arr(ProcessedRoot + "/Gore", "blood drops");
            vfx.splatSprites = Combine(Arr(ProcessedRoot + "/Gore", "blood wall splatters"), Arr(ProcessedRoot + "/Gore", "blood puddle"));
            vfx.goreSprites = Combine(Arr(ProcessedRoot + "/Gore", "meat bones eyes and flesh"), Arr(ProcessedRoot + "/Gore", "meat chunk"));
            vfx.shieldSprite = First(ProcessedRoot + "/Player", "player block damage by getting hit into shield");
            EditorUtility.SetDirty(vfx);
            report.AppendLine("VFX pools: bloodDrops=" + vfx.bloodDropSprites.Length + ", splats=" + vfx.splatSprites.Length + ", gore=" + vfx.goreSprites.Length + ", projectileImpactSprites=disabled, muzzleFlashSprites=disabled");
        }

        private static void ApplyHudPrefab(StringBuilder report)
        {
            SavePrefab("Assets/Prefabs/UI/HUD.prefab", root => AssignHudSprites(root.GetComponent<HUDController>(), report), report);
        }

        private static void AssignHudSprites(HUDController hud, StringBuilder report)
        {
            if (hud == null)
            {
                return;
            }

            hud.heartFullSprite = First(ProcessedRoot + "/UI", "Heart Full");
            hud.heartEmptySprite = First(ProcessedRoot + "/UI", "Heart empty");
            if (hud.heartPrefab != null && hud.heartFullSprite != null)
            {
                hud.heartPrefab.sprite = hud.heartFullSprite;
            }

            Sprite progressBackground = SheetSprite(UiHudSheetPath, "UI_HUDMenuComponents_Sheet_S15");
            Sprite progressFill = SheetSprite(UiHudSheetPath, "UI_HUDMenuComponents_Sheet_S14");
            hud.progressFillSprite = progressFill;
            if (hud.progressFill != null)
            {
                hud.progressFill.sprite = progressFill;
                hud.progressFill.type = Image.Type.Filled;
                hud.progressFill.fillMethod = Image.FillMethod.Horizontal;
                hud.progressFill.fillOrigin = (int)Image.OriginHorizontal.Left;
                hud.progressFill.color = progressFill != null ? Color.white : hud.progressFillColor;

                Image background = hud.progressFill.transform.parent != null ? hud.progressFill.transform.parent.GetComponent<Image>() : null;
                if (background != null && progressBackground != null)
                {
                    background.sprite = progressBackground;
                    background.type = Image.Type.Simple;
                    background.color = Color.white;
                    background.preserveAspect = false;
                    EditorUtility.SetDirty(background);
                }
                EditorUtility.SetDirty(hud.progressFill);
            }

            hud.bossSkullFrames = Arr(ProcessedRoot + "/UI", "Skull lit up");
            if (hud.bossSkullIcon == null)
            {
                Transform parent = hud.progressFill != null ? hud.progressFill.transform.parent : hud.transform;
                GameObject go = new GameObject("BossSkullIcon", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(parent, false);
                RectTransform rect = go.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(1f, 0.5f);
                rect.anchorMax = new Vector2(1f, 0.5f);
                rect.anchoredPosition = new Vector2(-39f, 0f);
                rect.sizeDelta = new Vector2(64f, 64f);
                hud.bossSkullIcon = go.GetComponent<Image>();
            }
            hud.bossSkullIcon.sprite = hud.bossSkullFrames.Length > 0 ? hud.bossSkullFrames[0] : null;
            hud.bossSkullIcon.enabled = false;
            hud.bossSkullIcon.preserveAspect = true;
            EditorUtility.SetDirty(hud);
            report.AppendLine("HUD sprites: heartFull=" + NameOrMissing(hud.heartFullSprite) + ", heartEmpty=" + NameOrMissing(hud.heartEmptySprite) + ", progressFill=" + NameOrMissing(progressFill) + ", progressBackground=" + NameOrMissing(progressBackground) + ", bossSkullFrames=" + hud.bossSkullFrames.Length);
        }

        private static void ApplyProjectilePrefab(string path, StringBuilder report)
        {
            SavePrefab(path, root =>
            {
                Projectile projectile = root.GetComponent<Projectile>();
                if (projectile == null)
                {
                    return;
                }
                projectile.blockingLayerNames = new[] { "Ground", "BulletBlocker" };
                projectile.ignoreNonBlockingTriggers = true;
                SpriteRenderer renderer = root.GetComponent<SpriteRenderer>();
                if (renderer != null)
                {
                    Sprite sprite = null;
                    if (path.IndexOf("EnemyBullet", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        sprite = AssetDatabase.LoadAssetAtPath<Sprite>(EnemyBulletSpritePath);
                    }
                    else if (path.IndexOf("BossProjectile", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        sprite = AssetDatabase.LoadAssetAtPath<Sprite>(BossBulletSpritePath);
                    }
                    else if (path.IndexOf("PlayerBullet", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        sprite = AssetDatabase.LoadAssetAtPath<Sprite>(PlayerBulletSpritePath);
                    }

                    if (sprite != null)
                    {
                        renderer.sprite = sprite;
                    }
                    renderer.color = Color.white;
                    EditorUtility.SetDirty(renderer);
                }
            }, report);
        }

        private static void ApplySceneReferences(string scenePath, bool demoScene, StringBuilder report)
        {
            Scene scene = EditorSceneManager.OpenScene(scenePath);
            RepairSceneMenuReferences(report);
            RepairSettingsPanels(report);
            if (demoScene)
            {
                LevelGenerator generator = UnityEngine.Object.FindFirstObjectByType<LevelGenerator>();
                if (generator != null)
                {
                    generator.bossBackdropSprite = SheetSpriteAt(EnvironmentSheetPath, 0);
                    generator.bossFloorSprite = SheetSpriteAt(EnvironmentSheetPath, 16);
                    generator.bossPaddingSegments = 3;
                    generator.bossTriggerLeadDistance = 10.5f;
                    generator.bossTriggerWidth = 5f;
                    generator.bossEndWallHeight = 9f;
                    EditorUtility.SetDirty(generator);
                }

                AssignVfx(UnityEngine.Object.FindFirstObjectByType<VfxBootstrap>(), report);
                AssignHudSprites(UnityEngine.Object.FindFirstObjectByType<HUDController>(), report);
            }

            RectTransform[] rects = UnityEngine.Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (RectTransform rect in rects)
            {
                if (rect.name.Contains("SettingsPanel"))
                {
                    rect.sizeDelta = new Vector2(760f, 560f);
                    EditorUtility.SetDirty(rect);
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            report.AppendLine("Updated scene " + scenePath);
        }

        private static void EnsureMainMenuStartup(StringBuilder report)
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainMenuScenePath, true),
                new EditorBuildSettingsScene(DemoScenePath, true)
            };
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(MainMenuScenePath);
            report.AppendLine("Startup flow: MainMenu is build index 0 and editor Play Mode start scene.");
        }

        private static void RepairSceneMenuReferences(StringBuilder report)
        {
            SceneFlowManager flow = UnityEngine.Object.FindFirstObjectByType<SceneFlowManager>();
            foreach (MenuController menu in UnityEngine.Object.FindObjectsByType<MenuController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (menu.flow == null)
                {
                    menu.flow = flow != null ? flow : menu.GetComponent<SceneFlowManager>();
                    EditorUtility.SetDirty(menu);
                }
            }

            foreach (GameManager manager in UnityEngine.Object.FindObjectsByType<GameManager>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (manager.flow == null)
                {
                    manager.flow = manager.GetComponent<SceneFlowManager>() ?? flow;
                    EditorUtility.SetDirty(manager);
                }
            }
        }

        private static void RepairSettingsPanels(StringBuilder report)
        {
            int repairedPanels = 0;
            int repairedToggles = 0;
            foreach (SettingsUIController settings in UnityEngine.Object.FindObjectsByType<SettingsUIController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                EnsureSettingsBackButton(settings);
                repairedPanels++;

                repairedToggles += RepairSettingsToggle(settings.vSyncToggle);
                repairedToggles += RepairSettingsToggle(settings.fullscreenToggle);
                EditorUtility.SetDirty(settings);
            }

            report.AppendLine("Settings UI repaired: panels=" + repairedPanels + ", toggles=" + repairedToggles + ".");
        }

        private static int RepairSettingsToggle(Toggle toggle)
        {
            if (toggle == null)
            {
                return 0;
            }

            RepairToggleVisual(toggle);
            return 1;
        }

        private static void EnsureSettingsBackButton(SettingsUIController settings)
        {
            if (settings == null)
            {
                return;
            }

            Button button = settings.backButton;
            Transform existing = settings.transform.Find("BackButton");
            if (button == null && existing != null)
            {
                button = existing.GetComponent<Button>();
            }

            if (button == null)
            {
                GameObject go = new GameObject("BackButton", typeof(RectTransform), typeof(Image), typeof(Button));
                go.transform.SetParent(settings.transform, false);
                RectTransform rect = go.GetComponent<RectTransform>();
                Anchor(rect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -244f), new Vector2(190f, 44f));
                Image image = go.GetComponent<Image>();
                image.sprite = SheetSprite(UiHudSheetPath, "UI_HUDMenuComponents_Sheet_S13") ?? SheetSpriteAt(UiHudSheetPath, 13);
                image.color = Color.white;
                button = go.GetComponent<Button>();
                GameObject label = new GameObject("Label", typeof(RectTransform), typeof(Text));
                label.transform.SetParent(go.transform, false);
                Stretch(label.GetComponent<RectTransform>(), 2f);
                Text text = label.GetComponent<Text>();
                text.text = "Back";
                text.font = BuiltinFont();
                text.fontSize = 22;
                text.alignment = TextAnchor.MiddleCenter;
                text.color = Color.white;
                text.resizeTextForBestFit = true;
                text.resizeTextMinSize = 12;
                text.resizeTextMaxSize = 22;
            }

            settings.backButton = button;
            EditorUtility.SetDirty(button);
        }

        private static void RepairToggleVisual(Toggle toggle)
        {
            if (toggle == null)
            {
                return;
            }

            Image image = toggle.GetComponent<Image>();
            if (image == null)
            {
                image = toggle.gameObject.AddComponent<Image>();
            }

            Sprite offSprite = SheetSprite(UiHudSheetPath, "UI_HUDMenuComponents_Sheet_S45") ?? SheetSpriteAt(UiHudSheetPath, 45);
            Sprite onSprite = SheetSprite(UiHudSheetPath, "UI_HUDMenuComponents_Sheet_S46") ?? SheetSpriteAt(UiHudSheetPath, 46) ?? offSprite;
            ToggleSpriteSwap swap = toggle.GetComponent<ToggleSpriteSwap>();
            if (swap == null)
            {
                swap = toggle.gameObject.AddComponent<ToggleSpriteSwap>();
            }
            swap.toggle = toggle;
            swap.targetImage = image;
            swap.offSprite = offSprite;
            swap.onSprite = onSprite;

            RectTransform rect = toggle.GetComponent<RectTransform>();
            if (rect != null)
            {
                rect.sizeDelta = new Vector2(42f, 34f);
            }

            if (toggle.graphic != null && toggle.graphic != image)
            {
                toggle.graphic.gameObject.SetActive(false);
            }
            toggle.graphic = null;
            toggle.targetGraphic = image;
            swap.Apply();
            EditorUtility.SetDirty(toggle);
            EditorUtility.SetDirty(image);
            EditorUtility.SetDirty(swap);
        }

        private static Font BuiltinFont()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }
            return font;
        }

        private static void Anchor(RectTransform rect, Vector2 min, Vector2 max, Vector2 anchoredPosition, Vector2 sizeDelta)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = sizeDelta;
        }

        private static void Stretch(RectTransform rect, float inset)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }

        private static Sprite SheetSprite(string path, string spriteName)
        {
            List<Sprite> sprites = SheetSprites(path);
            foreach (Sprite sprite in sprites)
            {
                if (string.Equals(sprite.name, spriteName, StringComparison.OrdinalIgnoreCase))
                {
                    return sprite;
                }
            }
            return null;
        }

        private static Sprite SheetSpriteAt(string path, int sheetIndex)
        {
            List<Sprite> sprites = SheetSprites(path);
            foreach (Sprite sprite in sprites)
            {
                if (ExtractSheetIndex(sprite.name) == sheetIndex)
                {
                    return sprite;
                }
            }

            return sheetIndex >= 0 && sheetIndex < sprites.Count ? sprites[sheetIndex] : null;
        }

        private static List<Sprite> SheetSprites(string path)
        {
            List<Sprite> sprites = new List<Sprite>();
            foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                Sprite sprite = asset as Sprite;
                if (sprite != null)
                {
                    sprites.Add(sprite);
                }
            }

            if (sprites.Count == 0)
            {
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite != null)
                {
                    sprites.Add(sprite);
                }
            }

            sprites.Sort(CompareSpriteNamesNaturally);
            return sprites;
        }

        private static int CompareSpriteNamesNaturally(Sprite a, Sprite b)
        {
            int indexA = ExtractSheetIndex(a.name);
            int indexB = ExtractSheetIndex(b.name);
            if (indexA != indexB)
            {
                return indexA.CompareTo(indexB);
            }
            return string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase);
        }

        private static int ExtractSheetIndex(string name)
        {
            int markerIndex = name.LastIndexOf("_S", StringComparison.OrdinalIgnoreCase);
            if (markerIndex >= 0 && markerIndex + 2 < name.Length && int.TryParse(name.Substring(markerIndex + 2), out int index))
            {
                return index;
            }
            return int.MaxValue;
        }

        private static void SavePrefab(string path, Action<GameObject> mutate, StringBuilder report)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            if (root == null)
            {
                report.AppendLine("Missing prefab " + path);
                return;
            }

            mutate(root);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
            report.AppendLine("Saved prefab " + path);
        }

        private static Sprite[] Arr(string folder, string contains)
        {
            return NamedSprites(folder, contains).ToArray();
        }

        private static Sprite First(string folder, string contains)
        {
            List<Sprite> sprites = NamedSprites(folder, contains);
            return sprites.Count > 0 ? sprites[0] : null;
        }

        private static List<Sprite> NamedSprites(string folder, string contains)
        {
            List<string> paths = new List<string>();
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { folder });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string fileName = Path.GetFileNameWithoutExtension(path);
                if (fileName.IndexOf(contains, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    paths.Add(path);
                }
            }

            paths.Sort(CompareAssetNamesNaturally);

            List<Sprite> sprites = new List<Sprite>();
            foreach (string path in paths)
            {
                string fileName = Path.GetFileNameWithoutExtension(path);
                if (fileName.IndexOf("_Sheet", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                    if (sprite != null)
                    {
                        sprites.Add(sprite);
                    }
                    continue;
                }

                bool foundSubSprite = false;
                foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    Sprite sprite = asset as Sprite;
                    if (sprite == null)
                    {
                        continue;
                    }
                    sprites.Add(sprite);
                    foundSubSprite = true;
                }

                if (!foundSubSprite)
                {
                    Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                    if (sprite != null)
                    {
                        sprites.Add(sprite);
                    }
                }
            }
            return sprites;
        }

        private static Sprite[] Combine(params Sprite[][] arrays)
        {
            List<Sprite> combined = new List<Sprite>();
            foreach (Sprite[] array in arrays)
            {
                if (array == null)
                {
                    continue;
                }
                combined.AddRange(array);
            }
            return combined.ToArray();
        }

        private static int CompareAssetNamesNaturally(string a, string b)
        {
            string nameA = Path.GetFileNameWithoutExtension(a);
            string nameB = Path.GetFileNameWithoutExtension(b);
            string baseA = StripDuplicateSuffix(nameA, out int indexA);
            string baseB = StripDuplicateSuffix(nameB, out int indexB);
            int baseCompare = string.Compare(baseA, baseB, StringComparison.OrdinalIgnoreCase);
            if (baseCompare != 0)
            {
                return baseCompare;
            }
            int indexCompare = indexA.CompareTo(indexB);
            return indexCompare != 0 ? indexCompare : string.Compare(nameA, nameB, StringComparison.OrdinalIgnoreCase);
        }

        private static string StripDuplicateSuffix(string name, out int index)
        {
            index = 0;
            int close = name.LastIndexOf(')');
            int open = name.LastIndexOf('(');
            if (open >= 0 && close == name.Length - 1 && open < close)
            {
                string number = name.Substring(open + 1, close - open - 1);
                if (int.TryParse(number, out index))
                {
                    return name.Substring(0, open).TrimEnd();
                }
            }
            return name;
        }

        private static string NameOrMissing(UnityEngine.Object obj)
        {
            return obj != null ? obj.name : "missing";
        }

        private static void WriteDocumentation(string report)
        {
            string folder = "Assets/Documentation";
            if (!AssetDatabase.IsValidFolder(folder))
            {
                AssetDatabase.CreateFolder("Assets", "Documentation");
            }
            string text = "# Singular Sprite Integration Report\n\n" +
                "Generated by `Tools/Cute Gore Shooter/Apply Singular Sprite Polish`.\n\n" +
                "Singular PNGs under `Assets/GeneratedPreview/Processed` are preferred for explicit player, enemy, boss, gore, UI, and upgrade visuals. The environment tiles, progress bar, boss health bar, and gore/pickup variant sheets remain sheet-based where no singular replacements exist. Projectile impact and muzzle flash sprite VFX are disabled until matching authored art exists.\n\n" +
                "Variant handling:\n" +
                "- `blood drops`, `blood puddle`, `blood wall splatters`, `meat bones eyes and flesh`, and `meat chunk` files are random variants, not animations.\n" +
                "- Enemy and boss damage-hit sprite frames are intentionally disabled; damage uses tint, squash/stretch, sound, and hit stop/shake where appropriate instead of projectile particles.\n" +
                "- Enemy, boss, and player state files with action names like idle, run, shoot, spawn, die, pickup, jump, and slam are assigned as animations where they read cleanly.\n" +
                "- Upgrade `pickup` and `inventory` files are assigned separately when both exist.\n\n" +
                "Last assignment output:\n\n```text\n" + report + "```\n";
            File.WriteAllText("Assets/Documentation/SingularSpriteIntegrationReport.md", text);
            AssetDatabase.ImportAsset("Assets/Documentation/SingularSpriteIntegrationReport.md");
        }
    }
}
#endif
