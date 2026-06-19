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
public partial class HitStopController : MonoBehaviour
    {
        public static HitStopController Instance { get; private set; }
        private Coroutine routine;

        private void Awake()
        {
            Instance = this;
        }

        public void Stop(float seconds)
        {
            if (routine != null)
            {
                StopCoroutine(routine);
            }
            routine = StartCoroutine(StopRoutine(seconds));
        }

        private IEnumerator StopRoutine(float seconds)
        {
            float oldScale = Time.timeScale;
            Time.timeScale = 0.02f;
            yield return new WaitForSecondsRealtime(seconds);
            if (GameManager.Instance == null)
            {
                Time.timeScale = oldScale;
            }
            else
            {
                Time.timeScale = Mathf.Approximately(oldScale, 0f) ? 1f : oldScale;
            }
        }
    }
}
