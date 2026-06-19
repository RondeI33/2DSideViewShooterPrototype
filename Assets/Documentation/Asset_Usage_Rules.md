# Asset Usage Rules

This file documents the current asset rules used by the playable implementation.

## Required Source Of Truth

- Use processed sprites from `Assets/GeneratedPreview/Processed`.
- Keep original art in `Assets/GeneratedPreview/Source`; do not destructively edit it.
- Rebuild processed PNGs with `Tools/Generated Assets/Rebuild Processed Sprite Sheets`.
- Reapply import/slicing with `Tools/Generated Assets/Reapply Processed Sprite Import Settings`.
- The previous bad equal-square imports were replaced with automated shape-aware slicing in `CuteGoreShooterBuilder`.
- UI and environment sheets use connected alpha-component bounds because their shapes are irregularly packed.
- Character/enemy/boss animation sheets use trimmed grid cells: the grid selects the intended frame area, then alpha trimming removes empty padding without cutting through the character.
- Do not import UI/environment/projectile VFX as plain equal squares.

## Purple Background Cleanup

- Every generated source PNG currently needs purple-background removal.
- The cleanup treats purple/magenta as a chroma key and flood-fills only key-colored pixels connected to the sheet border.
- It uses a configurable key color and tolerance in `GeneratedAssetPipelineUtility`.
- It preserves valid existing transparency by copying already-transparent sources without re-keying them.
- It writes only into `Assets/GeneratedPreview/Processed`.
- Transparent pixels are saved with black RGB to avoid hidden purple showing in previews/tools.
- Slightly purple edge pixels next to removed background get a small alpha feather and matte cleanup.

## Sheet Usage By Asset Type

### Player

- `Player/Player_CoreLocomotion_IdleWave_RunJumpCrouch_Sheet.png`
- `Player/Player_AimShoot_Sheet.png`
- `Player/Player_SpecialStates_GroundPound_BallDeath_Sheet.png`
- Use normal `SpriteRenderer`.
- Use the builder's trimmed-grid frames for locomotion and special-state animation clips.
- Use glow/trail shaders only on muzzle flashes, ball impact trails, and temporary VFX children.

### Enemies

- Flying enemy: `Enemies/Enemy_FlyingBlob_Sheet.png`
- Ground goober: `Enemies/Enemy_GroundGoober_Sheet.png`
- Use normal `SpriteRenderer`.
- Use separate child transforms for projectile spawn points.
- Gore/death aftermath can spawn sprites from the gore sheet.

### Boss

- `Boss/Boss_AbstractMeatMachine_Sheet.png`
- Use normal `SpriteRenderer` for the body.
- Add optional glow shader/material on the eye and projectile charge frames later.
- Consider a larger composite prefab only if Prompt 2 splits boss weak points.

### Projectiles

- `Projectiles/Projectiles_PlayerEnemyBoss_CleanVFX_Sheet.png`
- Live `PlayerBullet`, `EnemyBullet`, and `BossProjectile` prefabs use generated trail-free bullet core sprites under `Assets/Materials/*BulletCoreSprite.png`.
- The projectile sheet is reference/VFX art for impacts, swirls, beams, and optional non-collider effects.
- Do not use projectile frames with baked streaks as bullet bodies; trails are added by `TrailRenderer` in code/prefabs.

### Pickups And Upgrades

- Preferred: `UpgradeIcons/UpgradeIcons_All_PreferredStrict9Theme_Sheet.png`
- Alternate: `UpgradeIcons/UpgradeIcons_All_AlternateSheet.png`
- Use preferred icons for pickups, inventory slots, upgrade selection UI, and floating upgrade text.
- Use alternate icons only as backup/placeholders.
- Upgrade effects:
  - Damage Up: column 1
  - Fire Rate/Cooldown: column 2
  - Multishot/Ammo Burst: column 3
  - Pierce/Crit: column 4
  - Bounce: column 5
  - Extra Shot/Parallel Shots: column 6
  - Shield/Armor/Health Buffer: column 8

### UI

- `UI/UI_HUDMenuComponents_Sheet.png`
- Use as Unity UI `Image` elements.
- Slice by alpha bounds into hearts, bars, slots, buttons, toggles, sliders, and panels.
- Add all readable text with Unity UI text components.
- Use 9-slice borders for scalable button/panel frames.

### Environment

- `Environment/Environment_TilesProps_Sheet.png`
- Use as world props with `SpriteRenderer`.
- Slice by alpha bounds/object bounds.
- Crates/platforms get colliders; lamps/skulls/wall props are decorative unless gameplay needs otherwise.
- Half platforms should use one-way or edge/capsule colliders in Prompt 2.

