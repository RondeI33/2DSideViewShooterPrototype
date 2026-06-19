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
public static class VfxUtility
    {
        public static GameObject splatPrefab;
        public static GameObject particlePrefab;
        public static Sprite[] impactSprites = Array.Empty<Sprite>();
        public static Sprite[] bloodDropSprites = Array.Empty<Sprite>();
        public static Sprite[] splatSprites = Array.Empty<Sprite>();
        public static Sprite[] goreSprites = Array.Empty<Sprite>();
        public static Sprite[] sparkSprites = Array.Empty<Sprite>();
        public static Sprite[] muzzleFlashSprites = Array.Empty<Sprite>();
        public static Sprite shieldSprite;

        public static void SpawnBurst(Vector2 position, Color color, int count)
        {
            SpawnBurst(position, color, count, impactSprites, 1.5f, 5f, 0.65f, 1.25f, 0.7f, 1.3f);
        }

        public static void SpawnImpact(Vector2 position, Color color, int count)
        {
            // Bullet and damage impacts intentionally stay quiet unless bespoke art exists.
        }

        public static void SpawnProjectileImpact(Vector2 position, Color color, Sprite projectileSprite, Vector2 incomingDirection, int count)
        {
            // No fallback projectile particles: bad art is worse than no extra effect here.
        }

        public static void SpawnGoreBurst(Vector2 position, int count)
        {
            SpawnBurst(position, new Color(0.92f, 0.08f, 0.05f, 1f), count, goreSprites, 2.4f, 7.2f, 1.45f, 2.7f, 1.3f, 2.6f);
            SpawnBurst(position, new Color(0.95f, 0.02f, 0.03f, 1f), Mathf.Max(3, count / 2), bloodDropSprites, 1.8f, 5.4f, 0.9f, 1.9f, 0.8f, 1.5f);
        }

        public static void SpawnPickupSparkle(Vector2 position, Color color)
        {
            SpawnBurst(position, color, 10, sparkSprites.Length > 0 ? sparkSprites : impactSprites, 1.1f, 3.8f, 0.2f, 0.7f, 0.45f, 0.9f);
        }

        public static void SpawnShieldPulse(Vector2 position, Color color, float scale = 1.3f)
        {
            Sprite sprite = shieldSprite != null ? shieldSprite : Pick(sparkSprites);
            SpawnTransientSprite(position, sprite, color, 0f, 0.18f, 0.45f * scale, 1.65f * scale);
            SpawnBurst(position, color, 8, sparkSprites.Length > 0 ? sparkSprites : impactSprites, 1.2f, 4.2f, 0.15f, 0.4f, 0.35f, 0.7f);
        }

        public static void SpawnMuzzleFlash(Vector2 position, Vector2 direction, Color color, float scale = 1f)
        {
            // Disabled until there are authored muzzle sprites that match the rest of the art.
        }

        public static void SpawnSplat(Vector2 position, Color color, float life)
        {
            if (splatPrefab == null)
            {
                SpawnTransientSprite(position, Pick(splatSprites), color, UnityEngine.Random.Range(0f, 360f), life, 0.85f, 1f);
                return;
            }

            GameObject go = UnityEngine.Object.Instantiate(splatPrefab, position, Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(0f, 360f)));
            SpriteRenderer renderer = go.GetComponentInChildren<SpriteRenderer>();
            if (renderer != null)
            {
                Sprite sprite = Pick(splatSprites);
                if (sprite != null)
                {
                    renderer.sprite = sprite;
                }

                renderer.color = color;
                go.transform.localScale = Vector3.one * UnityEngine.Random.Range(0.65f, 1.25f);
            }
            SetNonBlockingVfxLayer(go);
            UnityEngine.Object.Destroy(go, life);
        }

        private static void SpawnBurst(Vector2 position, Color color, int count, Sprite[] sprites, float minSpeed, float maxSpeed, float minGravity, float maxGravity, float minLife, float maxLife)
        {
            SpawnDirectedBurst(position, color, count, sprites, minSpeed, maxSpeed, minGravity, maxGravity, minLife, maxLife, Vector2.zero, 0f, 0.82f, 1.18f, null);
        }

        private static void SpawnDirectedBurst(Vector2 position, Color color, int count, Sprite[] sprites, float minSpeed, float maxSpeed, float minGravity, float maxGravity, float minLife, float maxLife, Vector2 biasDirection, float biasWeight, float minScale, float maxScale, Sprite fallbackSprite)
        {
            if (particlePrefab == null)
            {
                return;
            }
            if ((sprites == null || sprites.Length == 0) && fallbackSprite == null)
            {
                return;
            }

            int safeCount = Mathf.Clamp(count, 1, 20);
            for (int i = 0; i < safeCount; i++)
            {
                Sprite sprite = Pick(sprites);
                if (sprite == null)
                {
                    sprite = fallbackSprite;
                }
                if (sprite == null)
                {
                    continue;
                }

                GameObject go = UnityEngine.Object.Instantiate(particlePrefab, position, Quaternion.identity);
                SpriteRenderer renderer = go.GetComponentInChildren<SpriteRenderer>();
                if (renderer != null)
                {
                    renderer.sprite = sprite;
                    renderer.color = JitterColor(color, 0.08f);
                    renderer.flipX = UnityEngine.Random.value > 0.5f;
                    renderer.flipY = UnityEngine.Random.value > 0.5f;
                }
                float scale = UnityEngine.Random.Range(minScale, maxScale);
                go.transform.localScale = Vector3.Scale(go.transform.localScale, Vector3.one * scale);
                Rigidbody2D rb = go.GetComponent<Rigidbody2D>();
                if (rb != null)
                {
                    Vector2 direction = UnityEngine.Random.insideUnitCircle;
                    if (direction.sqrMagnitude < 0.01f)
                    {
                        direction = Vector2.up;
                    }
                    direction.Normalize();
                    if (biasDirection.sqrMagnitude > 0.01f)
                    {
                        direction = (biasDirection.normalized * Mathf.Clamp01(biasWeight) + direction * (1f - Mathf.Clamp01(biasWeight))).normalized;
                        if (direction.sqrMagnitude < 0.01f)
                        {
                            direction = biasDirection.normalized;
                        }
                    }
                    rb.gravityScale = UnityEngine.Random.Range(minGravity, maxGravity);
                    rb.linearVelocity = direction * UnityEngine.Random.Range(minSpeed, maxSpeed);
                    rb.angularVelocity = UnityEngine.Random.Range(-420f, 420f);
                }
                SetNonBlockingVfxLayer(go);
                UnityEngine.Object.Destroy(go, UnityEngine.Random.Range(minLife, maxLife));
            }
        }

        private static void SpawnTransientSprite(Vector2 position, Sprite sprite, Color color, float angle, float life, float startScale, float endScale)
        {
            if (sprite == null)
            {
                return;
            }

            GameObject go = new GameObject("OneShotSpriteVfx");
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = 45;
            OneShotSpriteEffect effect = go.AddComponent<OneShotSpriteEffect>();
            effect.target = renderer;
            effect.duration = Mathf.Max(0.02f, life);
            effect.startScale = Vector3.one * startScale;
            effect.endScale = Vector3.one * endScale;
            effect.spinDegreesPerSecond = UnityEngine.Random.Range(-45f, 45f);
            SetNonBlockingVfxLayer(go);
        }

        private static Sprite Pick(Sprite[] sprites)
        {
            return sprites != null && sprites.Length > 0 ? sprites[UnityEngine.Random.Range(0, sprites.Length)] : null;
        }

        private static Color JitterColor(Color color, float amount)
        {
            return new Color(
                Mathf.Clamp01(color.r + UnityEngine.Random.Range(-amount, amount)),
                Mathf.Clamp01(color.g + UnityEngine.Random.Range(-amount, amount)),
                Mathf.Clamp01(color.b + UnityEngine.Random.Range(-amount, amount)),
                color.a);
        }

        private static void SetNonBlockingVfxLayer(GameObject root)
        {
            int goreLayer = LayerMask.NameToLayer("Gore");
            if (goreLayer < 0 || root == null)
            {
                return;
            }

            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                child.gameObject.layer = goreLayer;
            }

        }
    }
}
