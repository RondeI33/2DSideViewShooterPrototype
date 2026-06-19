# Sprite Sheet Index

Use the transparent processed PNGs under `Assets/GeneratedPreview/Processed` for sprites, animations, prefabs, particles, and UI. Keep `Assets/GeneratedPreview/Source` as untouched reference art. All source sheets had a purple/magenta generated background; processed copies are rebuilt by `Assets/Editor/GeneratedAssetPipelineUtility.cs`.

Sprites are imported as `SpriteMode: Multiple` by `Assets/Editor/CuteGoreShooterBuilder.cs`. UI and environment sheets use connected alpha-component bounds because the shapes are irregularly packed. Character, enemy, boss, upgrade, gore, and projectile reference sheets use trimmed grid cells: the grid selects the authored frame, then transparent padding is trimmed. Do not import UI/environment/projectile VFX as plain equal squares.

## Pipeline Settings

- Cleanup source: `Tools/Generated Assets/Rebuild Processed Sprite Sheets`
- Import-only source: `Tools/Generated Assets/Reapply Processed Sprite Import Settings`
- Color key: configurable in `GeneratedAssetPipelineUtility.DefaultColorKey`
- Tolerance: `StrictTolerance = 78`, `SoftTolerance = 128`, `FeatherPixels = 2`
- Pixels per unit: 100 unless a later gameplay prefab needs a different scale
- Default pivot: center `(0.5, 0.5)`
- Texture use: alpha transparency enabled, mipmaps disabled, bilinear filtering, uncompressed

## Sheet Summary

| Processed file | Category | Gameplay use | Size | Cell size | Rows | Columns | Frames | Cleanup | Slice | Pivot | PPU | FPS | Loop |
|---|---|---|---:|---:|---:|---:|---:|---|---|---|---:|---:|---|
| `Boss/Boss_AbstractMeatMachine_Sheet.png` | Boss | Abstract meat machine boss states, attacks, damage, death | 1536x1024 | Tight bounds | Visual bands | Mixed | Auto | Yes | Alpha bounds | Center | 100 | 8-10 | Mixed |
| `Enemies/Enemy_FlyingBlob_Sheet.png` | Enemies | Flying enemy spawn, flight, shoot, hurt, death | 1536x1024 | Tight bounds | Visual bands | Mixed | Auto | Yes | Alpha bounds | Center | 100 | 8-12 | Mixed |
| `Enemies/Enemy_GroundGoober_Sheet.png` | Enemies | Ground enemy idle, move, shoot, hurt, death | 1536x1024 | Tight bounds | Visual bands | Mixed | Auto | Yes | Alpha bounds | Center | 100 | 8-12 | Mixed |
| `Environment/Environment_TilesProps_Sheet.png` | Environment | Tiles, props, crates, lamps, grates, skull/rock props | 1586x992 | Tight bounds | Visual bands | Mixed | Auto | Yes | Alpha bounds | Center | 100 | N/A | N/A |
| `Gore/Gore_BloodMeatSplats_Sheet.png` | Gore | Blood decals, meat chunks, particles, impact residue | 1536x1024 | Tight bounds | Visual bands | Mixed | Auto | Yes | Alpha bounds | Center | 100 | 10-14 | Mostly non-loop |
| `Player/Player_AimShoot_Sheet.png` | Player | Player aim directions, shooting frames, back/idle variants | 1536x1024 | Tight bounds | Visual bands | Mixed | Auto | Yes | Alpha bounds | Center | 100 | 10-12 | Mixed |
| `Player/Player_CoreLocomotion_IdleWave_RunJumpCrouch_Sheet.png` | Player | Idle, wave, run, jump, crouch, basic hit poses | 1536x1024 | Tight bounds | Visual bands | Mixed | Auto | Yes | Alpha bounds | Center | 100 | 10-12 | Mixed |
| `Player/Player_SpecialStates_GroundPound_BallDeath_Sheet.png` | Player | Ground pound, ball state, ball roll, impact, death | 1536x1024 | Tight bounds | Visual bands | Mixed | Auto | Yes | Alpha bounds | Center | 100 | 10-14 | Mixed |
| `Projectiles/Projectiles_PlayerEnemyBoss_CleanVFX_Sheet.png` | Projectiles | Reference/VFX art for projectile shapes, trails, impacts, swirls | 1536x1024 | Trimmed cells | 4 | 6 | 24 | Yes | Trimmed grid | Center | 100 | 12-18 | Mixed |
| `UI/UI_HUDMenuComponents_Sheet.png` | UI | HUD hearts, bars, slots, buttons, toggles, sliders | 1536x1024 | Tight bounds | Visual bands | Mixed | Auto | Yes | Alpha bounds | Center | 100 | N/A | N/A |
| `UpgradeIcons/UpgradeIcons_All_AlternateSheet.png` | UpgradeIcons | Alternate upgrade icon set / backup theme | 1536x1024 | Tight bounds | Visual bands | Mixed | Auto | Yes | Alpha bounds | Center | 100 | N/A | N/A |
| `UpgradeIcons/UpgradeIcons_All_PreferredStrict9Theme_Sheet.png` | UpgradeIcons | Preferred upgrade icon theme; current game uses seven original upgrades | 1881x836 | Tight bounds | Visual bands | Mixed | Auto | Yes | Alpha bounds | Center | 100 | N/A | N/A |

