# Implementation Status

Playable end-to-end loop implemented by split runtime scripts under `Assets/Scripts/CuteGoreShooter` and `CuteGoreShooterBuilder.cs`.

Implemented systems:
- Main Menu first in Build Settings and as the editor Play Mode start scene, plus Settings, Pause, Death, Restart, Victory UI.
- Keyboard/mouse and controller polling through the Unity Input System.
- Player movement, fixed jump, crouch collider resize, one-way drop-through support, Ready/Set/Go input lock, 3-heart health, 1.13s i-frames, shield, hit feedback, death flow.
- Free mouse/right-stick aim by default, with optional 8-direction aim in settings.
- Pooled player, enemy, and boss projectiles using clean generated bullet-core sprites with code-driven glow/trails, bounce, and pierce upgrades.
- Ground pound ball mode with cooldown, impact wait, jump-buffer bounce, wall/boss bounce, normal-enemy kill, splats, shake, hit stop.
- Flying Blob and Ground Goober enemies with activation triggers, readable telegraphs, cooldown-limited volleys/bursts, gore death, 25% upgrade drops.
- Generated straight-line level from five chunk prefabs with safe continuous crate-style floors, no pits, a stretched backdrop tile, thickened crate ground art, no default blocking obstacles, activation triggers, and boss trigger.
- Processed sprite sheets are sliced by tight alpha bounds instead of equal grid cells so irregular UI/environment/object art is not cut through.
- Seven original upgrades; the three extra upgrades from the previous pass were removed.
- Boss intro, three attack patterns, no minions, HP bar, boss death, victory transition.
- Audio manager with placeholder routed SFX/music and live persisted settings.
- HUD hearts, progress/boss bar, right-side reflowing inventory, floating upgrade text.
- Bright readable background and animated UI panels.

Temporary placeholders:
- Audio clips are procedural placeholder WAV files under `Assets/Audio`.
- Some VFX use sprite particles and splat decals rather than bespoke authored effects.
- Projectile sheet streak/beam art is treated as VFX/reference; live bullet prefabs use trail-free generated core sprites so code trails are never baked into collision sprites.
- Runtime text uses Unity UI Text because TextMeshPro is not installed in the package list.
