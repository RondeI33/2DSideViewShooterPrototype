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
public partial class MenuController : MonoBehaviour
    {
        public SceneFlowManager flow;
        public GameObject settingsPanel;
        public float startupInputDelay = 0.55f;

        private float inputAllowedAt;

        private void Start()
        {
            inputAllowedAt = Time.unscaledTime + startupInputDelay;
            SettingsManager.Ensure();
            AudioManager.Ensure().PlayMusic(AudioManager.Instance.menuMusic, true);
            if (settingsPanel != null)
            {
                settingsPanel.SetActive(false);
            }
        }

        public void StartDemo()
        {
            if (Time.unscaledTime < inputAllowedAt)
            {
                return;
            }
            flow.LoadDemo();
        }

        public void ToggleSettings()
        {
            if (Time.unscaledTime < inputAllowedAt)
            {
                return;
            }
            AudioManager.Instance?.Play("ui_confirm");
            if (settingsPanel != null)
            {
                settingsPanel.SetActive(!settingsPanel.activeSelf);
            }
        }

        public void Quit()
        {
            if (Time.unscaledTime < inputAllowedAt)
            {
                return;
            }
            flow.Quit();
        }
    }
}