## Boss/Boss_AbstractMeatMachine_Sheet.png

- Intended prefab: `Boss_AbstractMeatMachine`
- Rows: 4, columns: 6, frames: 24
- Cell size: 256x256
- Slice: alpha bounds
- Animation FPS: 8 idle, 10 attack/damage, 8 death
- Collider expectation: large central body collider, separate weak-point trigger around the eye if needed
- Row 1: idle/meat machine breathing cycle, readable front-facing boss core
- Row 2: attack charge and projectile emission poses
- Row 3: damaged/enraged boss variants with brighter reds and eye changes
- Row 4: collapse, gore pile, death aftermath, final inert chunks
- Frame order: left-to-right per row
- Key poses: row 1 column 1 idle base, row 2 columns 4-6 firing, row 3 columns 1-3 damage, row 4 columns 1-6 death
- Skippable frames: row 1 columns 2/4 if idle needs fewer frames; row 3 duplicate damage pulses
- Looping: idle/charge loops; attack bursts and death do not loop
- Text/UI notes: no baked text

## Enemies/Enemy_FlyingBlob_Sheet.png

- Intended prefab: `Enemy_FlyingBlob`
- Rows: 4, columns: 6, frames: 24
- Cell size: 256x256
- Slice: alpha bounds
- Animation FPS: 10 flight, 12 attack, 8 death
- Collider expectation: circular body collider; wings/antenna should not be collision-critical
- Row 1: portal/spawn frames followed by happy/neutral flight bases
- Row 2: standard flight loop, six readable wing/body positions
- Row 3: hurt/aim/fire sequence with muzzle glow and projectile trail frames
- Row 4: hit, dizzy, bloody death, splat, corpse/gore aftermath
- Frame order: left-to-right per row
- Key poses: row 1 column 1 portal, row 1 column 3 spawn complete, row 2 columns 1-6 flight loop, row 3 columns 2-4 shoot, row 4 columns 3-6 death
- Skippable frames: row 2 columns 2/5 if flight is too long; row 4 columns 5/6 if corpse state is static
- Looping: flight loops; spawn, shoot, hurt, death do not loop
- Text/UI notes: no baked text

## Enemies/Enemy_GroundGoober_Sheet.png

- Intended prefab: `Enemy_GroundGoober`
- Rows: 4, columns: 6, frames: 24
- Cell size: 256x256
- Slice: alpha bounds
- Animation FPS: 8 idle/move, 12 attack, 8 death
- Collider expectation: capsule or circle collider centered low on the body; projectile spawn point at mouth/side
- Row 1: teleport/spawn sparkle and idle base poses
- Row 2: idle/move squish poses
- Row 3: alert, hurt, shooting buildup and firing frames
- Row 4: hurt reaction, death, splat, corpse pieces
- Frame order: left-to-right per row
- Key poses: row 1 column 1 spawn marker, row 2 columns 1-6 locomotion loop, row 3 columns 4-6 attack, row 4 columns 3-6 death
- Skippable frames: row 2 columns 2/5 if movement needs a shorter loop
- Looping: idle/move loops; spawn, attack, damage, death do not loop
- Text/UI notes: no baked text

## Environment/Environment_TilesProps_Sheet.png

