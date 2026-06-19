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
public partial class BossController : MonoBehaviour, IDamageable
    {
        public int maxHealth = 90;
        public int currentHealth = 90;
        public float introDuration = 1.7f;
        public float attackCooldown = 1.2f;
        public float projectileSpeed = 6.8f;
        public SpriteRenderer spriteRenderer;
        public SpriteFrameAnimator spriteAnimator;
        public Sprite[] idleFrames;
        public Sprite[] attackFrames;
        public Sprite[] hitFrames;
        public Sprite[] deathFrames;
        public float visualFramesPerSecond = 10f;
        public GameObject temporaryPlatformPrefab;
        public GameObject warningPrefab;
        public List<UpgradeDefinition> upgradeDefinitions = new List<UpgradeDefinition>();
        public bool hideUntilActivated = true;

        private PlayerController2D player;
        private bool active;
        private bool dead;
        private Coroutine attackLoop;
        private Coroutine damagePulse;
        private Coroutine frameRoutine;
        private Vector3 baseVisualScale = Vector3.one;

        public bool IsActive => active;
        public bool IsDead => dead;

        private void Awake()
        {
            currentHealth = maxHealth;
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (spriteAnimator == null) spriteAnimator = GetComponentInChildren<SpriteFrameAnimator>();
            if (spriteRenderer != null)
            {
                baseVisualScale = spriteRenderer.transform.localScale;
                Color color = spriteRenderer.color;
                color.a = 1f;
                spriteRenderer.color = color;
                if (hideUntilActivated)
                {
                    spriteRenderer.enabled = false;
                }
            }
            ApplyIdleFrames();
            gameObject.SetActive(true);
        }

        public void SetUpgradeDefinitions(List<UpgradeDefinition> definitions)
        {
            upgradeDefinitions = definitions;
        }

        public void Activate(PlayerController2D newPlayer)
        {
            if (active || dead)
            {
                return;
            }
            player = newPlayer;
            currentHealth = maxHealth;
            active = true;
            if (spriteRenderer != null)
            {
                spriteRenderer.enabled = true;
                Color color = spriteRenderer.color;
                color.a = 1f;
                spriteRenderer.color = color;
            }
            GameManager.Instance?.OnBossHealthChanged(1f);
            StartCoroutine(IntroRoutine());
        }

        private IEnumerator IntroRoutine()
        {
            GameManager.Instance?.OnBossIntro(this);
            ForwardCameraController.Instance?.LockMinimumX(transform.position.x - 6f);
            ForwardCameraController.Instance?.SetMaximumX(transform.position.x + 3f);
            float timer = 0f;
            Vector3 start = transform.position + Vector3.right * 3f;
            Vector3 end = transform.position;
            while (timer < introDuration)
            {
                timer += Time.deltaTime;
                transform.position = Vector3.Lerp(start, end, Mathf.SmoothStep(0f, 1f, timer / introDuration));
                if (spriteRenderer != null)
                {
                    spriteRenderer.color = Color.Lerp(Color.white, new Color(1f, 0.22f, 0.22f, 1f), Mathf.PingPong(timer * 6f, 1f));
                }
                yield return null;
            }
            if (spriteRenderer != null) spriteRenderer.color = Color.white;
            ApplyIdleFrames();
            attackLoop = StartCoroutine(AttackLoop());
        }

        private IEnumerator AttackLoop()
        {
            int pattern = 0;
            while (!dead)
            {
                yield return new WaitForSeconds(attackCooldown);
                pattern = (pattern + 1) % 3;
                if (pattern == 0) yield return FanBurst();
                if (pattern == 1) yield return LaneSweep();
                if (pattern == 2) yield return TemporaryPlatformsAndRain();
            }
        }

        private IEnumerator FanBurst()
        {
            PlayOneShotFrames(attackFrames, visualFramesPerSecond, true);
            yield return SpawnWarning(transform.position + Vector3.left * 2f, new Vector2(4f, 4f), 0.55f);
            Vector2 baseDir = player != null ? ((Vector2)player.transform.position - (Vector2)transform.position).normalized : Vector2.left;
            for (int i = -2; i <= 2; i++)
            {
                FireBossProjectile(Rotate(baseDir, i * 12f), projectileSpeed);
            }
        }

        private IEnumerator LaneSweep()
        {
            PlayOneShotFrames(attackFrames, visualFramesPerSecond, true);
            float y = UnityEngine.Random.value > 0.5f ? 0.8f : 2.2f;
            yield return SpawnWarning(new Vector3(transform.position.x - 5f, y, 0f), new Vector2(11f, 0.35f), 0.75f);
            for (int i = 0; i < 6; i++)
            {
                FireBossProjectile(Vector2.left, projectileSpeed * 1.1f, new Vector3(transform.position.x - 1f, y + Mathf.Sin(i) * 0.12f, 0f));
                yield return new WaitForSeconds(0.08f);
            }
        }

        private IEnumerator TemporaryPlatformsAndRain()
        {
            PlayOneShotFrames(attackFrames, visualFramesPerSecond, true);
            SpawnTemporaryPlatform(transform.position + new Vector3(-6f, 0.45f, 0f));
            SpawnTemporaryPlatform(transform.position + new Vector3(-10f, 1.05f, 0f));
            yield return SpawnWarning(transform.position + new Vector3(-7f, 3.2f, 0f), new Vector2(12f, 0.35f), 0.65f);
            for (int i = 0; i < 5; i++)
            {
                Vector3 origin = transform.position + new Vector3(-3f - i * 1.7f, 3.85f, 0f);
                FireBossProjectile(Vector2.down, projectileSpeed * 0.9f, origin);
                yield return new WaitForSeconds(0.12f);
            }
        }

        private IEnumerator SpawnWarning(Vector3 position, Vector2 size, float duration)
        {
            GameObject warning = null;
            if (warningPrefab != null)
            {
                warning = Instantiate(warningPrefab, position, Quaternion.identity);
                warning.transform.localScale = new Vector3(size.x, size.y, 1f);
            }
            AudioManager.Instance?.Play("boss_attack", 0.7f);
            yield return new WaitForSeconds(duration);
            if (warning != null)
            {
                Destroy(warning);
            }
        }

        private void FireBossProjectile(Vector2 direction, float speed)
        {
            FireBossProjectile(direction, speed, transform.position + Vector3.left * 0.8f);
        }

        private void FireBossProjectile(Vector2 direction, float speed, Vector3 origin)
        {
            GameObject go = PoolManager.Instance?.Spawn("BossProjectile", origin, Quaternion.identity);
            Projectile projectile = go != null ? go.GetComponent<Projectile>() : null;
            projectile?.Configure(ProjectileOwner.Boss, direction.normalized, speed, 1, 0, 0, false, transform);
        }

        private void SpawnTemporaryPlatform(Vector3 position)
        {
            if (temporaryPlatformPrefab == null)
            {
                return;
            }
            GameObject platform = Instantiate(temporaryPlatformPrefab, position, Quaternion.identity);
            Destroy(platform, 4.2f);
        }

        public bool TakeDamage(int amount, Vector2 hitPoint, Vector2 force, ProjectileOwner source)
        {
            if (!active || dead || source != ProjectileOwner.Player)
            {
                return false;
            }
            currentHealth = Mathf.Max(0, currentHealth - Mathf.Max(1, amount));
            AudioManager.Instance?.Play("boss_hit", 0.75f, 0.04f);
            if (damagePulse != null)
            {
                StopCoroutine(damagePulse);
            }
            damagePulse = StartCoroutine(DamagePulse());
            GameManager.Instance?.OnBossHealthChanged(currentHealth / (float)maxHealth);
            if (currentHealth <= 0)
            {
                Die();
            }
            return true;
        }

        private void Die()
        {
            if (dead)
            {
                return;
            }
            dead = true;
            if (frameRoutine != null)
            {
                StopCoroutine(frameRoutine);
                frameRoutine = null;
            }
            if (attackLoop != null)
            {
                StopCoroutine(attackLoop);
            }
            StartCoroutine(DeathRoutine());
        }

        private IEnumerator DeathRoutine()
        {
            AudioManager.Instance?.Play("boss_death");
            if (deathFrames != null && deathFrames.Length > 0)
            {
                yield return PlayFramesRoutine(deathFrames, visualFramesPerSecond, false);
            }
            for (int i = 0; i < 12; i++)
            {
                VfxUtility.SpawnGoreBurst((Vector2)transform.position + UnityEngine.Random.insideUnitCircle * 1.8f, 8);
                VfxUtility.SpawnSplat((Vector2)transform.position + UnityEngine.Random.insideUnitCircle * 1.5f, Color.red, 6f);
                GameManager.Instance?.screenShake?.Shake(0.12f, 0.08f);
                yield return new WaitForSeconds(0.08f);
            }
            GameManager.Instance?.OnVictory();
            gameObject.SetActive(false);
        }

        private IEnumerator DamagePulse()
        {
            if (spriteRenderer == null)
            {
                yield break;
            }

            Color oldColor = spriteRenderer.color;
            oldColor.a = 1f;
            float timer = 0f;
            const float duration = 0.14f;
            while (timer < duration)
            {
                timer += Time.deltaTime;
                float t = Mathf.Clamp01(timer / duration);
                spriteRenderer.color = Color.Lerp(new Color(1f, 0.2f, 0.2f, 1f), oldColor, t);
                spriteRenderer.transform.localScale = Vector3.Lerp(Vector3.Scale(baseVisualScale, new Vector3(1.08f, 0.92f, 1f)), baseVisualScale, t);
                yield return null;
            }
            spriteRenderer.color = oldColor;
            spriteRenderer.transform.localScale = baseVisualScale;
            damagePulse = null;
        }

        private void ApplyIdleFrames()
        {
            if (spriteAnimator != null && idleFrames != null && idleFrames.Length > 0)
            {
                spriteAnimator.framesPerSecond = visualFramesPerSecond * 0.55f;
                spriteAnimator.SetFrames(idleFrames, true);
            }
        }

        private void PlayOneShotFrames(Sprite[] frames, float framesPerSecond, bool restoreIdle)
        {
            if (frames == null || frames.Length == 0 || spriteRenderer == null)
            {
                return;
            }
            if (frameRoutine != null)
            {
                StopCoroutine(frameRoutine);
            }
            frameRoutine = StartCoroutine(PlayFramesRoutine(frames, framesPerSecond, restoreIdle));
        }

        private IEnumerator PlayFramesRoutine(Sprite[] frames, float framesPerSecond, bool restoreIdle)
        {
            if (spriteAnimator != null)
            {
                spriteAnimator.framesPerSecond = 0f;
            }

            float delay = 1f / Mathf.Max(1f, framesPerSecond);
            for (int i = 0; i < frames.Length; i++)
            {
                if (spriteRenderer != null && frames[i] != null)
                {
                    spriteRenderer.sprite = frames[i];
                }
                yield return new WaitForSeconds(delay);
            }

            if (restoreIdle)
            {
                ApplyIdleFrames();
            }
            frameRoutine = null;
        }

        private static Vector2 Rotate(Vector2 vector, float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            return new Vector2(
                vector.x * Mathf.Cos(radians) - vector.y * Mathf.Sin(radians),
                vector.x * Mathf.Sin(radians) + vector.y * Mathf.Cos(radians)).normalized;
        }
    }
}
