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
public partial class LevelGenerator : MonoBehaviour
    {
        public GameObject playerPrefab;
        public GameObject bossPrefab;
        public List<GameObject> chunkPrefabs = new List<GameObject>();
        public List<UpgradeDefinition> upgradeDefinitions = new List<UpgradeDefinition>();
        public int chunkCount = 18;
        public float targetPlayableMinutes = 6.5f;
        public bool debugShortRun;
        public bool debugStartNearBoss;
        public bool forceUpgradeDrops;
        public bool invincibleDebug;
        public bool showSpawnDebugGizmos = true;
        public float chunkWidth = 24f;
        public Vector2 playerSpawn = new Vector2(1.5f, 1.3f);
        public Transform generatedRoot;
        public Sprite bossBackdropSprite;
        public Sprite bossFloorSprite;
        public int bossPaddingSegments = 3;
        public float bossTriggerLeadDistance = 10.5f;
        public float bossTriggerWidth = 5f;
        public float bossEndWallHeight = 9f;

        private readonly List<ChunkController> chunks = new List<ChunkController>();
        private float startX;
        private float bossX;
        private bool generated;
        private BossController spawnedBoss;

        public void Generate()
        {
            if (generated)
            {
                return;
            }
            generated = true;
            if (generatedRoot == null)
            {
                generatedRoot = new GameObject("GeneratedLevel").transform;
            }
            int count = debugShortRun ? Mathf.Min(5, chunkCount) : Mathf.Max(5, chunkCount);
            startX = 0f;
            bossX = count * chunkWidth + 7f;
            for (int i = 0; i < count; i++)
            {
                GameObject prefab = chunkPrefabs.Count > 0 ? chunkPrefabs[UnityEngine.Random.Range(0, chunkPrefabs.Count)] : null;
                if (prefab == null)
                {
                    continue;
                }
                GameObject chunkObject = Instantiate(prefab, new Vector3(i * chunkWidth, 0f, 0f), Quaternion.identity, generatedRoot);
                ChunkController chunk = chunkObject.GetComponent<ChunkController>();
                if (chunk != null)
                {
                    chunk.chunkIndex = i;
                    chunk.chunkWidth = chunkWidth;
                    chunk.SetUpgradeDefinitions(upgradeDefinitions);
                    chunks.Add(chunk);
                }
            }
            SpawnBossRoomPadding(count);
            SpawnEndWall(count + Mathf.Max(1, bossPaddingSegments));
            SpawnPlayer(count);
            SpawnBoss();
            if (GameManager.Instance != null)
            {
                GameManager.Instance.forceUpgradeDrops = forceUpgradeDrops;
                GameManager.Instance.invincibleDebug = invincibleDebug;
            }
        }

        private void SpawnPlayer(int count)
        {
            if (playerPrefab == null)
            {
                return;
            }
            Vector2 spawn = debugStartNearBoss ? new Vector2(Mathf.Max(2f, (count - 2) * chunkWidth), 1.3f) : playerSpawn;
            GameObject player = Instantiate(playerPrefab, spawn, Quaternion.identity);
            ForwardCameraController cameraController = ForwardCameraController.Instance;
            if (cameraController != null)
            {
                cameraController.target = player.transform;
                cameraController.ResetCamera(spawn.x);
            }
        }

        private void SpawnBoss()
        {
            if (bossPrefab == null)
            {
                Debug.LogError("LevelGenerator has no bossPrefab assigned. End wall remains active so the player cannot walk off the map.");
                return;
            }
            GameObject boss = Instantiate(bossPrefab, new Vector3(bossX, 1.65f, 0f), Quaternion.identity, generatedRoot);
            spawnedBoss = boss.GetComponent<BossController>();
            if (spawnedBoss != null)
            {
                spawnedBoss.SetUpgradeDefinitions(upgradeDefinitions);
            }
            else
            {
                Debug.LogError("Boss prefab spawned without a BossController. End wall remains active so the player cannot walk off the map.");
            }
            GameObject trigger = new GameObject("BossIntroTrigger");
            trigger.transform.SetParent(generatedRoot);
            trigger.transform.position = new Vector3(bossX - bossTriggerLeadDistance, 1.8f, 0f);
            BoxCollider2D collider = trigger.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = new Vector2(Mathf.Max(1.2f, bossTriggerWidth), 5.8f);
            BossTrigger bossTrigger = trigger.AddComponent<BossTrigger>();
            bossTrigger.boss = spawnedBoss;
        }

        private void SpawnBossRoomPadding(int startIndex)
        {
            int segments = Mathf.Max(1, bossPaddingSegments);
            Transform paddingRoot = new GameObject("BossRoomEndPadding").transform;
            paddingRoot.SetParent(generatedRoot, false);
            for (int i = 0; i < segments; i++)
            {
                float x = (startIndex + i) * chunkWidth;
                if (bossBackdropSprite != null)
                {
                    GameObject backdrop = new GameObject("BossBackdropTile_" + i);
                    backdrop.transform.SetParent(paddingRoot, false);
                    backdrop.transform.localPosition = new Vector3(x + chunkWidth * 0.5f, 2.2f, 1f);
                    backdrop.transform.localScale = new Vector3(chunkWidth, 8f, 1f);
                    SpriteRenderer renderer = backdrop.AddComponent<SpriteRenderer>();
                    renderer.sprite = bossBackdropSprite;
                    renderer.color = new Color(0.80f, 0.88f, 0.96f, 1f);
                    renderer.sortingOrder = -25;
                }

                if (bossFloorSprite != null)
                {
                    GameObject floor = new GameObject("BossFloorTile_" + i);
                    floor.transform.SetParent(paddingRoot, false);
                    floor.transform.localPosition = new Vector3(x + chunkWidth * 0.5f, -2.05f, 0f);
                    floor.transform.localScale = new Vector3(chunkWidth, 2.6f, 1f);
                    SpriteRenderer renderer = floor.AddComponent<SpriteRenderer>();
                    renderer.sprite = bossFloorSprite;
                    renderer.color = Color.white;
                    renderer.sortingOrder = -2;
                }

                GameObject groundCollider = new GameObject("BossRoomGroundCollider_" + i);
                groundCollider.layer = LayerMask.NameToLayer("Ground");
                groundCollider.transform.SetParent(paddingRoot, false);
                groundCollider.transform.localPosition = new Vector3(x + chunkWidth * 0.5f, -0.88f, 0f);
                BoxCollider2D collider = groundCollider.AddComponent<BoxCollider2D>();
                collider.size = new Vector2(chunkWidth + 0.5f, 0.82f);

                GameObject safety = new GameObject("BossRoomSafetyFloor_" + i);
                safety.layer = LayerMask.NameToLayer("Ground");
                safety.transform.SetParent(paddingRoot, false);
                safety.transform.localPosition = new Vector3(x + chunkWidth * 0.5f, -2.25f, 0f);
                BoxCollider2D safetyBox = safety.AddComponent<BoxCollider2D>();
                safetyBox.size = new Vector2(chunkWidth + 0.5f, 0.9f);
            }
        }

        private void SpawnEndWall(int segmentIndex)
        {
            Transform parent = generatedRoot != null ? generatedRoot : transform;
            GameObject wall = new GameObject("BossRoomHardEndWall");
            wall.layer = LayerMask.NameToLayer("Ground");
            wall.transform.SetParent(parent, false);
            wall.transform.localPosition = new Vector3(segmentIndex * chunkWidth + 0.35f, 1.7f, 0f);
            BoxCollider2D collider = wall.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(0.8f, Mathf.Max(4f, bossEndWallHeight));
        }

        private void Update()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                return;
            }
            float camX = cam.transform.position.x;
            foreach (ChunkController chunk in chunks)
            {
                chunk.UpdateDormancy(camX);
            }

            PlayerController2D player = GameManager.Instance != null ? GameManager.Instance.Player : null;
            if (player != null)
            {
                if (spawnedBoss != null && !spawnedBoss.IsActive && !spawnedBoss.IsDead && player.transform.position.x >= bossX - bossTriggerLeadDistance - bossTriggerWidth * 0.5f)
                {
                    spawnedBoss.Activate(player);
                }

                float normalized = Mathf.InverseLerp(startX, bossX - 10f, player.transform.position.x);
                GameManager.Instance.UpdateLevelProgress(normalized);
            }
        }

        private void OnDrawGizmos()
        {
            if (!showSpawnDebugGizmos)
            {
                return;
            }
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(new Vector3(playerSpawn.x, playerSpawn.y, 0f), Vector3.one);
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(new Vector3(bossX, 1.65f, 0f), new Vector3(2f, 4f, 1f));
        }
    }
}