- Intended prefabs: `Crate`, `BulletBlockingCrate`, `HalfPlatform`, `Lamp`, vents, pipes, rocks, skull props
- Rows: 5 visual bands, mixed manual columns
- Cell size: variable
- Slice: alpha bounds
- Animation FPS: N/A except lamps can optionally flicker at 6-8 FPS if duplicated/tinted
- Collider expectation: rectangular colliders for tiles/crates/platforms, small trigger or no collider for lamps/decoration
- Row/band 1: square metal tiles, cracked tiles, grates, slime-edged tile variants, crate
- Row/band 2: platforms, ledges, hazard strip, wall chunks, small tech boxes
- Row/band 3: crates, warning panels, mesh/grate pieces, skull tile, green liquid blocks
- Row/band 4: pipes, vents, lamps, dangling chain, small wall controls
- Row/band 5: large vents, fan, hanging prop, rocks, skyline rubble, skull, fleshy wall patch
- Frame order: alpha-bound sprites sorted top-to-bottom, left-to-right; do not use equal grid
- Key poses: crates, bullet-blocking crate, half platform, lamp, skull, fleshy wall patch
- Skippable frames: duplicate tile variants if the first playable room needs fewer props
- Looping: N/A
- Text/UI notes: no baked text

## Gore/Gore_BloodMeatSplats_Sheet.png

- Intended prefabs: `BloodSplatDecal`, `MeatParticle`, optional hit-burst particle sprites
- Rows: 4, columns: 6, frames: 24
- Cell size: 256x256
- Slice: alpha bounds
- Animation FPS: 12 impact splats, 10 drips, 14 particle bursts
- Collider expectation: decals and particles should not block; optional trigger only for cleanup zones
- Row 1: radial blood splats and hanging drips
- Row 2: floor pools, organs, mounds, meat piles
- Row 3: spray droplets and small debris clusters
- Row 4: meat chunks, bones, eye pieces, slime/goop and mixed residue
- Frame order: left-to-right per row
- Key poses: row 1 columns 1-4 impact splats, row 2 columns 1-3 puddles, row 4 columns 1-4 chunks
- Skippable frames: small droplet clusters if particle count gets expensive
- Looping: no looping except optional dripping effects
- Text/UI notes: no baked text

## Player/Player_AimShoot_Sheet.png

- Intended prefab: `Player`
- Rows: 4, columns: 6, frames: 24
- Cell size: 256x256
- Slice: alpha bounds
- Animation FPS: 10 aim transitions, 12 fire, 8 idle backs
- Collider expectation: one capsule/circle body collider; weapon sprite should not be collision-critical
- Row 1: aim-up/diagonal and upward shooting frames with muzzle flashes
- Row 2: side aiming, side firing, and down/diagonal aim variants
- Row 3: downward/vertical aim and firing direction coverage
- Row 4: back-facing/neutral support poses for 8-direction aiming
- Frame order: left-to-right per row
- Key poses: row 1 columns 3-6 up/diagonal firing, row 2 columns 1-4 side fire, row 3 columns 2-4 down fire
- Skippable frames: intermediate aim holds when implementing instant 8-direction aiming
- Looping: aim holds can loop/static; firing bursts do not loop
- Text/UI notes: no baked text

## Player/Player_CoreLocomotion_IdleWave_RunJumpCrouch_Sheet.png

- Intended prefab: `Player`
- Rows: 4, columns: 6, frames: 24
- Cell size: 256x256
- Slice: alpha bounds
- Animation FPS: 8 idle/wave, 12 run, 10 jump/crouch
- Collider expectation: capsule/circle body collider with crouch scale adjustment if used
- Row 1: idle and wave poses
- Row 2: run/move loop and front-facing transition poses
- Row 3: jump, fall, crouch, low-profile poses
- Row 4: hit, stun, celebration, damage/death setup poses
- Frame order: left-to-right per row
- Key poses: row 1 column 1 idle, row 1 columns 3-6 wave, row 2 columns 1-6 run, row 3 columns 1-4 jump/crouch
- Skippable frames: wave extras if idle needs to stay short; row 4 extras until damage states exist
- Looping: idle and run loop; jump/crouch transitions do not loop unless held
- Text/UI notes: no baked text

## Player/Player_SpecialStates_GroundPound_BallDeath_Sheet.png

- Intended prefab: `Player`
- Rows: 4, columns: 6, frames: 24
- Cell size: 256x256
- Slice: alpha bounds
- Animation FPS: 12 ball/roll, 14 ground pound, 8 death
- Collider expectation: smaller circular collider in ball mode; wider impact trigger during ground pound
- Row 1: ball setup, ground pound windup, slam/impact states
- Row 2: side/diagonal ball and movement transitions
- Row 3: rolling ball loop and impact/motion smear frames
- Row 4: hurt, star impact, death, corpse/splat aftermath
- Frame order: left-to-right per row
- Key poses: row 1 columns 3-6 ground pound, row 3 columns 1-4 ball loop, row 4 columns 4-6 death
- Skippable frames: row 2 directional transitions if ball movement is simple
- Looping: ball roll loops; ground pound and death do not loop
- Text/UI notes: no baked text

