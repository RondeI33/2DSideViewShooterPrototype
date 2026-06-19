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
[Serializable]
    public class NamedAudioClip
    {
        public string id;
        public AudioClip clip;
        [Range(0f, 2f)] public float volume = 1f;
        [Range(0.25f, 2f)] public float pitch = 1f;
    }
}
