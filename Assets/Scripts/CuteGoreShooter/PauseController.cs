using UnityEngine;

namespace CuteGoreShooter
{
    public class PauseController : MonoBehaviour
    {
        public GameManager gameManager;

        private void Awake()
        {
            if (gameManager == null)
            {
                gameManager = GetComponent<GameManager>();
            }
        }

        public void Pause()
        {
            gameManager?.Pause();
        }

        public void Resume()
        {
            gameManager?.Resume();
        }

        public void TogglePause()
        {
            gameManager?.TogglePause();
        }
    }
}