## Projectiles/Projectiles_PlayerEnemyBoss_CleanVFX_Sheet.png

- Intended prefabs: VFX/reference only. Live `PlayerBullet`, `EnemyBullet`, and `BossProjectile` prefabs use generated trail-free bullet core sprites under `Assets/Materials`.
- Rows: 4, columns: 6, frames: 24
- Cell size: 256x256
- Slice: trimmed grid cells for reference/VFX frames
- Animation FPS: 14-18 projectile trails, 12 impacts, 10 swirls when used as non-collider VFX
- Collider expectation: small circle colliders; impact VFX sprites should not collide
- Row 1: blue player bullets, beams, streaks, stars
- Row 2: orange enemy bullets, arrows, spreads, diamonds
- Row 3: purple/boss or special projectiles and bright impact bursts
- Row 4: circular swirls, tornado shapes, rings, thin beam trails
- Frame order: left-to-right per row
- Key poses: row 1 blue projectile family, row 2 orange projectile family, row 3 purple/special projectile family and impact bursts
- Runtime rule: do not use frames with baked streaks as bullet bodies. Bullet body sprites are generated clean cores and `TrailRenderer` adds the trail in code.
- Looping: looping only for swirls/trails; impacts do not loop
- Text/UI notes: no baked text

## UI/UI_HUDMenuComponents_Sheet.png

- Intended prefabs: `HUD`, `InventorySlot`, menu buttons, settings controls
- Rows: 5 visual bands, mixed manual columns
- Cell size: variable
- Slice: alpha bounds
- Animation FPS: N/A except button press can use 2-3 frame color/scale animation in UI
- Collider expectation: UI Image/Button only; no physics colliders
- Row/band 1: hearts, health/progress bars, skull markers, large panel frame
- Row/band 2: thinner bars, menu button frames, large inventory/panel slots
- Row/band 3: square slots, small slots, play/pause/settings/back buttons
- Row/band 4: check/cancel/play/refresh buttons, sliders, small controls
- Row/band 5: toggles, large button frames, circular color chips
- Frame order: alpha-bound UI elements sorted top-to-bottom, left-to-right; create 9-slice borders where needed
- Key poses: hearts, bar fills, button frames, slots, toggles, sliders
- Skippable frames: duplicate panel frames until menus are built
- Looping: N/A
- Text/UI notes: all readable text should be added with Unity UI text, not baked into sprites

## UpgradeIcons/UpgradeIcons_All_AlternateSheet.png

- Intended prefab/use: backup upgrade icons and placeholder icon states
- Rows: 4, columns: 8, frames: 32
- Cell size: 192x256
- Slice: alpha bounds
- Animation FPS: N/A, optional glow pulse in UI shader
- Collider expectation: UI Image or pickup SpriteRenderer trigger only
- Row 1: alternate framed upgrade badges
- Row 2: alternate square/button upgrade badges
- Row 3: alternate projectile/ability streak icons
- Row 4: alternate glow/burst versions
- Frame order: left-to-right per row
- Key poses: use row 1 for inventory, row 3 for floating pickup popups, row 4 for selected/glowing state
- Skippable frames: any alternate not selected by final UI theme
- Looping: no sprite animation required
- Text/UI notes: upgrade names/descriptions should be Unity UI text

## UpgradeIcons/UpgradeIcons_All_PreferredStrict9Theme_Sheet.png

- Intended prefab/use: preferred upgrade icon set
- Rows: 4, columns: 9, frames: 36
- Cell size: 209x209
- Slice: alpha bounds
- Animation FPS: N/A, optional glow pulse in UI shader
- Collider expectation: UI Image or pickup SpriteRenderer trigger only
- Row 1: primary framed badges
- Row 2: square inventory/button badges
- Row 3: projectile/floating pickup badges
- Row 4: selected/glowing badges
- Column 1 effect: damage up / power gem
- Column 2 effect: fire rate or cooldown reduction / clock
- Column 3 effect: multishot or ammo burst / blue bullets
- Column 4 effect: piercing or critical shot / gold star-check
- Column 5 effect: bullet speed or wave shot / cyan wave
- Column 6 effect: reload, magazine, or ammo capacity / yellow rounds
- Column 7 effect: movement speed / green arrow
- Column 8 effect: shield, armor, or health buffer / pink shield
- Column 9 effect: explosive gore burst / red splat
- Key poses: row 1 for pickups, row 2 for inventory, row 3 for floating texts, row 4 for selected/active state
- Skippable frames: alternate rows if only one icon state is needed
- Looping: no sprite animation required
- Text/UI notes: upgrade names/descriptions should be Unity UI text
