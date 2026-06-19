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
[CreateAssetMenu(menuName = "Cute Gore Shooter/Upgrade Definition")]
    public partial class UpgradeDefinition : ScriptableObject
    {
        public UpgradeType type;
        public string displayName = "Upgrade";
        [TextArea] public string description = "Improves the player.";
        public Sprite icon;
        public Sprite pickupIcon;
        public Sprite inventoryIcon;
        public Color pickupColor = Color.white;
        public int maxEffectiveStacks = 99;
        public string floatingText = "Upgrade";
        public AudioClip collectClip;

        public Sprite PickupSprite => pickupIcon != null ? pickupIcon : icon;
        public Sprite InventorySprite => inventoryIcon != null ? inventoryIcon : icon;
    }
}
