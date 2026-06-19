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
public partial class EncounterActivator : MonoBehaviour
    {
        public List<EnemyBase> enemies = new List<EnemyBase>();
        private bool activated;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (activated || other.GetComponentInParent<PlayerController2D>() == null)
            {
                return;
            }
            activated = true;
            Transform player = other.GetComponentInParent<PlayerController2D>().transform;
            foreach (EnemyBase enemy in enemies)
            {
                if (enemy != null)
                {
                    enemy.gameObject.SetActive(true);
                    enemy.Activate(player);
                }
            }
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0f, 1f, 0.25f, 0.25f);
            BoxCollider2D box = GetComponent<BoxCollider2D>();
            if (box != null)
            {
                Gizmos.DrawCube(transform.TransformPoint(box.offset), box.size);
            }
        }
    }
}
