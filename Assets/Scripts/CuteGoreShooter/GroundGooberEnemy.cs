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
public partial class GroundGooberEnemy : EnemyBase
    {
        public float fireCooldown = 3f;
        public float bulletSpeed = 5.5f;
        public float bulletHeightOffset = 0.48f;
        public float bulletForwardOffset = 0.58f;
        public float burstShotDelay = 0.16f;

        private float nextFireTime;
        private bool firing;

        public override void Activate(Transform newPlayer)
        {
            base.Activate(newPlayer);
            nextFireTime = Time.time + fireCooldown;
        }

        protected override void Act()
        {
            if (!firing && Time.time >= nextFireTime)
            {
                StartCoroutine(FireBurst());
            }
        }

        private IEnumerator FireBurst()
        {
            firing = true;
            yield return Telegraph(0.28f);
            if (player != null)
            {
                for (int i = 0; i < 3; i++)
                {
                    FireAimedShot();
                    if (i < 2)
                    {
                        yield return new WaitForSeconds(burstShotDelay);
                    }
                }
            }
            nextFireTime = Time.time + fireCooldown;
            firing = false;
        }

        private void FireAimedShot()
        {
            if (player == null)
            {
                return;
            }

            Vector2 origin = (Vector2)transform.position + Vector2.up * bulletHeightOffset;
            Vector2 target = new Vector2(player.position.x, player.position.y + 0.45f);
            Vector2 direction = (target - origin).normalized;
            origin += direction * bulletForwardOffset;
            origin.y = Mathf.Max(origin.y, transform.position.y + 0.32f);
            PlayShootVisual();
            GameObject go = PoolManager.Instance?.Spawn("EnemyBullet", origin, Quaternion.FromToRotation(Vector3.right, direction));
            Projectile projectile = go != null ? go.GetComponent<Projectile>() : null;
            projectile?.Configure(ProjectileOwner.Enemy, direction, bulletSpeed, 1, 0, 0, false, transform);
            AudioManager.Instance?.Play("enemy_shoot", 0.7f, 0.05f);
        }

        private IEnumerator Telegraph(float seconds)
        {
            if (spriteRenderer != null)
            {
                Color old = spriteRenderer.color;
                spriteRenderer.color = new Color(1f, 0.55f, 0.2f, 1f);
                yield return new WaitForSeconds(seconds);
                spriteRenderer.color = old;
            }
            else
            {
                yield return new WaitForSeconds(seconds);
            }
        }
    }
}
