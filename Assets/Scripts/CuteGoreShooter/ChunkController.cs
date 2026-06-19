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
public partial class ChunkController : MonoBehaviour
    {
        public int chunkIndex;
        public float chunkWidth = 24f;
        public Transform encounterRoot;
        public EncounterActivator activator;
        public List<UpgradeDefinition> upgradeDefinitions = new List<UpgradeDefinition>();
        public float keepActiveDistance = 42f;

        public void SetUpgradeDefinitions(List<UpgradeDefinition> definitions)
        {
            upgradeDefinitions = definitions;
            foreach (UpgradeDropper dropper in GetComponentsInChildren<UpgradeDropper>(true))
            {
                dropper.possibleDrops = definitions;
            }
        }

        public void UpdateDormancy(float cameraX)
        {
            bool encounterActive = Mathf.Abs(transform.position.x - cameraX) < keepActiveDistance;
            if (encounterRoot != null && encounterRoot.gameObject.activeSelf != encounterActive)
            {
                encounterRoot.gameObject.SetActive(encounterActive);
            }
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(transform.position + Vector3.right * (chunkWidth * 0.5f), new Vector3(chunkWidth, 5f, 0.1f));
        }
    }
}
