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
public partial class Projectile : MonoBehaviour
    {
        public ProjectileOwner owner;
        public int damage = 1;
        public float speed = 14f;
        public float life = 3f;
        public bool waveMotion;
        public float waveAmplitude = 0.18f;
        public float waveFrequency = 12f;
        public SpriteRenderer spriteRenderer;
        public TrailRenderer trail;
        public Light2D glowLight;
        public float spawnBlockerGraceTime = 0.08f;
        public string[] blockingLayerNames = { "Ground", "BulletBlocker" };
        public bool ignoreNonBlockingTriggers = true;

        private Vector2 direction = Vector2.right;
        private int pierceRemaining;
        private int bouncesRemaining;
        private float spawnTime;
        private Transform source;
        private Vector2 spawnOrigin;
        private Collider2D lastBouncedCollider;
        private float ignoreLastBounceUntil;

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (trail == null) trail = GetComponent<TrailRenderer>();
            if (glowLight == null) glowLight = GetComponentInChildren<Light2D>();
        }

        private void OnEnable()
        {
            spawnTime = Time.time;
            spawnOrigin = transform.position;
            if (trail != null)
            {
                trail.emitting = true;
                trail.Clear();
            }
        }

        private void OnDisable()
        {
            if (trail != null)
            {
                trail.emitting = false;
                trail.Clear();
            }
        }

        public void Configure(ProjectileOwner newOwner, Vector2 newDirection, float newSpeed, int newDamage, int pierce, int bounces, bool wave, Transform newSource)
        {
            owner = newOwner;
            direction = newDirection.sqrMagnitude > 0.01f ? newDirection.normalized : Vector2.right;
            speed = newSpeed;
            damage = Mathf.Max(1, newDamage);
            pierceRemaining = pierce;
            bouncesRemaining = bounces;
            waveMotion = wave;
            source = newSource;
            lastBouncedCollider = null;
            ignoreLastBounceUntil = 0f;
            spawnTime = Time.time;
            spawnOrigin = transform.position;
            transform.right = direction;
            Color color = owner == ProjectileOwner.Player
                ? new Color(0.55f, 1f, 1f, 1f)
                : owner == ProjectileOwner.Boss
                    ? new Color(0.8f, 0.35f, 1f, 1f)
                    : new Color(1f, 0.35f, 0.3f, 1f);
            if (spriteRenderer != null) spriteRenderer.color = color;
            if (glowLight != null) glowLight.color = color;
            if (trail != null)
            {
                trail.emitting = true;
                trail.Clear();
                trail.startColor = color;
                trail.endColor = new Color(color.r, color.g, color.b, 0f);
            }
        }

        private void Update()
        {
            Vector2 perp = new Vector2(-direction.y, direction.x);
            float wave = waveMotion ? Mathf.Sin((Time.time - spawnTime) * waveFrequency) * waveAmplitude : 0f;
            transform.position += (Vector3)(direction * speed * Time.deltaTime + perp * wave * Time.deltaTime);
            transform.right = direction;
            if (Time.time - spawnTime >= life)
            {
                Despawn();
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!gameObject.activeInHierarchy || IsSourceCollider(other))
            {
                return;
            }
            if (other == lastBouncedCollider && Time.time < ignoreLastBounceUntil)
            {
                return;
            }

            if (owner == ProjectileOwner.Player)
            {
                BossController boss = other.GetComponentInParent<BossController>();
                if (boss != null)
                {
                    boss.TakeDamage(damage, transform.position, direction, owner);
                    HitEnemyLikeTarget(other);
                    return;
                }

                EnemyBase enemy = other.GetComponentInParent<EnemyBase>();
                if (enemy != null)
                {
                    enemy.TakeDamage(damage, transform.position, direction, owner);
                    HitEnemyLikeTarget(other);
                    return;
                }
            }
            else
            {
                PlayerHealth player = other.GetComponentInParent<PlayerHealth>();
                if (player != null)
                {
                    player.TakeDamage(1, transform.position, direction, owner);
                    DespawnWithHit();
                    return;
                }
            }

            if (ShouldIgnoreCollider(other))
            {
                return;
            }

            if (IsBulletBlockingLayer(other.gameObject.layer))
            {
                if (Time.time - spawnTime < spawnBlockerGraceTime)
                {
                    transform.position += (Vector3)(direction * 0.18f);
                    return;
                }
                if (!TryBounce(other))
                {
                    DespawnWithHit();
                }
            }
        }

        private void HitEnemyLikeTarget(Collider2D other)
        {
            if (TryBounce(other))
            {
                return;
            }
            if (pierceRemaining > 0)
            {
                pierceRemaining--;
                AudioManager.Instance?.Play("enemy_hurt", 0.7f);
                return;
            }
            DespawnWithHit();
        }

        private bool TryBounce(Collider2D other)
        {
            if (bouncesRemaining <= 0)
            {
                return false;
            }

            Vector2 closest = other.ClosestPoint(transform.position);
            Vector2 normal = (Vector2)transform.position - closest;
            if (normal.sqrMagnitude < 0.0001f)
            {
                normal = (Vector2)transform.position - (Vector2)other.bounds.center;
            }
            if (normal.sqrMagnitude < 0.0001f)
            {
                normal = -direction;
            }

            normal.Normalize();
            direction = Vector2.Reflect(direction, normal).normalized;
            if (direction.sqrMagnitude < 0.0001f)
            {
                direction = normal;
            }

            bouncesRemaining--;
            lastBouncedCollider = other;
            ignoreLastBounceUntil = Time.time + 0.08f;
            transform.position += (Vector3)(normal * 0.14f);
            transform.right = direction;
            AudioManager.Instance?.Play("bullet_hit", 0.75f, 0.04f);
            return true;
        }

        private bool IsBulletBlockingLayer(int layer)
        {
            if (blockingLayerNames == null || blockingLayerNames.Length == 0)
            {
                return false;
            }

            string name = LayerMask.LayerToName(layer);
            for (int i = 0; i < blockingLayerNames.Length; i++)
            {
                if (name == blockingLayerNames[i])
                {
                    return true;
                }
            }
            return false;
        }

        private bool IsSourceCollider(Collider2D other)
        {
            return source != null && (other.transform == source || other.transform.IsChildOf(source));
        }

        private bool ShouldIgnoreCollider(Collider2D other)
        {
            if (other == null)
            {
                return true;
            }

            string layerName = LayerMask.LayerToName(other.gameObject.layer);
            if (layerName == "Gore" || layerName == "Pickup" || layerName == "UI" || layerName == "Ignore Raycast")
            {
                return true;
            }

            if (ignoreNonBlockingTriggers && other.isTrigger && !IsBulletBlockingLayer(other.gameObject.layer))
            {
                return true;
            }

            return !IsBulletBlockingLayer(other.gameObject.layer);
        }

        private void DespawnWithHit()
        {
            AudioManager.Instance?.Play("bullet_hit", 0.75f, 0.06f);
            Despawn();
        }

        private void Despawn()
        {
            gameObject.SetActive(false);
        }
    }
}
