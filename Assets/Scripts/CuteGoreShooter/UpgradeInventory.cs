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
public partial class UpgradeInventory : MonoBehaviour
    {
        public List<UpgradeDefinition> collected = new List<UpgradeDefinition>();
        public HUDController hud;
        public int effectiveProjectileCap = 5;
        public float minFireDelayMultiplier = 0.45f;

        private readonly Dictionary<UpgradeType, int> stacks = new Dictionary<UpgradeType, int>();
        private readonly Dictionary<UpgradeType, UpgradeDefinition> definitionsByType = new Dictionary<UpgradeType, UpgradeDefinition>();
        private PlayerHealth health;

        public float FireDelayMultiplier => Mathf.Max(minFireDelayMultiplier, 1f - GetStacks(UpgradeType.ShotDelay) * 0.08f);

        private void Awake()
        {
            health = GetComponent<PlayerHealth>();
            NormalizeCollected();
        }

        private void Start()
        {
            if (hud == null)
            {
                hud = GameManager.Instance != null ? GameManager.Instance.hud : null;
            }
            hud?.SetInventory(this);
        }

        public int GetStacks(UpgradeType type)
        {
            return stacks.TryGetValue(type, out int value) ? value : 0;
        }

        public IReadOnlyDictionary<UpgradeType, int> StackMap => stacks;
        public IReadOnlyList<UpgradeDefinition> UniqueCollected => collected;

        public void AddUpgrade(UpgradeDefinition definition)
        {
            if (definition == null)
            {
                return;
            }

            if (definition.type == UpgradeType.Shield)
            {
                health?.GrantShield();
                if (GetStacks(UpgradeType.Shield) == 0)
                {
                    stacks[definition.type] = 1;
                    AddUniqueDefinition(definition);
                }
            }
            else
            {
                stacks.TryGetValue(definition.type, out int current);
                int capped = definition.maxEffectiveStacks > 0 ? Mathf.Min(definition.maxEffectiveStacks, current + 1) : current + 1;
                stacks[definition.type] = capped;
                AddUniqueDefinition(definition);
            }

            hud?.SetInventory(this);
            hud?.ShowFloatingText(definition.floatingText, definition.pickupColor);
            AudioManager.Instance?.Play("upgrade_equip");
            VfxUtility.SpawnPickupSparkle(transform.position + Vector3.up * 0.35f, definition.pickupColor);
            GetComponent<PlayerController2D>()?.PlayPickupVisual();
            FlashPlayer(definition.pickupColor);
        }

        private void NormalizeCollected()
        {
            if (collected.Count == 0)
            {
                return;
            }

            List<UpgradeDefinition> serializedDefinitions = new List<UpgradeDefinition>(collected);
            stacks.Clear();
            definitionsByType.Clear();
            collected.Clear();

            foreach (UpgradeDefinition definition in serializedDefinitions)
            {
                if (definition == null)
                {
                    continue;
                }

                stacks.TryGetValue(definition.type, out int current);
                int capped = definition.maxEffectiveStacks > 0 ? Mathf.Min(definition.maxEffectiveStacks, current + 1) : current + 1;
                stacks[definition.type] = definition.type == UpgradeType.Shield ? Mathf.Min(1, capped) : capped;
                AddUniqueDefinition(definition);
            }
        }

        private void AddUniqueDefinition(UpgradeDefinition definition)
        {
            if (!definitionsByType.ContainsKey(definition.type))
            {
                definitionsByType.Add(definition.type, definition);
                collected.Add(definition);
            }
        }

        private void FlashPlayer(Color color)
        {
            SpriteRenderer renderer = GetComponentInChildren<SpriteRenderer>();
            if (renderer != null)
            {
                StartCoroutine(FlashRoutine(renderer, color));
            }
        }

        private IEnumerator FlashRoutine(SpriteRenderer renderer, Color color)
        {
            Color old = renderer.color;
            renderer.color = color;
            yield return new WaitForSeconds(0.12f);
            renderer.color = old;
        }
    }
}
