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
[DefaultExecutionOrder(-190)]
    public partial class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        public AudioSource sfxSource;
        public AudioSource musicSource;
        public AudioSource secondaryMusicSource;
        public List<NamedAudioClip> clips = new List<NamedAudioClip>();
        public AudioClip menuMusic;
        public AudioClip gameplayMusic;
        public AudioClip bossMusic;
        public AudioClip victoryMusic;

        private readonly Dictionary<string, NamedAudioClip> clipLookup = new Dictionary<string, NamedAudioClip>();
        private Coroutine crossfadeRoutine;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
            }
            if (musicSource == null)
            {
                musicSource = gameObject.AddComponent<AudioSource>();
            }
            if (secondaryMusicSource == null)
            {
                secondaryMusicSource = gameObject.AddComponent<AudioSource>();
            }

            sfxSource.playOnAwake = false;
            musicSource.loop = true;
            secondaryMusicSource.loop = true;
            musicSource.playOnAwake = false;
            secondaryMusicSource.playOnAwake = false;
            musicSource.ignoreListenerPause = true;
            secondaryMusicSource.ignoreListenerPause = true;

            RebuildLookup();
            SettingsManager.Ensure().OnSettingsChanged += ApplyVolumes;
            ApplyVolumes();
        }

        public static AudioManager Ensure()
        {
            if (Instance != null)
            {
                return Instance;
            }

            AudioManager existing = FindFirstObjectByType<AudioManager>();
            if (existing != null)
            {
                return existing;
            }

            GameObject go = new GameObject("AudioManager");
            return go.AddComponent<AudioManager>();
        }

        public void RebuildLookup()
        {
            clipLookup.Clear();
            foreach (NamedAudioClip entry in clips)
            {
                if (entry != null && !string.IsNullOrEmpty(entry.id))
                {
                    clipLookup[entry.id] = entry;
                }
            }
        }

        public void ApplyVolumes()
        {
            SettingsManager settings = SettingsManager.Ensure();
            if (sfxSource != null)
            {
                sfxSource.volume = settings.masterVolume * settings.sfxVolume;
            }
            if (musicSource != null)
            {
                musicSource.volume = settings.masterVolume * settings.musicVolume;
            }
            if (secondaryMusicSource != null)
            {
                secondaryMusicSource.volume = 0f;
            }
        }

        public void Play(string id, float volumeMultiplier = 1f, float pitchJitter = 0f)
        {
            if (string.IsNullOrEmpty(id) || sfxSource == null)
            {
                return;
            }

            if (!clipLookup.TryGetValue(id, out NamedAudioClip entry) || entry.clip == null)
            {
                return;
            }

            float oldPitch = sfxSource.pitch;
            sfxSource.pitch = Mathf.Clamp(entry.pitch + UnityEngine.Random.Range(-pitchJitter, pitchJitter), 0.25f, 2f);
            sfxSource.PlayOneShot(entry.clip, entry.volume * volumeMultiplier);
            sfxSource.pitch = oldPitch;
        }

        public void PlayMusic(AudioClip clip, bool immediate = false)
        {
            if (clip == null || musicSource == null)
            {
                return;
            }

            if (immediate || !musicSource.isPlaying)
            {
                if (crossfadeRoutine != null)
                {
                    StopCoroutine(crossfadeRoutine);
                }
                musicSource.clip = clip;
                musicSource.volume = SettingsManager.Ensure().masterVolume * SettingsManager.Ensure().musicVolume;
                musicSource.Play();
                return;
            }

            if (musicSource.clip == clip)
            {
                return;
            }

            if (crossfadeRoutine != null)
            {
                StopCoroutine(crossfadeRoutine);
            }
            crossfadeRoutine = StartCoroutine(CrossfadeMusic(clip, 1f));
        }

        private IEnumerator CrossfadeMusic(AudioClip next, float duration)
        {
            SettingsManager settings = SettingsManager.Ensure();
            secondaryMusicSource.clip = next;
            secondaryMusicSource.volume = 0f;
            secondaryMusicSource.Play();
            float timer = 0f;
            float startVolume = settings.masterVolume * settings.musicVolume;
            while (timer < duration)
            {
                timer += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(timer / Mathf.Max(0.01f, duration));
                musicSource.volume = Mathf.Lerp(startVolume, 0f, t);
                secondaryMusicSource.volume = Mathf.Lerp(0f, startVolume, t);
                yield return null;
            }

            musicSource.Stop();
            AudioSource old = musicSource;
            musicSource = secondaryMusicSource;
            secondaryMusicSource = old;
            secondaryMusicSource.volume = 0f;
        }
    }
}
