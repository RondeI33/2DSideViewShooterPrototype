using UnityEngine;

namespace CuteGoreShooter
{
    public class OneShotSpriteEffect : MonoBehaviour
    {
        public SpriteRenderer target;
        public float duration = 0.18f;
        public Vector3 startScale = Vector3.one;
        public Vector3 endScale = Vector3.one;
        public float spinDegreesPerSecond;
        public bool unscaledTime;

        private Color startColor = Color.white;
        private float timer;

        private void Awake()
        {
            if (target == null)
            {
                target = GetComponent<SpriteRenderer>();
            }

            if (target != null)
            {
                startColor = target.color;
            }

            transform.localScale = startScale;
        }

        private void Update()
        {
            float dt = unscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            timer += dt;
            float t = Mathf.Clamp01(timer / Mathf.Max(0.01f, duration));
            transform.localScale = Vector3.Lerp(startScale, endScale, SmoothOut(t));
            if (spinDegreesPerSecond != 0f)
            {
                transform.Rotate(0f, 0f, spinDegreesPerSecond * dt);
            }

            if (target != null)
            {
                Color color = startColor;
                color.a = Mathf.Lerp(startColor.a, 0f, t);
                target.color = color;
            }

            if (t >= 1f)
            {
                Destroy(gameObject);
            }
        }

        private static float SmoothOut(float t)
        {
            return 1f - Mathf.Pow(1f - Mathf.Clamp01(t), 3f);
        }
    }
}
