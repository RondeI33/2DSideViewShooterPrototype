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
public partial class SceneFlowManager : MonoBehaviour
    {
        public string mainMenuScene = "MainMenu";
        public string demoScene = "DemoGame";

        public void LoadDemo()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            AudioManager.Instance?.Play("start_game");
            SceneManager.LoadScene(demoScene);
        }

        public void LoadMainMenu()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            SceneManager.LoadScene(mainMenuScene);
        }

        public void RestartCurrent()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public void Quit()
        {
            AudioManager.Instance?.Play("ui_confirm");
            Application.Quit();
        }
    }
}
