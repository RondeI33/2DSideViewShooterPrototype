using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CuteGoreShooter.Tests
{
    public class CuteGoreShooterEditModeTests
    {
        [Test]
        public void BuildSettingsContainPlayableScenes()
        {
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            CollectionAssert.Contains(scenes, "Assets/Scenes/MainMenu.unity");
            CollectionAssert.Contains(scenes, "Assets/Scenes/DemoGame.unity");
        }

        [Test]
        public void CorePrefabsHaveGameplayScripts()
        {
            AssertPrefabHas("Assets/Prefabs/Player/Player.prefab", "CuteGoreShooter.PlayerController2D", "CuteGoreShooter.PlayerHealth", "CuteGoreShooter.PlayerShooter");
            AssertPrefabHas("Assets/Prefabs/Enemies/Enemy_FlyingBlob.prefab", "CuteGoreShooter.FlyingBlobEnemy", "CuteGoreShooter.UpgradeDropper");
            AssertPrefabHas("Assets/Prefabs/Enemies/Enemy_GroundGoober.prefab", "CuteGoreShooter.GroundGooberEnemy", "CuteGoreShooter.UpgradeDropper");
            AssertPrefabHas("Assets/Prefabs/Boss/Boss_AbstractMeatMachine.prefab", "CuteGoreShooter.BossController");
            AssertPrefabHas("Assets/Prefabs/Projectiles/PlayerBullet.prefab", "CuteGoreShooter.Projectile");
        }

        [Test]
        public void UpgradeDefinitionsExist()
        {
            string[] guids = AssetDatabase.FindAssets("t:CuteGoreShooter.UpgradeDefinition", new[] { "Assets/ScriptableObjects/Upgrades" });
            Assert.AreEqual(7, guids.Length);
        }

        [Test]
        public void DemoSceneHasLevelGeneratorAndHud()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/DemoGame.unity");
            Assert.IsNotNull(GameObject.Find("LevelGenerator"));
            MonoBehaviour[] behaviours = Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.IsTrue(behaviours.Any(b => b != null && b.GetType().FullName == "CuteGoreShooter.LevelGenerator"));
            Assert.IsTrue(behaviours.Any(b => b != null && b.GetType().FullName == "CuteGoreShooter.HUDController"));
            Assert.IsTrue(behaviours.Any(b => b != null && b.GetType().FullName == "CuteGoreShooter.GameManager"));
        }

        [Test]
        public void RoomChunksHaveEncounterActivator()
        {
            for (int i = 1; i <= 5; i++)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/Chunks/RoomChunk_{i}.prefab");
                Assert.IsNotNull(prefab, "Chunk prefab " + i + " is missing.");
                Component[] components = prefab.GetComponentsInChildren<Component>(true);
                Assert.IsTrue(components.Any(c => c != null && c.GetType().FullName == "CuteGoreShooter.EncounterActivator"));
            }
        }

        private static void AssertPrefabHas(string path, params string[] componentTypeNames)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNotNull(prefab, path + " is missing.");
            string[] actual = prefab.GetComponentsInChildren<Component>(true)
                .Where(c => c != null)
                .Select(c => c.GetType().FullName)
                .ToArray();
            foreach (string expected in componentTypeNames)
            {
                CollectionAssert.Contains(actual, expected, path + " should include " + expected);
            }
        }
    }
}
