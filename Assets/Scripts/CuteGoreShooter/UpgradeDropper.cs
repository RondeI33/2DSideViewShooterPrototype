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
public partial class UpgradeDropper : MonoBehaviour
    {
        public float dropChance = 0.25f;
        public GameObject pickupPrefab;
        public List<UpgradeDefinition> possibleDrops = new List<UpgradeDefinition>();

        public void TryDrop(Vector2 position)
        {
            bool forced = GameManager.Instance != null && GameManager.Instance.forceUpgradeDrops;
            if (!forced && UnityEngine.Random.value > dropChance)
            {
                return;
            }
            if (pickupPrefab == null || possibleDrops.Count == 0)
            {
                return;
            }
            UpgradeDefinition definition = possibleDrops[UnityEngine.Random.Range(0, possibleDrops.Count)];
            GameObject pickup = Instantiate(pickupPrefab, position + Vector2.up * 0.4f, Quaternion.identity);
            UpgradePickup component = pickup.GetComponent<UpgradePickup>();
            if (component != null)
            {
                component.definition = definition;
                component.ApplyDefinitionVisual();
            }
        }
    }
}
