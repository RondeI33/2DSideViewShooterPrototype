using UnityEngine;

namespace CuteGoreShooter
{
    public class SpriteFrameAnimator : MonoBehaviour
    {
        public SpriteRenderer target;
        public Sprite[] frames;
        public float framesPerSecond = 8f;
        public bool randomizeStart = true;
        public bool unscaledTime;

        private float timer;
        private int frameIndex;

        private void Awake()
        {
            if (target == null)
            {
                target = GetComponent<SpriteRenderer>();
            }
        }

        private void OnEnable()
        {
            if (frames == null || frames.Length == 0)
            {
                return;
            }

            frameIndex = randomizeStart ? Random.Range(0, frames.Length) : 0;
            timer = 0f;
            ApplyFrame();
        }

        private void Update()
        {
            if (target == null || frames == null || frames.Length <= 1 || framesPerSecond <= 0f)
            {
                return;
            }

            timer += (unscaledTime ? Time.unscaledDeltaTime : Time.deltaTime) * framesPerSecond;
            int steps = Mathf.FloorToInt(timer);
            if (steps <= 0)
            {
                return;
            }

            timer -= steps;
            frameIndex = (frameIndex + steps) % frames.Length;
            ApplyFrame();
        }

        public void SetFrames(Sprite[] newFrames, bool restart)
        {
            frames = newFrames;
            if (restart)
            {
                frameIndex = 0;
                timer = 0f;
            }
            ApplyFrame();
        }

        private void ApplyFrame()
        {
            if (target != null && frames != null && frames.Length > 0 && frames[frameIndex] != null)
            {
                target.sprite = frames[frameIndex];
            }
        }
    }
}
