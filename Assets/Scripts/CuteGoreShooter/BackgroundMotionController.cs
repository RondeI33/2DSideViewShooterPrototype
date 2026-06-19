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
public partial class BackgroundMotionController : MonoBehaviour
    {
        public float speed = 0.03f;
        [Range(0f, 1f)] public float opacity = 0.08f;
        public float scale = 1f;
        public float contrast = 1f;
        public float shapeDensity = 1f;
        public Color grayTint = new Color(0.70f, 0.76f, 0.84f, 1f);
        public bool parallax;
        public Vector2 motionDirection = new Vector2(1f, 0.35f);

        private Material materialInstance;
        private Image image;
        private Renderer renderTarget;

        private void Awake()
        {
            image = GetComponent<Image>();
            renderTarget = GetComponent<Renderer>();
            Material source = image != null ? image.material : renderTarget != null ? renderTarget.sharedMaterial : null;
            if (source != null)
            {
                materialInstance = new Material(source);
                if (image != null) image.material = materialInstance;
                if (renderTarget != null) renderTarget.material = materialInstance;
            }
        }

        private void Update()
        {
            if (materialInstance == null)
            {
                return;
            }
            Vector2 offset = motionDirection.normalized * (Time.unscaledTime * speed);
            materialInstance.SetVector("_MotionOffset", offset);
            materialInstance.SetFloat("_Opacity", opacity);
            materialInstance.SetFloat("_Scale", scale);
            materialInstance.SetFloat("_Contrast", contrast);
            materialInstance.SetFloat("_Density", shapeDensity);
            materialInstance.SetColor("_GrayTint", grayTint);
        }
    }
}
