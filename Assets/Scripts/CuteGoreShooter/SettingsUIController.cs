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
public partial class SettingsUIController : MonoBehaviour
    {
        public Toggle vSyncToggle;
        public Dropdown resolutionDropdown;
        public Toggle fullscreenToggle;
        public Slider masterSlider;
        public Slider sfxSlider;
        public Slider musicSlider;
        public Dropdown aimModeDropdown;
        public Button backButton;
        public GameObject previousMenu;
        public float sliderSoundInterval = 0.18f;

        private bool isBound;
        private float nextSliderSoundTime;

        private void OnEnable()
        {
            Bind();
            Refresh();
        }

        public void Bind()
        {
            if (isBound)
            {
                return;
            }

            SettingsManager settings = SettingsManager.Ensure();
            if (vSyncToggle != null) vSyncToggle.onValueChanged.AddListener(value => { settings.vSync = value; Apply(settings, true); });
            if (fullscreenToggle != null) fullscreenToggle.onValueChanged.AddListener(value => { settings.fullscreen = value; Apply(settings, true); });
            if (resolutionDropdown != null) resolutionDropdown.onValueChanged.AddListener(value => { settings.resolutionIndex = value; Apply(settings, true); });
            if (masterSlider != null) masterSlider.onValueChanged.AddListener(value => { settings.masterVolume = value; Apply(settings, false); PlaySliderTick(); });
            if (sfxSlider != null) sfxSlider.onValueChanged.AddListener(value => { settings.sfxVolume = value; Apply(settings, false); PlaySliderTick(); });
            if (musicSlider != null) musicSlider.onValueChanged.AddListener(value => { settings.musicVolume = value; Apply(settings, false); PlaySliderTick(); });
            if (aimModeDropdown != null) aimModeDropdown.onValueChanged.AddListener(value => { settings.aimMode = (AimMode)value; Apply(settings, true); });
            if (backButton != null) backButton.onClick.AddListener(Back);
            isBound = true;
        }

        public void Refresh()
        {
            SettingsManager settings = SettingsManager.Ensure();
            if (vSyncToggle != null) vSyncToggle.SetIsOnWithoutNotify(settings.vSync);
            if (fullscreenToggle != null) fullscreenToggle.SetIsOnWithoutNotify(settings.fullscreen);
            if (masterSlider != null) masterSlider.SetValueWithoutNotify(settings.masterVolume);
            if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(settings.sfxVolume);
            if (musicSlider != null) musicSlider.SetValueWithoutNotify(settings.musicVolume);
            if (resolutionDropdown != null)
            {
                resolutionDropdown.ClearOptions();
                resolutionDropdown.AddOptions(new List<string>(settings.GetResolutionLabels()));
                resolutionDropdown.SetValueWithoutNotify(settings.resolutionIndex);
            }
            if (aimModeDropdown != null)
            {
                aimModeDropdown.ClearOptions();
                aimModeDropdown.AddOptions(new List<string> { "8-Direction Aim", "Free Aim" });
                aimModeDropdown.SetValueWithoutNotify((int)settings.aimMode);
            }
        }

        public void Back()
        {
            AudioManager.Instance?.Play("ui_confirm", 0.65f);
            gameObject.SetActive(false);
            if (previousMenu != null)
            {
                previousMenu.SetActive(true);
            }
        }

        private static void Apply(SettingsManager settings, bool playSound)
        {
            if (playSound)
            {
                AudioManager.Instance?.Play("ui_navigate", 0.55f);
            }
            settings.Apply();
            settings.Save();
        }

        private void PlaySliderTick()
        {
            if (Time.unscaledTime < nextSliderSoundTime)
            {
                return;
            }
            nextSliderSoundTime = Time.unscaledTime + Mathf.Max(0.05f, sliderSoundInterval);
            AudioManager.Instance?.Play("ui_navigate", 0.28f, 0.015f);
        }
    }
}
