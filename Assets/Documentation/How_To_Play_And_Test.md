# How To Play And Test

Start from `Assets/Scenes/MainMenu.unity`. The builder also sets MainMenu as the editor Play Mode start scene.

Keyboard/mouse:
- Move: WASD or arrow keys
- Jump: Space
- Crouch/down: crouch on the crate-style solid floor. Drop-through half platforms are supported by the Player prefab, but default generated chunks keep the path flat and obstacle-free.
- Ground pound: Down while airborne
- Shoot: Left mouse or Enter
- Free aim: mouse by default
- Pause: Escape
- Confirm/menu: Mouse click or Enter on focused UI

Controller:
- Move/menu: left stick or d-pad
- Jump/confirm: south button
- Shoot: right trigger
- Free aim: right stick by default
- Pause: Start/Menu

Debug/tuning:
- `LevelGenerator.debugShortRun` shortens the level.
- `LevelGenerator.debugStartNearBoss` starts near the boss.
- `LevelGenerator.forceUpgradeDrops` makes enemies always drop upgrades.
- `LevelGenerator.invincibleDebug` makes the player invincible.
- `LevelGenerator.showSpawnDebugGizmos` draws chunk/boss/activation gizmos.

Suggested smoke test:
1. Open MainMenu and press Start Demo.
2. Wait for Ready/Set/Go to finish, then move, jump, crouch, and shoot along the straight generated path.
3. Pause with Escape, change settings, resume.
4. Use `debugShortRun` or `debugStartNearBoss` to reach the boss quickly.
5. Defeat the boss and verify Victory appears.