### Gore And Decals

- `Gore/Gore_BloodMeatSplats_Sheet.png`
- Use `SpriteRenderer` decals or particle textures.
- Do not add blocking colliders.
- Use sorting layers so blood decals sit behind characters/projectiles.

## Future Prefab Prep

| Future prefab | Required sprites |
|---|---|
| `Player` | Core locomotion, aim/shoot, special states |
| `Enemy_FlyingBlob` | Flying blob grid frames, projectile spawn point, optional gore on death |
| `Enemy_GroundGoober` | Ground goober grid frames, projectile spawn point, optional gore on death |
| `Boss_AbstractMeatMachine` | Boss grid frames, boss projectile sprites, gore/death frames |
| `PlayerBullet` | Generated cyan `PlayerBulletCoreSprite`; code `TrailRenderer` supplies the trail |
| `EnemyBullet` | Generated orange `EnemyBulletCoreSprite`; code `TrailRenderer` supplies the trail |
| `BossProjectile` | Generated purple `BossBulletCoreSprite`; code `TrailRenderer` supplies the trail |
| `UpgradePickup` | Preferred upgrade row 1 or row 3 icons |
| `BloodSplatDecal` | Gore rows 1-2 |
| `MeatParticle` | Gore rows 3-4 |
| `Crate` | Environment crate props |
| `BulletBlockingCrate` | Environment reinforced crate/warning crate props |
| `HalfPlatform` | Environment platform/ledge props |
| `Lamp` | Environment lamp props |
| `HUD` | UI hearts, bars, frames, buttons |
| `InventorySlot` | UI square slots plus preferred upgrade icons |

## Animation Clip Prep

| Clip name | Source sheet | Frames | FPS | Loop |
|---|---|---|---:|---|
| `Player_Idle` | Player core | row 1 columns 1-2 | 8 | Yes |
| `Player_Wave` | Player core | row 1 columns 3-6 | 8 | No |
| `Player_Run` | Player core | row 2 columns 1-6 | 12 | Yes |
| `Player_Jump` | Player core | row 3 columns 1-3 | 10 | No |
| `Player_Crouch` | Player core | row 3 columns 4-6 | 10 | Hold/loop |
| `Player_Aim_8Direction` | Player aim/shoot | rows 1-4 selected direction frames | 10 | Hold/static |
| `Player_Shoot` | Player aim/shoot | firing frames near muzzle flashes | 12 | No |
| `Player_GroundPound` | Player special | row 1 columns 3-6 | 14 | No |
| `Player_BallRoll` | Player special | row 3 columns 1-4 | 12 | Yes |
| `Player_Death` | Player special | row 4 columns 4-6 | 8 | No |
| `Enemy_Flying_Spawn` | Flying blob | row 1 columns 1-3 | 10 | No |
| `Enemy_Flying_Fly` | Flying blob | row 2 columns 1-6 | 10 | Yes |
| `Enemy_Flying_Shoot` | Flying blob | row 3 columns 2-4 | 12 | No |
| `Enemy_Flying_Death` | Flying blob | row 4 columns 3-6 | 8 | No |
| `Enemy_GroundGoober_Spawn` | Ground goober | row 1 columns 1-3 | 10 | No |
| `Enemy_GroundGoober_Move` | Ground goober | row 2 columns 1-6 | 8 | Yes |
| `Enemy_GroundGoober_Shoot` | Ground goober | row 3 columns 4-6 | 12 | No |
| `Enemy_GroundGoober_Death` | Ground goober | row 4 columns 3-6 | 8 | No |
| `Boss_Idle` | Boss | row 1 columns 1-6 | 8 | Yes |
| `Boss_Attack` | Boss | row 2 columns 1-6 | 10 | No |
| `Boss_Damage` | Boss | row 3 columns 1-6 | 10 | No |
| `Boss_Death` | Boss | row 4 columns 1-6 | 8 | No |
| `Projectile_PlayerTrail` | Generated bullet core + TrailRenderer | no baked trail frame | Runtime | Yes |
| `Projectile_EnemyTrail` | Generated bullet core + TrailRenderer | no baked trail frame | Runtime | Yes |
| `Projectile_BossTrail` | Generated bullet core + TrailRenderer | no baked trail frame | Runtime | Yes |
| `Impact_Burst` | Projectiles | row 3 columns 4-6 | 14 | No |
| `Gore_ImpactSplat` | Gore | row 1 columns 1-4 | 12 | No |
| `Gore_Drip` | Gore | row 1 columns 5-6 or row 2 drips | 8 | Optional |

