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
public abstract partial class EnemyBase : MonoBehaviour, IDamageable
    {
        public int maxHealth = 3;
        public float activationDelay = 0.1f;
        public float introDuration = 0.48f;
        public float contactDamageCooldown = 0.8f;
        public SpriteRenderer spriteRenderer;
        public SpriteFrameAnimator spriteAnimator;
        public Sprite[] idleFrames;
        public Sprite[] spawnFrames;
        public Sprite[] hitFrames;
        public Sprite[] shootFrames;
        public Sprite[] deathFrames;
        public float visualFramesPerSecond = 10f;
        public float projectileMuzzleForwardOffset = 0.48f;
        public float projectileMuzzleHeightOffset = 0.25f;
        public UpgradeDropper dropper;
        public bool activated;

        protected int currentHealth;
        protected Transform player;
        protected float nextContactDamageTime;
        protected bool introComplete;

        private Vector3 baseVisualScale = Vector3.one;
        private Coroutine pulseRoutine;
        private Coroutine flashRoutine;
        private Coroutine frameRoutine;
        private bool dying;

        protected virtual void Awake()
        {
            currentHealth = maxHealth;
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (spriteAnimator == null) spriteAnimator = GetComponentInChildren<SpriteFrameAnimator>();
            if (dropper == null) dropper = GetComponent<UpgradeDropper>();
            if (spriteRenderer != null)
            {
                baseVisualScale = spriteRenderer.transform.localScale;
            }
            ApplyIdleFrames();
        }

        public virtual void Activate(Transform newPlayer)
        {
            if (activated)
            {
                return;
            }
            player = newPlayer;
            activated = true;
            introComplete = false;
            StartCoroutine(ActivationPulse());
        }

        private IEnumerator ActivationPulse()
        {
            AudioManager.Instance?.Play("enemy_spawn", 0.8f);
            VfxUtility.SpawnBurst(transform.position, new Color(1f, 0.35f, 0.35f, 1f), 6);
            PlayOneShotFrames(spawnFrames, visualFramesPerSecond, true);

            float duration = Mathf.Max(activationDelay, introDuration);
            float timer = 0f;
            Color oldColor = spriteRenderer != null ? spriteRenderer.color : Color.white;
            while (timer < duration)
            {
                timer += Time.deltaTime;
                float t = Mathf.Clamp01(timer / duration);
                if (spriteRenderer != null)
                {
                    float pop = Mathf.Lerp(0.72f, 1f, Mathf.SmoothStep(0f, 1f, t));
                    spriteRenderer.transform.localScale = baseVisualScale * pop;
                    spriteRenderer.color = Color.Lerp(new Color(1f, 0.35f, 0.35f, 0.75f), oldColor, t);
                }
                yield return null;
            }

            if (spriteRenderer != null)
            {
                spriteRenderer.transform.localScale = baseVisualScale;
                spriteRenderer.color = oldColor;
            }
            introComplete = true;
        }

        protected virtual void Update()
        {
            if (dying || !activated || !introComplete || player == null || !IsReasonablyVisible())
            {
                return;
            }
            Act();
        }

        protected abstract void Act();

        public virtual bool TakeDamage(int amount, Vector2 hitPoint, Vector2 force, ProjectileOwner source)
        {
            if (currentHealth <= 0)
            {
                return false;
            }
            currentHealth -= Mathf.Max(1, amount);
            AudioManager.Instance?.Play("enemy_hurt", 0.8f, 0.06f);
            if (flashRoutine != null)
            {
                StopCoroutine(flashRoutine);
            }
            flashRoutine = StartCoroutine(FlashRoutine());
            PulseVisual(new Vector3(1.14f, 0.86f, 1f), 0.1f);
            if (currentHealth <= 0)
            {
                Die(hitPoint);
            }
            return true;
        }

        public virtual void BallKill(Vector2 hitPoint)
        {
            currentHealth = 0;
            Die(hitPoint);
        }

        protected virtual void Die(Vector2 hitPoint)
        {
            if (dying)
            {
                return;
            }

            dying = true;
            if (frameRoutine != null)
            {
                StopCoroutine(frameRoutine);
                frameRoutine = null;
            }
            StartCoroutine(DeathRoutine(hitPoint));
        }

        private IEnumerator DeathRoutine(Vector2 hitPoint)
        {
            AudioManager.Instance?.Play("enemy_gore_death", 1f, 0.08f);
            DisableGameplayColliders();
            VfxUtility.SpawnGoreBurst(transform.position, 12);
            VfxUtility.SpawnSplat(transform.position, Color.red, 5f);
            dropper?.TryDrop(transform.position);
            if (deathFrames != null && deathFrames.Length > 0)
            {
                yield return PlayFramesRoutine(deathFrames, visualFramesPerSecond, false);
            }
            else
            {
                yield return new WaitForSeconds(0.16f);
            }
            Destroy(gameObject);
        }

        protected bool IsReasonablyVisible()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                return true;
            }
            Vector3 viewport = cam.WorldToViewportPoint(transform.position);
            return viewport.z > -1f && viewport.x > -0.18f && viewport.x < 1.18f && viewport.y > -0.25f && viewport.y < 1.25f;
        }

        protected void FireEnemyProjectile(Vector2 direction, float speed, string poolKey = "EnemyBullet")
        {
            Vector2 normalized = direction.sqrMagnitude > 0.01f ? direction.normalized : Vector2.left;
            Vector2 origin = (Vector2)transform.position + Vector2.up * projectileMuzzleHeightOffset + normalized * projectileMuzzleForwardOffset;
            FireEnemyProjectile(direction, speed, poolKey, origin);
        }

        protected void FireEnemyProjectile(Vector2 direction, float speed, string poolKey, Vector2 origin)
        {
            Vector2 normalized = direction.sqrMagnitude > 0.01f ? direction.normalized : Vector2.left;
            PlayShootVisual();
            GameObject go = PoolManager.Instance?.Spawn(poolKey, origin, Quaternion.FromToRotation(Vector3.right, normalized));
            Projectile projectile = go != null ? go.GetComponent<Projectile>() : null;
            projectile?.Configure(ProjectileOwner.Enemy, normalized, speed, 1, 0, 0, false, transform);
            AudioManager.Instance?.Play("enemy_shoot", 0.75f, 0.05f);
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            DamagePlayerIfNeeded(collision.collider);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            DamagePlayerIfNeeded(other);
        }

        private void DamagePlayerIfNeeded(Collider2D other)
        {
            if (Time.time < nextContactDamageTime)
            {
                return;
            }
            PlayerHealth health = other.GetComponentInParent<PlayerHealth>();
            PlayerController2D controller = other.GetComponentInParent<PlayerController2D>();
            if (health != null && (controller == null || !controller.IsBallMode))
            {
                nextContactDamageTime = Time.time + contactDamageCooldown;
                health.TakeDamage(1, transform.position, Vector2.zero, ProjectileOwner.Enemy);
            }
        }

        private IEnumerator FlashRoutine()
        {
            if (spriteRenderer == null)
            {
                yield break;
            }
            Color old = spriteRenderer.color;
            old.a = 1f;
            const float duration = 0.12f;
            float timer = 0f;
            while (timer < duration)
            {
                timer += Time.deltaTime;
                float t = Mathf.Clamp01(timer / duration);
                spriteRenderer.color = Color.Lerp(new Color(1f, 0.12f, 0.08f, 1f), old, t);
                yield return null;
            }
            spriteRenderer.color = old;
            flashRoutine = null;
        }

        protected void PulseVisual(Vector3 multiplier, float duration)
        {
            if (spriteRenderer == null)
            {
                return;
            }
            if (pulseRoutine != null)
            {
                StopCoroutine(pulseRoutine);
            }
            pulseRoutine = StartCoroutine(PulseVisualRoutine(multiplier, duration));
        }

        protected void PlayShootVisual()
        {
            PlayOneShotFrames(shootFrames, visualFramesPerSecond, true);
        }

        private void ApplyIdleFrames()
        {
            if (spriteAnimator != null && idleFrames != null && idleFrames.Length > 0)
            {
                spriteAnimator.framesPerSecond = visualFramesPerSecond * 0.65f;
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

        private void DisableGameplayColliders()
        {
            foreach (Collider2D collider in GetComponentsInChildren<Collider2D>())
            {
                collider.enabled = false;
            }
        }

        private IEnumerator PulseVisualRoutine(Vector3 multiplier, float duration)
        {
            float safeDuration = Mathf.Max(0.02f, duration);
            float timer = 0f;
            while (timer < safeDuration)
            {
                timer += Time.deltaTime;
                float t = Mathf.Clamp01(timer / safeDuration);
                spriteRenderer.transform.localScale = Vector3.Lerp(Vector3.Scale(baseVisualScale, multiplier), baseVisualScale, t);
                yield return null;
            }
            spriteRenderer.transform.localScale = baseVisualScale;
            pulseRoutine = null;
        }
    }
}
