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
public partial class PlayerHealth : MonoBehaviour, IDamageable
    {
        public int maxHearts = 3;
        public int currentHearts = 3;
        public float invincibilityDuration = 1.13f;
        public bool startsWithShield;
        public bool debugInvincible;
        public SpriteRenderer spriteRenderer;
        public float hurtKnockbackHorizontal = 5f;
        public float hurtKnockbackVertical = 4f;

        private bool shield;
        private bool externalInvincible;
        private float invincibleUntil;
        private Coroutine blinkRoutine;

        public bool HasShield => shield;
        public bool IsInvincible => debugInvincible || externalInvincible || Time.time < invincibleUntil;

        private void Awake()
        {
            currentHearts = maxHearts;
            shield = startsWithShield;
            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            }
        }

        public bool TakeDamage(int amount, Vector2 hitPoint, Vector2 force, ProjectileOwner source)
        {
            if (debugInvincible || externalInvincible || Time.time < invincibleUntil || currentHearts <= 0)
            {
                return false;
            }

            if (shield)
            {
                shield = false;
                BeginInvincibility();
                AudioManager.Instance?.Play("shield_break");
                VfxUtility.SpawnShieldPulse(transform.position + Vector3.up * 0.2f, new Color(0.45f, 0.95f, 1f, 0.95f), 1.2f);
                ApplyHurtFeedback(hitPoint, force, new Color(0.45f, 0.95f, 1f, 1f), 8);
                GameManager.Instance?.screenShake?.Shake(0.18f, 0.12f);
                GameManager.Instance?.OnPlayerHealthChanged(this);
                return true;
            }

            currentHearts = Mathf.Max(0, currentHearts - Mathf.Max(1, amount));
            BeginInvincibility();
            AudioManager.Instance?.Play("player_hurt");
            ApplyHurtFeedback(hitPoint, force, Color.red, 10);
            GameManager.Instance?.screenShake?.Shake(0.2f, 0.13f);
            HitStopController.Instance?.Stop(0.035f);
            GameManager.Instance?.OnPlayerHealthChanged(this);
            if (currentHearts <= 0)
            {
                StartCoroutine(DeathPose());
            }
            return true;
        }

        private void ApplyHurtFeedback(Vector2 hitPoint, Vector2 force, Color color, int particles)
        {
            Vector2 away = ((Vector2)transform.position - hitPoint);
            if (away.sqrMagnitude < 0.01f)
            {
                away = force.sqrMagnitude > 0.01f ? -force : Vector2.left;
            }
            away.Normalize();

            Rigidbody2D rb = GetComponent<Rigidbody2D>();
            if (rb != null && currentHearts > 0)
            {
                rb.linearVelocity = new Vector2(
                    Mathf.Sign(away.x == 0f ? -1f : away.x) * hurtKnockbackHorizontal,
                    Mathf.Max(rb.linearVelocity.y, hurtKnockbackVertical));
            }

            PlayerController2D controller = GetComponent<PlayerController2D>();
            controller?.PulseVisual(new Vector2(0.9f, 1.12f), 0.12f);
            controller?.PlayHitVisual();
            if (spriteRenderer != null)
            {
                StartCoroutine(HurtColorPulse(color));
            }
        }

        private IEnumerator HurtColorPulse(Color color)
        {
            if (spriteRenderer == null)
            {
                yield break;
            }

            Color old = spriteRenderer.color;
            spriteRenderer.color = color;
            yield return new WaitForSeconds(0.08f);
            if (spriteRenderer != null)
            {
                spriteRenderer.color = old;
            }
        }

        public void GrantShield()
        {
            if (shield)
            {
                return;
            }
            shield = true;
            AudioManager.Instance?.Play("shield_activate");
            VfxUtility.SpawnShieldPulse(transform.position + Vector3.up * 0.2f, new Color(0.35f, 0.9f, 1f, 0.92f), 1f);
            GameManager.Instance?.OnPlayerHealthChanged(this);
        }

        public void SetExternalInvincible(bool value)
        {
            externalInvincible = value;
        }

        public void SetExternalInvincibleFor(float seconds)
        {
            StartCoroutine(ExternalInvincibleRoutine(seconds));
        }

        private IEnumerator ExternalInvincibleRoutine(float seconds)
        {
            externalInvincible = true;
            yield return new WaitForSeconds(seconds);
            externalInvincible = false;
        }

        private void BeginInvincibility()
        {
            invincibleUntil = Time.time + invincibilityDuration;
            if (blinkRoutine != null)
            {
                StopCoroutine(blinkRoutine);
            }
            blinkRoutine = StartCoroutine(BlinkRoutine());
        }

        private IEnumerator BlinkRoutine()
        {
            while (Time.time < invincibleUntil)
            {
                if (spriteRenderer != null) spriteRenderer.enabled = !spriteRenderer.enabled;
                yield return new WaitForSeconds(0.08f);
            }
            if (spriteRenderer != null) spriteRenderer.enabled = true;
        }

        private IEnumerator DeathPose()
        {
            AudioManager.Instance?.Play("player_death");
            VfxUtility.SpawnGoreBurst(transform.position + Vector3.up * 0.25f, 14);
            GetComponent<PlayerController2D>()?.PlayDeathVisual();
            if (spriteRenderer != null)
            {
                spriteRenderer.color = new Color(0.75f, 0.1f, 0.1f, 1f);
                spriteRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, -84f);
            }
            Rigidbody2D rb = GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.linearVelocity = new Vector2(-2f, 7f);
            }
            yield return new WaitForSeconds(0.2f);
            GameManager.Instance?.OnPlayerDied();
        }
    }
}