## Text To Add In Unity UI

All readable UI text should be created as Unity UI text, preferably TextMeshPro if available. Keep sprite text decorative only.

| Text | Where it appears | Style | Size range | Color | Animate | Space |
|---|---|---|---:|---|---|---|
| Main Menu title | Main menu top/center | chunky arcade title | 64-96 | off-white with red accent | subtle pulse | Screen |
| Start Demo button | Main menu button | bold button label | 28-40 | off-white | hover/press scale | Screen |
| Settings button | Main menu button | bold button label | 28-40 | off-white | hover/press scale | Screen |
| Quit button | Main menu button | bold button label | 28-40 | off-white | hover/press scale | Screen |
| Pause title | Pause overlay top | bold title | 56-80 | off-white | quick fade in | Screen |
| Resume button | Pause menu | bold button label | 28-40 | off-white | hover/press scale | Screen |
| Restart button | Pause/death menu | bold button label | 28-40 | off-white | hover/press scale | Screen |
| Main Menu button | Pause/death/victory | bold button label | 28-40 | off-white | hover/press scale | Screen |
| Victory text | Victory overlay | bold celebratory title | 56-88 | gold/off-white | pop/shine | Screen |
| Death/restart text | Death overlay | distressed bold title | 48-76 | red/off-white | short shake/fade | Screen |
| Ready / Set / Go intro text | Level start center | bold arcade text | 56-88 | white/yellow/green | pop per word | Screen |
| VSync | Settings row label | compact UI label | 20-30 | off-white | no | Screen |
| Resolution | Settings row label | compact UI label | 20-30 | off-white | no | Screen |
| Fullscreen | Settings row label | compact UI label | 20-30 | off-white | no | Screen |
| Master Volume | Settings row label | compact UI label | 20-30 | off-white | no | Screen |
| SFX Volume | Settings row label | compact UI label | 20-30 | off-white | no | Screen |
| Music Volume | Settings row label | compact UI label | 20-30 | off-white | no | Screen |
| Aim Mode | Settings section label | compact UI label | 20-30 | off-white | no | Screen |
| 8-Direction Aim | Settings segmented option | compact option | 18-28 | off-white | selected highlight | Screen |
| Free Aim | Settings segmented option | compact option | 18-28 | off-white | selected highlight | Screen |
| Upgrade floating texts | Pickup/upgrade reward area | bold readable popup | 24-42 | match upgrade color | rise/fade | World or screen |
| Boss warning text | Boss intro/attack warning | alarm label | 36-56 | red/yellow | flash briefly | Screen |
| Tooltip/help text | Settings/inventory/details | compact body | 16-24 | soft gray/off-white | fade | Screen |

Upgrade floating text examples:

- Damage Up
- Fire Rate Up
- Multishot
- Piercing Shots
- Shield Up
- Bouncy Bullets
- Parallel Shots

## Shader And Renderer Rules

- Normal `SpriteRenderer`: player, enemies, boss body, environment, crates, props.
- UI `Image`: HUD, menus, hearts, bars, buttons, toggles, upgrade icons in menus.
- Particle texture: gore droplets, meat chunks, projectile impacts, sparkle bursts.
- Glow/trail shader: active bullets, boss charge, selected upgrade glows, projectile streaks.
- Do not apply heavy glow to player/enemy base sprites; readability matters more.

## Required Background System For Prompt 2

Add a required visual system named `SubtleGrayscaleDriftingBackgroundShader / BackgroundMotionController`.

Requirements:

- Subtle, grayed-out abstract 2D shapes drifting behind gameplay.
- Must not move UI.
- Must preserve gameplay readability.
- Inspector-tunable speed, opacity, scale, contrast, shape density, and gray tint.
- Optional layered/parallax motion if simple.
- Works at 1920x1080 or higher.
- Lightweight enough for constant gameplay use.
- Compatible with a later CRT/bulge screen effect.

## Placeholder And Approval Notes

- Preferred upgrade icons are final enough to use directly.
- Alternate upgrade icons are placeholders/backups.
- UI and environment sheets require alpha-bound slicing because they contain non-uniform grouped elements.
- Room/background images were intentionally not added; rooms should be assembled as prefabs from environment props and gameplay implementation.
- Remaining visual risk: a few intentionally pink/red sprites may be counted by automated purple-pixel scans, but visual checkerboard QA shows the purple backgrounds removed without obvious art damage.
