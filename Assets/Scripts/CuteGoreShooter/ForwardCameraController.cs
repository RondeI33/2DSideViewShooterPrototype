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
public partial class ForwardCameraController : MonoBehaviour
    {
        public static ForwardCameraController Instance { get; private set; }

        public Transform target;
        public float forwardOffset = 3.4f;
        public float followSmooth = 5.5f;
        public float fixedY = 2f;
        public float leftClampPadding = 1.15f;
        public float minCameraX;
        public bool hasMaxCameraX;
        public float maxCameraX;

        private Camera cam;

        public float LeftPlayerClampX
        {
            get
            {
                if (cam == null) cam = GetComponent<Camera>();
                float halfWidth = cam != null ? cam.orthographicSize * cam.aspect : 8f;
                return transform.position.x - halfWidth + leftClampPadding;
            }
        }

        private void Awake()
        {
            Instance = this;
            cam = GetComponent<Camera>();
        }

        public void ResetCamera(float playerX)
        {
            hasMaxCameraX = false;
            minCameraX = playerX + forwardOffset;
            transform.position = new Vector3(minCameraX, fixedY, transform.position.z);
        }

        public void LockMinimumX(float x)
        {
            minCameraX = Mathf.Max(minCameraX, x);
        }

        public void SetMaximumX(float x)
        {
            hasMaxCameraX = true;
            maxCameraX = x;
            minCameraX = Mathf.Min(minCameraX, maxCameraX);
        }

        public void ClearMaximumX()
        {
            hasMaxCameraX = false;
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                return;
            }
            float desiredX = Mathf.Max(minCameraX, target.position.x + forwardOffset);
            if (hasMaxCameraX)
            {
                desiredX = Mathf.Min(desiredX, maxCameraX);
                minCameraX = Mathf.Min(Mathf.Max(minCameraX, desiredX), maxCameraX);
            }
            else
            {
                minCameraX = Mathf.Max(minCameraX, desiredX);
            }
            Vector3 desired = new Vector3(desiredX, fixedY, transform.position.z);
            transform.position = Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-followSmooth * Time.deltaTime));
        }
    }
}
