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
public partial class UpgradePickup : MonoBehaviour
    {
        public UpgradeDefinition definition;
        public float magnetRadius = 4f;
        public float magnetSpeed = 8f;
        public float idleBobAmplitude = 0.16f;
        public float idleBobSpeed = 4f;
        public SpriteRenderer spriteRenderer;
        public TrailRenderer trail;
        public Light2D glowLight;

        private Transform target;
        private Vector3 startPosition;

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (trail == null) trail = GetComponent<TrailRenderer>();
            if (glowLight == null) glowLight = GetComponentInChildren<Light2D>();
            startPosition = transform.position;
        }

        private void Start()
        {
            ApplyDefinitionVisual();
        }

        public void ApplyDefinitionVisual()
        {
            if (definition == null)
            {
                return;
            }
            if (spriteRenderer != null)
            {
                spriteRenderer.sprite = definition.PickupSprite != null ? definition.PickupSprite : spriteRenderer.sprite;
                spriteRenderer.color = definition.pickupColor;
            }
            if (trail != null)
            {
                trail.startColor = definition.pickupColor;
                trail.endColor = new Color(definition.pickupColor.r, definition.pickupColor.g, definition.pickupColor.b, 0f);
                trail.emitting = true;
            }
            if (glowLight != null)
            {
                glowLight.color = definition.pickupColor;
            }
        }

        private void Update()
        {
            if (target == null)
            {
                PlayerController2D player = GameManager.Instance != null ? GameManager.Instance.Player : null;
                if (player != null && Vector2.Distance(transform.position, player.transform.position) <= magnetRadius)
                {
                    target = player.transform;
                    AudioManager.Instance?.Play("pickup_hover", 0.6f);
                }
            }

            if (target != null)
            {
                transform.position = Vector3.MoveTowards(transform.position, target.position, magnetSpeed * Time.deltaTime);
            }
            else
            {
                transform.position = startPosition + Vector3.up * (Mathf.Sin(Time.time * idleBobSpeed) * idleBobAmplitude);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            UpgradeInventory inventory = other.GetComponentInParent<UpgradeInventory>();
            if (inventory == null || definition == null)
            {
                return;
            }
            inventory.AddUpgrade(definition);
            AudioManager.Instance?.Play("pickup_collect");
            VfxUtility.SpawnPickupSparkle(transform.position, definition.pickupColor);
            GameManager.Instance?.screenShake?.Shake(0.06f, 0.035f);
            Destroy(gameObject);
        }
    }
}
