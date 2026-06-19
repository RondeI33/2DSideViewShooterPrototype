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
[DefaultExecutionOrder(-100)]
    public partial class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public LevelGenerator levelGenerator;
        public HUDController hud;
        public GameObject pausePanel;
        public GameObject settingsPanel;
        public GameObject deathPanel;
        public GameObject victoryPanel;
        public Text readySetGoText;
        public SceneFlowManager flow;
        public ScreenShakeController screenShake;
        public HitStopController hitStop;

        [Header("Debug")]
        public bool invincibleDebug;
        public bool forceUpgradeDrops;

        private PlayerHealth playerHealth;
        private PlayerController2D player;
        private bool isPaused;
        private bool ended;
        private bool bossActive;
        private float inputUnlockDeadlineRealtime = -1f;

        public bool InputLocked { get; private set; } = true;
        public bool IsPaused => isPaused;
        public bool GameplayInputLocked => InputLocked || isPaused || ended;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            SettingsManager.Ensure();
            AudioManager.Ensure();
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }

        private void Start()
        {
            InputLocked = true;
            inputUnlockDeadlineRealtime = Time.realtimeSinceStartup + 2.25f;
            if (pausePanel != null) pausePanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (deathPanel != null) deathPanel.SetActive(false);
            if (victoryPanel != null) victoryPanel.SetActive(false);
            AudioManager.Instance?.PlayMusic(AudioManager.Instance.gameplayMusic, true);
            if (levelGenerator != null)
            {
                levelGenerator.Generate();
            }
            StartCoroutine(ReadySetGoRoutine());
        }

        private void Update()
        {
            if (!ended && SimpleInput.PausePressed())
            {
                TogglePause();
            }

            if (InputLocked && !ended && inputUnlockDeadlineRealtime > 0f && Time.realtimeSinceStartup >= inputUnlockDeadlineRealtime)
            {
                UnlockGameplayInput();
            }
        }

        public void RegisterPlayer(PlayerController2D controller)
        {
            player = controller;
            playerHealth = controller.GetComponent<PlayerHealth>();
            if (hud != null && playerHealth != null)
            {
                hud.SetHearts(playerHealth.currentHearts, playerHealth.maxHearts, playerHealth.HasShield);
                hud.SetInventory(controller.GetComponent<UpgradeInventory>());
            }
            if (invincibleDebug && playerHealth != null)
            {
                playerHealth.debugInvincible = true;
            }
        }

        public PlayerController2D Player => player;

        public void TogglePause()
        {
            if (ended)
            {
                return;
            }
            if (isPaused)
            {
                Resume();
            }
            else
            {
                Pause();
            }
        }

        public void Pause()
        {
            isPaused = true;
            Time.timeScale = 0f;
            if (pausePanel != null) pausePanel.SetActive(true);
            AudioManager.Instance?.Play("pause");
        }

        public void Resume()
        {
            isPaused = false;
            Time.timeScale = 1f;
            if (pausePanel != null) pausePanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            AudioManager.Instance?.Play("ui_confirm");
        }

        public void ToggleSettings()
        {
            AudioManager.Instance?.Play("ui_confirm");
            if (settingsPanel != null)
            {
                settingsPanel.SetActive(!settingsPanel.activeSelf);
            }
        }

        public void Restart()
        {
            flow.RestartCurrent();
        }

        public void MainMenu()
        {
            flow.LoadMainMenu();
        }

        public void Quit()
        {
            flow.Quit();
        }

        public void OnPlayerHealthChanged(PlayerHealth health)
        {
            hud?.SetHearts(health.currentHearts, health.maxHearts, health.HasShield);
        }

        public void OnPlayerDied()
        {
            if (ended)
            {
                return;
            }
            ended = true;
            InputLocked = true;
            StartCoroutine(DeathRoutine());
        }

        public void UpdateLevelProgress(float normalized)
        {
            if (bossActive)
            {
                return;
            }
            hud?.SetProgress(normalized);
        }

        public void OnBossIntro(BossController boss)
        {
            bossActive = true;
            hud?.BeginBossIntro();
            AudioManager.Instance?.Play("boss_intro");
            AudioManager.Instance?.PlayMusic(AudioManager.Instance.bossMusic);
            StartCoroutine(SlowMotionPulse(0.33f, 0.35f));
        }

        public void OnBossHealthChanged(float normalized)
        {
            bossActive = true;
            hud?.SetBossHealth(normalized);
        }

        public void OnVictory()
        {
            if (ended)
            {
                return;
            }
            ended = true;
            InputLocked = true;
            StartCoroutine(VictoryRoutine());
        }

        private IEnumerator DeathRoutine()
        {
            AudioManager.Instance?.Play("player_death");
            screenShake?.Shake(0.35f, 0.22f);
            yield return SlowMotionPulse(0.18f, 0.65f);
            Time.timeScale = 0f;
            if (deathPanel != null) deathPanel.SetActive(true);
        }

        private IEnumerator VictoryRoutine()
        {
            AudioManager.Instance?.Play("victory");
            AudioManager.Instance?.PlayMusic(AudioManager.Instance.victoryMusic);
            screenShake?.Shake(0.5f, 0.28f);
            yield return SlowMotionPulse(0.2f, 0.8f);
            Time.timeScale = 0f;
            if (victoryPanel != null) victoryPanel.SetActive(true);
        }

        public IEnumerator SlowMotionPulse(float scale, float duration)
        {
            float old = Time.timeScale;
            Time.timeScale = scale;
            yield return new WaitForSecondsRealtime(duration);
            if (!isPaused && !ended)
            {
                Time.timeScale = old <= 0f ? 1f : old;
            }
        }

        private IEnumerator ReadySetGoRoutine()
        {
            InputLocked = true;
            if (readySetGoText == null)
            {
                UnlockGameplayInput();
                yield break;
            }

            string[] steps = { "Ready", "Set", "Go" };
            foreach (string step in steps)
            {
                readySetGoText.text = step;
                readySetGoText.enabled = true;
                AudioManager.Instance?.Play(step == "Go" ? "ready_go" : "ready_set");
                yield return new WaitForSecondsRealtime(0.55f);
            }
            readySetGoText.enabled = false;
            UnlockGameplayInput();
        }

        private void UnlockGameplayInput()
        {
            InputLocked = false;
            inputUnlockDeadlineRealtime = -1f;
        }
    }
}
