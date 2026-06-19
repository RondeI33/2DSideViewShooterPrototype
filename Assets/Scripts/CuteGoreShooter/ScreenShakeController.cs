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
[DefaultExecutionOrder(10000)]
public partial class ScreenShakeController : MonoBehaviour
    {
        public static ScreenShakeController Instance { get; private set; }
        public Transform cameraTransform;
        public float defaultStrength = 0.1f;
        public float maxStrength = 0.12f;
        public float maxDuration = 0.28f;

        private Vector3 lastAppliedOffset;
        private float activeStrength;
        private float shakeEndsAt;
        private float activeDuration = 0.01f;

        private void Awake()
        {
            Instance = this;
            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }
        }

        public void Shake(float strength, float duration)
        {
            if (cameraTransform == null)
            {
                return;
            }
            float safeStrength = Mathf.Clamp(strength <= 0f ? defaultStrength : strength, 0f, maxStrength);
            float safeDuration = Mathf.Clamp(duration, 0.01f, maxDuration);
            activeStrength = Mathf.Max(activeStrength, safeStrength);
            activeDuration = Mathf.Max(activeDuration, safeDuration);
            shakeEndsAt = Mathf.Max(shakeEndsAt, Time.unscaledTime + safeDuration);
        }

        private void LateUpdate()
        {
            if (cameraTransform == null)
            {
                return;
            }

            RemoveLastOffset();
            if (Time.unscaledTime >= shakeEndsAt)
            {
                activeStrength = 0f;
                activeDuration = 0.01f;
                return;
            }

            float remaining = Mathf.Clamp01((shakeEndsAt - Time.unscaledTime) / activeDuration);
            Vector2 offset = UnityEngine.Random.insideUnitCircle * (activeStrength * remaining);
            lastAppliedOffset = new Vector3(offset.x, offset.y, 0f);
            cameraTransform.localPosition += lastAppliedOffset;
        }

        private void OnDisable()
        {
            RemoveLastOffset();
            activeStrength = 0f;
            shakeEndsAt = 0f;
        }

        private void RemoveLastOffset()
        {
            if (lastAppliedOffset == Vector3.zero || cameraTransform == null)
            {
                return;
            }
            cameraTransform.localPosition -= lastAppliedOffset;
            lastAppliedOffset = Vector3.zero;
        }
    }
}
