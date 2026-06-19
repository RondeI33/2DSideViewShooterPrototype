using UnityEngine;

namespace CuteGoreShooter
{
    public class PlayerAimController : MonoBehaviour
    {
        public AimMode CurrentAimMode { get; private set; }
        public Vector2 CurrentAimDirection { get; private set; } = Vector2.right;

        private Camera mainCamera;

        private void Awake()
        {
            mainCamera = Camera.main;
        }

        private void Update()
        {
            if (mainCamera == null)
            {
                mainCamera = Camera.main;
            }

            SettingsManager settings = SettingsManager.Ensure();
            CurrentAimMode = settings.aimMode;

            Vector2 resolved = CurrentAimMode == AimMode.FreeAim
                ? SimpleInput.FreeAimWorldDirection(mainCamera, transform.position)
                : SimpleInput.Move();

            if (resolved.sqrMagnitude > 0.05f)
            {
                CurrentAimDirection = CurrentAimMode == AimMode.FreeAim
                    ? resolved.normalized
                    : QuantizeEightWay(resolved.normalized);
            }
        }

        private Vector2 QuantizeEightWay(Vector2 aim)
        {
            float x = Mathf.Abs(aim.x) > 0.28f ? Mathf.Sign(aim.x) : 0f;
            float y = Mathf.Abs(aim.y) > 0.28f ? Mathf.Sign(aim.y) : 0f;
            Vector2 quantized = new Vector2(x, y);
            return quantized.sqrMagnitude > 0f ? quantized.normalized : CurrentAimDirection;
        }
    }
}
