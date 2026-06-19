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
    public enum AimMode
    {
        EightDirection = 0,
        FreeAim = 1
    }

    public enum ProjectileOwner
    {
        Player,
        Enemy,
        Boss
    }

    public enum UpgradeType
    {
        Damage,
        ShotDelay,
        Shield,
        Multibullet,
        Bounce,
        Pierce,
        ExtraShot
    }

    public interface IDamageable
    {
        bool TakeDamage(int amount, Vector2 hitPoint, Vector2 force, ProjectileOwner source);
    }

}
