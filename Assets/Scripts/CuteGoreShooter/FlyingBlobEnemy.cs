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
public partial class FlyingBlobEnemy : EnemyBase
    {
        public float flyAmplitude = 1.05f;
        public float flyFrequency = 1.2f;
        public float horizontalDrift = 0.55f;
        public float fireCooldown = 3.2f;
        public float bulletSpeed = 5.9f;
        public float spreadAngle = 12f;

        private Vector3 basePosition;
        private float nextFireTime;
        private bool firing;

        protected override void Awake()
        {
            base.Awake();
            basePosition = transform.position;
        }

        public override void Activate(Transform newPlayer)
        {
            base.Activate(newPlayer);
            basePosition = transform.position;
            transform.position += Vector3.right * 2.2f;
            nextFireTime = Time.time + fireCooldown;
        }

        protected override void Act()
        {
            float t = Time.time;
            Vector3 target = basePosition + new Vector3(Mathf.Sin(t * 0.7f) * horizontalDrift, Mathf.Sin(t * flyFrequency) * flyAmplitude, 0f);
            transform.position = Vector3.Lerp(transform.position, target, Time.deltaTime * 2.5f);
            if (!firing && Time.time >= nextFireTime)
            {
                StartCoroutine(FireVolley());
            }
        }

        private IEnumerator FireVolley()
        {
            firing = true;
            if (player == null)
            {
                firing = false;
                yield break;
            }
            yield return Telegraph(0.42f);
            if (player == null)
            {
                firing = false;
                yield break;
            }
            Vector2 aim = ((Vector2)player.position - (Vector2)transform.position).normalized;
            FireEnemyProjectile(aim, bulletSpeed);
            FireEnemyProjectile(Rotate(aim, spreadAngle), bulletSpeed);
            FireEnemyProjectile(Rotate(aim, -spreadAngle), bulletSpeed);
            nextFireTime = Time.time + fireCooldown;
            firing = false;
        }

        private IEnumerator Telegraph(float seconds)
        {
            if (spriteRenderer == null)
            {
                yield return new WaitForSeconds(seconds);
                yield break;
            }
            Color old = spriteRenderer.color;
            spriteRenderer.color = new Color(1f, 0.45f, 0.45f, 1f);
            yield return new WaitForSeconds(seconds);
            spriteRenderer.color = old;
        }

        private static Vector2 Rotate(Vector2 vector, float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(radians);
            float sin = Mathf.Sin(radians);
            return new Vector2(vector.x * cos - vector.y * sin, vector.x * sin + vector.y * cos).normalized;
        }

    }
}
