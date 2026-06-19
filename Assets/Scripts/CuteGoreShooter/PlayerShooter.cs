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
public partial class PlayerShooter : MonoBehaviour
    {
        public Transform muzzle;
        public string projectilePoolKey = "PlayerBullet";
        public float baseFireDelay = 0.25f;
        public float baseBulletSpeed = 13.6f;
        public int baseDamage = 1;
        public float bulletScalePerDamageStack = 0.1f;
        public float baseProjectileScale = 0.92f;
        public float muzzleForwardOffset = 0.68f;
        public float muzzleVerticalOffset = 0.24f;
        public float sideShotAngle = 13f;
        public float parallelShotOffset = 0.18f;

        private float nextFireTime;
        private Vector2 lastAim = Vector2.right;
        private Camera mainCamera;
        private UpgradeInventory inventory;
        private PlayerController2D controller;
        private PlayerAimController aimController;

        private void Awake()
        {
            mainCamera = Camera.main;
            inventory = GetComponent<UpgradeInventory>();
            controller = GetComponent<PlayerController2D>();
            aimController = GetComponent<PlayerAimController>();
        }

        private void Update()
        {
            if (mainCamera == null)
            {
                mainCamera = Camera.main;
            }

            if (GameManager.Instance != null && GameManager.Instance.GameplayInputLocked)
            {
                return;
            }

            Vector2 aim = ResolveAimDirection();
            if (aim.sqrMagnitude > 0.01f)
            {
                lastAim = QuantizeIfNeeded(aim.normalized);
            }

            if (SimpleInput.ShootHeld() && Time.time >= nextFireTime)
            {
                Fire(lastAim);
            }
        }

        private Vector2 ResolveAimDirection()
        {
            if (aimController != null)
            {
                return aimController.CurrentAimDirection;
            }

            SettingsManager settings = SettingsManager.Ensure();
            if (settings.aimMode == AimMode.FreeAim)
            {
                Vector2 free = SimpleInput.FreeAimWorldDirection(mainCamera, transform.position);
                if (free.sqrMagnitude > 0.01f)
                {
                    return free;
                }
            }

            Vector2 move = SimpleInput.Move();
            if (move.sqrMagnitude > 0.05f)
            {
                return move.normalized;
            }
            return lastAim;
        }

        private Vector2 QuantizeIfNeeded(Vector2 aim)
        {
            if (SettingsManager.Ensure().aimMode == AimMode.FreeAim)
            {
                return aim;
            }

            float x = Mathf.Abs(aim.x) > 0.28f ? Mathf.Sign(aim.x) : 0f;
            float y = Mathf.Abs(aim.y) > 0.28f ? Mathf.Sign(aim.y) : 0f;
            Vector2 q = new Vector2(x, y);
            return q.sqrMagnitude > 0f ? q.normalized : lastAim;
        }

        private void Fire(Vector2 aim)
        {
            if (aim.sqrMagnitude < 0.01f)
            {
                aim = Vector2.right;
            }
            int damageStacks = inventory != null ? inventory.GetStacks(UpgradeType.Damage) : 0;
            int damage = baseDamage + damageStacks;
            float delayMultiplier = inventory != null ? inventory.FireDelayMultiplier : 1f;
            float delay = Mathf.Max(0.075f, baseFireDelay * delayMultiplier);
            nextFireTime = Time.time + delay;

            List<ShotSpec> shots = BuildShotPattern(aim);
            foreach (ShotSpec spec in shots)
            {
                SpawnBullet(spec.direction, spec.offset, damage, damageStacks);
            }

            controller?.PulseVisual(new Vector2(1.08f, 0.92f), 0.08f);
            AudioManager.Instance?.Play(damageStacks > 0 ? "shoot_heavy" : "shoot", 1f, 0.05f);
        }

        private List<ShotSpec> BuildShotPattern(Vector2 aim)
        {
            List<ShotSpec> shots = new List<ShotSpec> { new ShotSpec(aim, Vector2.zero) };
            int projectileCap = inventory != null ? Mathf.Max(0, inventory.effectiveProjectileCap) : 5;
            int multibullet = inventory != null ? Mathf.Min(projectileCap, inventory.GetStacks(UpgradeType.Multibullet)) : 0;
            int extra = inventory != null ? Mathf.Min(projectileCap, inventory.GetStacks(UpgradeType.ExtraShot)) : 0;
            for (int i = 0; i < multibullet; i++)
            {
                int ring = (i / 2) + 1;
                float sign = i % 2 == 0 ? 1f : -1f;
                float angle = sideShotAngle * ring * sign;
                shots.Add(new ShotSpec(Rotate(aim, angle), Vector2.zero));
            }

            Vector2 perp = new Vector2(-aim.y, aim.x);
            for (int i = 0; i < extra; i++)
            {
                int lane = (i / 2) + 1;
                float sign = i % 2 == 0 ? 1f : -1f;
                shots.Add(new ShotSpec(aim, perp * parallelShotOffset * lane * sign));
            }
            return shots;
        }

        private void SpawnBullet(Vector2 direction, Vector2 offset, int damage, int damageStacks)
        {
            Vector2 normalized = direction.sqrMagnitude > 0.01f ? direction.normalized : Vector2.right;
            Vector2 muzzleBase = muzzle != null
                ? (Vector2)muzzle.position
                : (Vector2)transform.position + normalized * muzzleForwardOffset + Vector2.up * muzzleVerticalOffset;
            muzzleBase += normalized * 0.12f;
            Vector3 origin = muzzleBase + offset;
            Quaternion rotation = Quaternion.FromToRotation(Vector3.right, normalized);
            GameObject go = PoolManager.Instance != null
                ? PoolManager.Instance.Spawn(projectilePoolKey, origin, rotation)
                : null;
            if (go == null)
            {
                return;
            }
            Projectile projectile = go.GetComponent<Projectile>();
            if (projectile != null)
            {
                int pierce = inventory != null ? inventory.GetStacks(UpgradeType.Pierce) : 0;
                int bounce = inventory != null ? inventory.GetStacks(UpgradeType.Bounce) : 0;
                projectile.Configure(ProjectileOwner.Player, direction, baseBulletSpeed, damage, pierce, bounce, false, transform);
                projectile.transform.localScale = Vector3.one * (baseProjectileScale + damageStacks * bulletScalePerDamageStack);
            }
        }

        private static Vector2 Rotate(Vector2 vector, float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(radians);
            float sin = Mathf.Sin(radians);
            return new Vector2(vector.x * cos - vector.y * sin, vector.x * sin + vector.y * cos).normalized;
        }

        private readonly struct ShotSpec
        {
            public readonly Vector2 direction;
            public readonly Vector2 offset;

            public ShotSpec(Vector2 direction, Vector2 offset)
            {
                this.direction = direction;
                this.offset = offset;
            }
        }
    }
}
