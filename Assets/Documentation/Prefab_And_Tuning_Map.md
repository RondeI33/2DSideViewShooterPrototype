# Prefab And Tuning Map

Scenes:
- `Assets/Scenes/MainMenu.unity`
- `Assets/Scenes/DemoGame.unity`

Core prefabs:
- Player: `Assets/Prefabs/Player/Player.prefab`
- Flying enemy: `Assets/Prefabs/Enemies/Enemy_FlyingBlob.prefab`
- Ground enemy: `Assets/Prefabs/Enemies/Enemy_GroundGoober.prefab`
- Boss: `Assets/Prefabs/Boss/Boss_AbstractMeatMachine.prefab`
- Projectiles: `Assets/Prefabs/Projectiles/*.prefab`
- Upgrade pickup: `Assets/Prefabs/Pickups/UpgradePickup.prefab`
- Chunks: `Assets/Prefabs/Chunks/RoomChunk_1.prefab` through `RoomChunk_5.prefab`
- HUD and inventory slot: `Assets/Prefabs/UI/HUD.prefab`, `Assets/Prefabs/UI/InventorySlot.prefab`
- Systems: `Assets/Prefabs/Systems/*.prefab`

Inspector tuning:
- Movement/jump/crouch/drop-through: `PlayerController2D` on Player.
- Health/i-frames/shield/debug invincible: `PlayerHealth` on Player.
- Aiming/facing sprites: `PlayerAimController` and `PlayerController2D` on Player.
- Shooting/fire delay/bullet speed/damage/shot layout: `PlayerShooter` on Player.
- Upgrade caps and stat multipliers: `UpgradeInventory` on Player and `Upgrade_*.asset`.
- Enemy health/timing/bullets: `FlyingBlobEnemy`, `GroundGooberEnemy`, and base fields.
- Pickup drop chance: `UpgradeDropper` on enemy prefabs; generated enemies default to 25%.
- Pickup magnet speed/radius: `UpgradePickup` prefab.
- Boss HP/pattern timings/projectile speed: `BossController`.
- Camera forward offset/no-scroll clamp: `ForwardCameraController` in DemoGame.
- Level length/debug toggles: `LevelGenerator` in DemoGame.
- Audio clip replacement/routing: `AudioManager` prefab and Settings UI sliders.
- VFX placeholders: `BloodSplatDecal`, `MeatParticle`, projectile trails/lights. Bullet core sprites are generated under `Assets/Materials/*BulletCoreSprite.png`; projectile sheet trail frames are not used as live bullet bodies.
- Background shader controls: `BackgroundMotionController` on menu/background panels.

Replacement map:
- Sprites: replace or reslice files under `Assets/GeneratedPreview/Processed`; UI/environment should use alpha-bound slices, grid animation sheets should use trimmed cells, and live bullets should stay trail-free.
- Sounds/music: replace WAVs under `Assets/Audio`, then update `AudioManager`.
- Upgrade icons: update `Upgrade_*.asset` icon fields.
- Room chunks: default chunks are straight-line/no-obstacle for passability; duplicate `Assets/Prefabs/Chunks/RoomChunk_*.prefab` and add optional props/platforms once traversal is tuned.
