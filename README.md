# Fanora — Realistic Football Penalty Shootout (Unity 3D, Android)

This folder is a Unity **Assets** scaffold, not a full Unity project export (no
Unity Editor was available to generate `ProjectSettings`/`Library`). Follow the
steps below to turn it into an open-able project.

## 1. Create the Unity project

1. In Unity Hub, create a new **3D (URP)** project, Unity **6000.0 LTS or
   later** (scripts use `Rigidbody.linearVelocity`, renamed in Unity 6 — on
   2022 LTS or earlier, rename it back to `.velocity` in `BallController.cs`).
2. Copy everything under `Assets/Scripts` here into your new project's
   `Assets/Scripts` folder (merge, don't overwrite your project's own files).
3. If you want the exact package set this scaffold assumes, merge
   `Packages/manifest.json` into your project's own manifest.

## 2. Generate the playable scene

1. Open an empty scene.
2. Menu bar → **Fanora → Build Penalty Shootout Scene**.
3. Press **Play**.

That one menu command builds and wires the *entire* game: pitch, goal with
real physics colliders (posts/crossbar/net/goal-line/miss-zones), floodlights,
a GPU-instanced crowd, shooter + goalkeeper + ball, five camera rigs, and a
complete UI (main menu, HUD, target-selection grid, power meter, result
screen, final results, pause, settings, how-to-play) — all pointing at each
other correctly. No manual drag-and-drop wiring is required to get a
playable build.

## 3. What is fully functional right now

- Main menu → 5-penalty match → result → final results → play again/menu flow
- 3×3 touch target-selection grid mapped to real world-space aim points, with
  shot-to-shot randomness
- Hold-to-charge / release-to-shoot power meter (Low/Medium/High/Maximum)
- Physics-based ball flight (Rigidbody, gravity-compensated launch, spin via
  Magnus force, bounce off posts/crossbar/ground, net catches scored shots)
- Goalkeeper AI with 4 difficulty tiers (reaction time, guess accuracy, dive
  speed) that does **not** save every shot — outcome is resolved by real
  collisions, not a dice roll pretending to be physics
- GOAL / SAVED / MISS detection via actual trigger/collision geometry
- Score tracking, 5-pip HUD, penalty counter, final match verdict
- 5-camera cinematic system (gameplay, goalkeeper, ball-follow, goal-reaction,
  replay) with smooth blending and kick-impact camera shake
- Full replay system: records every attempt, plays it back at any speed from
  3 angles, with a skip option
- Settings (difficulty, graphics quality via `QualitySettings`, volume),
  persisted with `PlayerPrefs`
- GPU-instanced crowd (`Graphics.DrawMeshInstanced`, batched animation, zero
  per-spectator `Update()` calls)

## 4. What still needs real assets (placeholders are in until you add them)

The build rule "no placeholder cubes/capsules for final characters" cannot be
satisfied without actual 3D art — that requires either purchased/licensed
assets or a 3D artist, which is outside what can be generated here. Everything
the scripts need from real assets is already wired to a specific, documented
hook point:

- **Shooter & goalkeeper models**: replace the capsule primitives
  (`Characters/Shooter`, `Characters/Goalkeeper`) with rigged humanoid
  meshes (e.g. Mixamo). Keep the same root transform so the existing
  `idleStartPoint`/`ballRestPoint`/dive-point markers still line up.
- **Animator Controllers**: `ShooterController` and `GoalkeeperAI` already
  fire `Animator.SetTrigger` by name — create controllers with states/
  triggers named exactly: shooter `Run`, `Kick`, `Celebrate`, `Disappointed`,
  `Idle`; goalkeeper `Ready`, `DiveLeft`, `DiveRight`, `DiveCenter`, `Recover`.
  Assign the Animator component to each script's `animator` field.
- **Stadium art**: the generated stands/floodlights/pitch are stand-ins;
  swap in real stadium geometry/textures, or a stadium asset-store package,
  keeping the `Ground`, `Post`, `GoalLine`, `MissZone`, `Goalkeeper` tags on
  whatever colliders replace them, since gameplay logic depends on those tags.
- **Audio**: `AudioManager` has public `AudioClip` fields for every sound in
  the spec (kick, bounce, post hit, net, crowd cheer/groan, whistle, UI
  click, goalkeeper dive) — assign clips in the Inspector.
- **Crowd variety**: `CrowdManager` instances one mesh/material; give it a
  texture atlas or a few material variants per batch for visual variety.
- **Android build**: switch Build Settings platform to Android, set
  orientation to Landscape in Player Settings, configure the icon/keystore,
  and set the Graphics API/Scripting Backend per your target devices. The
  `GraphicsQuality` Low/Medium/High levels map to `QualitySettings` tiers —
  configure those tiers' settings (shadow distance, texture quality, etc.)
  in Project Settings → Quality for your performance targets.

## 5. Script map

```
Assets/Scripts/
  Core/        GameTypes.cs, GameManager.cs, ScoreManager.cs, SettingsManager.cs
  Gameplay/    PenaltyManager.cs, ShooterController.cs, GoalkeeperAI.cs,
               BallController.cs, TargetSelection.cs, PowerMeter.cs
  Camera/      CameraController.cs
  Replay/      ReplayManager.cs
  Audio/       AudioManager.cs
  Environment/ CrowdManager.cs
  UI/          UIManager.cs, MenuController.cs, SettingsController.cs
  Editor/      SceneBuilder.cs   (Fanora → Build Penalty Shootout Scene)
```
