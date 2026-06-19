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
public partial class VfxBootstrap : MonoBehaviour
    {
        public GameObject splatPrefab;
        public GameObject particlePrefab;
        public Sprite[] impactSprites;
        public Sprite[] bloodDropSprites;
        public Sprite[] splatSprites;
        public Sprite[] goreSprites;
        public Sprite[] sparkSprites;
        public Sprite[] muzzleFlashSprites;
        public Sprite shieldSprite;

        private void Awake()
        {
            VfxUtility.splatPrefab = splatPrefab;
            VfxUtility.particlePrefab = particlePrefab;
            VfxUtility.impactSprites = impactSprites ?? Array.Empty<Sprite>();
            VfxUtility.bloodDropSprites = bloodDropSprites ?? Array.Empty<Sprite>();
            VfxUtility.splatSprites = splatSprites ?? Array.Empty<Sprite>();
            VfxUtility.goreSprites = goreSprites ?? Array.Empty<Sprite>();
            VfxUtility.sparkSprites = sparkSprites ?? Array.Empty<Sprite>();
            VfxUtility.muzzleFlashSprites = muzzleFlashSprites ?? Array.Empty<Sprite>();
            VfxUtility.shieldSprite = shieldSprite;
        }
    }
}
