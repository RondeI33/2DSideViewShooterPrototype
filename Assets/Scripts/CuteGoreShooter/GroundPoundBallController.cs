using UnityEngine;

namespace CuteGoreShooter
{
    public class GroundPoundBallController : MonoBehaviour
    {
        public PlayerController2D controller;

        public bool IsBallMode => controller != null && controller.IsBallMode;
        public bool IsGrounded => controller != null && controller.IsGrounded;

        private void Awake()
        {
            if (controller == null)
            {
                controller = GetComponent<PlayerController2D>();
            }
        }

        private void OnValidate()
        {
            if (controller == null)
            {
                controller = GetComponent<PlayerController2D>();
            }
        }
    }
}
