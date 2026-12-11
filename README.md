# Arena

A top-down arena wave-survival roguelite built in **Unity 6 (URP)**. Survive escalating waves of enemies,
pick one of three upgrades after each wave, and see how far you get.

![Gameplay](Docs/demo.gif)

**▶ Play in your browser:** [srathore.itch.io/arena](https://srathore.itch.io/arena)  
**🎬 Gameplay trailer:** [youtu.be/THOvgOhbxhk](https://youtu.be/THOvgOhbxhk)

| | |
|---|---|
| ![Upgrades](Docs/upgrades.png) | ![Game over](Docs/gameover.png) |

## Features

- **Twin-stick combat**: move, aim, shoot and dash (invulnerable while dashing), on keyboard + mouse or gamepad
- **3 enemy types with state-machine AI on a NavMesh**: Chasers rush you; Ranged enemies keep their distance, need line of sight to shoot and back off when you get close; Tanks are slow and hit hard
- **8 designed waves, then endless mode** with health and count scaling
- **Roguelite upgrades**: weighted random pick-1-of-3 after each wave (split shot, piercing, fire rate, vitality and more), with rarity and stack limits
- **Game feel**: custom toon shader with hit flash, trauma-based screen shake, damage numbers, particle bursts, knockback, bloom and a hurt vignette
- **Full UI flow**: main menu, HUD, pause, upgrade cards and game over, built with UI Toolkit
- **Persistence**: best run, lifetime stats and settings saved as JSON
- **Accessibility**: screen shake can be turned off; volume control

## Controls

| Action | Keyboard / mouse | Gamepad |
|---|---|---|
| Move | WASD / arrows | Left stick |
| Aim | Mouse | Right stick |
| Shoot | Left mouse button | Right trigger |
| Dash | Space / Shift | A |
| Pick upgrade | Click or 1 / 2 / 3 | |
| Pause | Esc | Start |

## Technical highlights

| Area | What | Where |
|---|---|---|
| Architecture | Gameplay raises C# events; audio, VFX, damage numbers and UI subscribe. Gameplay code never references presentation code. | [`GameAudio`](Assets/_Project/Scripts/Runtime/Audio/GameAudio.cs), [`GameFeel`](Assets/_Project/Scripts/Runtime/Feel/GameFeel.cs) |
| Data-driven design | Waves, upgrades and the sound library are ScriptableObjects that designers can tune in the Inspector | [`WaveSequence`](Assets/_Project/Scripts/Runtime/Data/WaveSequence.cs), [`UpgradeDefinition`](Assets/_Project/Scripts/Runtime/Data/UpgradeDefinition.cs) |
| AI | NavMesh agents with an Idle/Chase/Attack/Retreat state machine, line-of-sight checks and hysteresis to stop state flicker | [`Enemy`](Assets/_Project/Scripts/Runtime/Enemy.cs) |
| Performance | Object pooling for everything spawned at runtime; **0 bytes of per-frame GC allocation** during heavy combat, enforced by a test | [`PoolRegistry`](Assets/_Project/Scripts/Runtime/PoolRegistry.cs), [`PerformanceTests`](Assets/_Project/Tests/PlayMode/PerformanceTests.cs) |
| Shaders | Hand-written URP HLSL shader: stepped lighting with shadows, rim light, emission and a per-renderer hit flash, SRP Batcher compatible, with ShadowCaster/Depth/DepthNormals passes | [`ToonLit.shader`](Assets/_Project/Shaders/ToonLit.shader) |
| Save system | Versioned JSON with a migration hook, atomic writes (temp file, then move) and recovery from corrupt files | [`SaveSystem`](Assets/_Project/Scripts/Runtime/Save/SaveSystem.cs) |
| Procedural audio | Every sound effect is synthesized by a Python script: original and license-free | [`Tools/generate_sfx.py`](Tools/generate_sfx.py) |
| Tooling | The whole project setup (scenes, prefabs, materials, NavMesh, data, UI wiring) is generated from code, so it is reproducible and reviewable in diffs | [`ArenaBuilder`](Assets/_Project/Scripts/Editor/ArenaBuilder.cs) |
| Testing | 32 automated tests: unit tests plus play mode tests that load the real scenes and check AI, waves, upgrades, UI, save and feel end to end | [`Tests/`](Assets/_Project/Tests) |

## Architecture

```mermaid
flowchart LR
    subgraph Gameplay
        PC[PlayerController] --> W[Weapon]
        W -->|pooled| P[Projectile]
        P -->|TakeDamage| H[Health]
        WD[WaveDirector] -->|spawns, pooled| E[Enemy AI]
        E -->|contact / ranged| H
    end

    subgraph Meta
        WD -- WaveCompleted --> US[UpgradeSystem]
        US -->|Apply| PS[PlayerStats]
        PS -.modifies.-> W
        GS[GameSession] -- GameOver --> SS[(SaveSystem JSON)]
    end

    subgraph Presentation
        GA[GameAudio]
        GF[GameFeel: shake, particles, vignette]
        DN[DamageNumbers]
        HUD[GameHud: UI Toolkit]
    end

    H -- AnyDamaged --> GA & GF & DN
    E -- Killed --> GS & GA & GF
    HUD -.reads.-> GS & WD & US
```

## Project layout

```
Assets/_Project/
  Scripts/Runtime/   gameplay, AI, data, save, audio, feel, UI controllers
  Scripts/Editor/    ArenaBuilder (generates the project), BuildScript
  Shaders/           ToonLit.shader
  UI/                UXML + USS
  Data/              waves, upgrades, sound library (ScriptableObjects)
  Tests/             EditMode + PlayMode tests
Tools/               SFX generator, demo GIF script
build.sh             command-line entry point
```

## Building and testing

Requires **Unity 6000.7** (free Personal license). Everything runs from the command line with the Editor closed:

```bash
./build.sh scene   # regenerate scenes, NavMesh, and missing prefabs/data
./build.sh test    # run all edit mode + play mode tests
./build.sh webgl   # WebGL build + Builds/Arena-WebGL.zip, ready for itch.io
./build.sh mac     # macOS app
python3 Tools/generate_sfx.py   # regenerate the sound effects
```

You can also open the project in the Editor, load `Assets/_Project/Scenes/MainMenu` and press Play.
The `Roguelite` menu has the same build commands.

## Lessons from shipping to WebGL

- **URP stripped the post-processing shader from the build.** The WebGL quality level uses a different renderer than the Editor, and
  "strip unused post-processing variants" removed `UberPost`, so the camera rendered nothing. I found it by testing the real
  build in a browser, then fixed it in the URP global settings.
- **itch.io doesn't send `Content-Encoding` headers**, so the build uses gzip with Unity's JavaScript decompression fallback.
- **GC hitches are more visible in browsers**, so the HUD only rebuilds strings when values change, damage-number strings are
  cached, and coroutines avoid `new WaitForSeconds`. A play mode test measures allocations during a 40-enemy fight.

## Credits

Design, code, shader, UI and procedurally generated audio are all original to this project.
Built with Unity 6, URP, the Input System, AI Navigation and UI Toolkit.
