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
public partial class BossTrigger : MonoBehaviour
    {
        public BossController boss;
        private bool used;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (used || boss == null || other.GetComponentInParent<PlayerController2D>() == null)
            {
                return;
            }
            used = true;
            boss.Activate(other.GetComponentInParent<PlayerController2D>());
        }
    }
}
