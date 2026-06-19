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
[DefaultExecutionOrder(-200)]
    public partial class SettingsManager : MonoBehaviour
    {
        public static SettingsManager Instance { get; private set; }

        public bool vSync = true;
        public bool fullscreen = false;
        [Range(0f, 1f)] public float masterVolume = 0.9f;
        [Range(0f, 1f)] public float sfxVolume = 0.9f;
        [Range(0f, 1f)] public float musicVolume = 0.65f;
        public AimMode aimMode = AimMode.FreeAim;
        public int resolutionIndex = 1;

        public readonly Vector2Int[] supportedResolutions =
        {
            new Vector2Int(1280, 720),
            new Vector2Int(1600, 900),
            new Vector2Int(1920, 1080),
            new Vector2Int(2560, 1440)
        };

        public event Action OnSettingsChanged;

        private const string Prefix = "CGS_";
        private const int CurrentSettingsVersion = 2;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            Load();
            Apply();
        }

        public static SettingsManager Ensure()
        {
            if (Instance != null)
            {
                return Instance;
            }

            SettingsManager existing = FindFirstObjectByType<SettingsManager>();
            if (existing != null)
            {
                return existing;
            }

            GameObject go = new GameObject("SettingsManager");
            return go.AddComponent<SettingsManager>();
        }

        public void Load()
        {
            int settingsVersion = PlayerPrefs.GetInt(Prefix + "SettingsVersion", 0);
            vSync = PlayerPrefs.GetInt(Prefix + "VSync", 1) == 1;
            fullscreen = PlayerPrefs.GetInt(Prefix + "Fullscreen", Screen.fullScreen ? 1 : 0) == 1;
            masterVolume = PlayerPrefs.GetFloat(Prefix + "Master", masterVolume);
            sfxVolume = PlayerPrefs.GetFloat(Prefix + "SFX", sfxVolume);
            musicVolume = PlayerPrefs.GetFloat(Prefix + "Music", musicVolume);
            aimMode = (AimMode)PlayerPrefs.GetInt(Prefix + "AimMode", (int)aimMode);
            if (settingsVersion < CurrentSettingsVersion)
            {
                aimMode = AimMode.FreeAim;
                PlayerPrefs.SetInt(Prefix + "AimMode", (int)aimMode);
                PlayerPrefs.SetInt(Prefix + "SettingsVersion", CurrentSettingsVersion);
                PlayerPrefs.Save();
            }
            resolutionIndex = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "Resolution", resolutionIndex), 0, supportedResolutions.Length - 1);
        }

        public void Save()
        {
            PlayerPrefs.SetInt(Prefix + "VSync", vSync ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "Fullscreen", fullscreen ? 1 : 0);
            PlayerPrefs.SetFloat(Prefix + "Master", masterVolume);
            PlayerPrefs.SetFloat(Prefix + "SFX", sfxVolume);
            PlayerPrefs.SetFloat(Prefix + "Music", musicVolume);
            PlayerPrefs.SetInt(Prefix + "AimMode", (int)aimMode);
            PlayerPrefs.SetInt(Prefix + "Resolution", resolutionIndex);
            PlayerPrefs.SetInt(Prefix + "SettingsVersion", CurrentSettingsVersion);
            PlayerPrefs.Save();
        }

        public void Apply()
        {
            QualitySettings.vSyncCount = vSync ? 1 : 0;
            Vector2Int resolution = supportedResolutions[Mathf.Clamp(resolutionIndex, 0, supportedResolutions.Length - 1)];
            Screen.SetResolution(resolution.x, resolution.y, fullscreen);
            AudioManager.Instance?.ApplyVolumes();
            OnSettingsChanged?.Invoke();
        }

        public string[] GetResolutionLabels()
        {
            string[] labels = new string[supportedResolutions.Length];
            for (int i = 0; i < labels.Length; i++)
            {
                labels[i] = supportedResolutions[i].x + " x " + supportedResolutions[i].y;
            }
            return labels;
        }
    }
}
