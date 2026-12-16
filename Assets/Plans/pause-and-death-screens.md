# Project Overview
- Game Title: Evolution Protocol (repository name; no title change).
- High-Level Concept: Extend the existing 2D top-down combat scene with a pause overlay and a terminal death overlay. Players can interrupt gameplay safely and restart the current level after dying.
- Players: Existing single-player scene.
- Inspiration / Reference Games: Not specified; follow the existing HUD rather than introducing a new visual direction.
- Tone / Art Direction: Existing pixel-art world with readable Canvas UI; reuse existing HUD font/style where practical.
- Target Platform: Standalone Windows 64-bit.
- Screen Orientation / Resolution: Landscape, matching the existing 1920x1080 Canvas reference resolution with responsive scaling.
- Render Pipeline: Universal RP, Unity 6000.6.0f1.

# Game Mechanics
## Core Gameplay Loop
Keep existing movement, melee attacks, bow attacks and enemy encounters unchanged. Escape toggles Playing <-> Paused. Paused freezes simulation and blocks gameplay commands; Resume or Escape returns to play. Reaching zero HP transitions once to GameOver, freezes gameplay, and shows a prompt. A new keyboard press restarts the active scene, resetting health, enemies and projectiles to their scene-authored starting state. GameOver takes precedence over Paused and cannot be dismissed by Resume.

Implementation approach: one scene-local game-state controller owns Playing, Paused and GameOver, time scale and overlays. This avoids conflicting pause/death flags. Alternative: independent pause and death controllers require coordination and can accidentally resume a dead game; not selected for this small feature. Retain the scene-authored uGUI pattern instead of introducing a second UI framework.

## Controls and Input Methods
- Verified Project Settings activeInputHandler=2 (Both); existing gameplay uses UnityEngine.InputSystem and PlayerInput SendMessages. Keep that backend and existing bindings.
- Create controller-owned event-driven InputActions for Pause (<Keyboard>/escape) and Restart (<Keyboard>/anyKey), independent of gameplay PlayerInput so menus still respond at timeScale=0.
- Enable Restart only in GameOver. Require keys held at death to be released before accepting a new press, and ignore the death-transition frame. Thus a held attack key or the lethal frame's input cannot restart automatically. Escape counts as a restart key during GameOver rather than opening pause.
- Disable gameplay PlayerInput while Paused/GameOver; preserve and restore its previous enabled state when resuming. Add gameplay-state guards to direct attack/shoot methods too, because timeScale alone does not stop callbacks or direct method calls.
- Clear cached movement on pause/resume and verify held movement resumes correctly without sticking. Do not globally disable the EventSystem or its InputSystemUIInputModule.
- Pause panel has a selectable Resume button with keyboard/mouse support. Preserve/restore cursor visibility and lock state as needed. No settings, quit menu, audio mixer changes or new gameplay bindings requested.

# UI
Use an additional Screen Space Overlay Canvas with CanvasScaler ScaleWithScreenSize, reference 1920x1080, sorting above HealthUI Canvas. Keep the existing HUD intact. Use full-screen translucent dark raycast-blocking backdrops, centered panels, high-contrast text and the existing HUD font asset. Both panels start hidden. The controller lives on an always-active scene object, not on the player or an initially inactive panel.

Pause wireframe:
```text
+------------------------------------------+
|        dimmed, frozen game world         |
|                 PAUSED                   |
|               [ Resume ]                 |
|          Press Esc to resume             |
+------------------------------------------+
```
Death wireframe:
```text
+------------------------------------------+
|        dimmed, frozen game world         |
|                GAME OVER                 |
|          Press any key to restart        |
+------------------------------------------+
```
Use anchored/stretch backgrounds and centered content; check readability at smaller windows and different aspect ratios. Select Resume when pause opens and clear menu selection when it closes.

# Key Asset & Context
## Verified project context
- Assets/Scenes/SampleScene.unity is loaded and enabled in build settings.
- Player has Rigidbody2D, Animator, PlayerInput, PlayerController2D, Player_bow and PlayerHealth.
- HealthUI Canvas already has Slider and TextMeshProUGUI; PlayerHealth references both correctly. Canvas sorting=0 and reference resolution=1920x1080.
- Existing EventSystem has InputSystemUIInputModule. Reuse it; do not create duplicates.
- Assets/Sprites/Scripts/PlayerHealth.cs: ChangeHealth(int amount) clamps StatsManager.currentHealth, updates HUD, then currently disables the Player at zero HP. Replace that final behavior with an idempotent game-over transition. Check zero HP at initialization too.
- Assets/Sprites/Scripts/StatsManager.cs: scene-local singleton with maxHealth=10/currentHealth=10 in this scene; no DontDestroyOnLoad. Scene reload restores authored stats. Its singleton should clear Instance when the owning object is destroyed so restarts are clean.
- Assets/Sprites/Scripts/PlayerController2D.cs: OnMove(InputValue), OnAttack(InputValue), Knockback(...), and cached movement consumed in FixedUpdate. OnAttack performs immediate overlap/damage and must be guarded.
- Assets/Sprites/Scripts/Player_bow.cs: OnMove(InputValue), OnShoot(InputValue), Shoot(). Shoot instantiates immediately and must be guarded even if called directly.
- Assets/Sprites/Scripts/Enemy_Combat.cs: Attack() calls ChangeHealth then Knockback. Health and Knockback guards must tolerate GameOver beginning during that call.
- Assets/Sprites/Settings/InputSystem_Actions.inputactions: existing Player bindings; do not modify this asset for controller-owned menu actions.
- Dependency inspection via AssetDatabase.GetDependencies confirms SampleScene references the gameplay scripts and input asset; the inspected non-recovery scenes did not show other dependents of these scripts. Recheck dependent assets before implementation edits. Do not modify recovery scenes or package source.

## Create / modify
- Create Assets/Sprites/Scripts/GameStateController.cs: scene-local state owner, serialized overlay and PlayerInput references; TogglePause(), ResumeGame(), TriggerGameOver(), RestartGame(), and read-only state/gameplay-blocked access. Subscribe/unsubscribe InputAction callbacks and dispose owned actions.
- Modify PlayerHealth.cs: report death once, reject health changes when gameplay is blocked, retain existing clamping/HUD updates and null checks; no polling required for normal damage. Use the same zero-HP path in Start.
- Modify PlayerController2D.cs: block gameplay commands while frozen, clear cached movement, guard Knockback after death, preserve normal combat behavior.
- Modify Player_bow.cs: block move/shoot commands while frozen, including direct Shoot().
- Modify StatsManager.cs: clear singleton in OnDestroy only if this object owns Instance; preserve authored stat defaults.
- Modify SampleScene.unity: create GameStateController object and overlay Canvas/panels, wire existing PlayerInput, health/controller references, Resume button and existing font.
- Tests: use available project test infrastructure if present; do not install test packages without checking compatibility/necessity. Otherwise perform documented runtime checks.

# Implementation Steps
1. Reconfirm dependencies, loaded scene wiring and available input/uGUI packages before editing. Inspect PlayerInput's enabled/current/default map behavior and existing UI module actions at runtime to preserve startup behavior. Dependencies: approval of this plan.
2. Implement GameStateController.cs with explicit state transitions, independent menu InputActions, gameplay input suspension and safe cleanup. Save the pre-pause timeScale and restore it on resume; death retains the freeze. Restart resets timeScale to the normal scene-start value before reload and rejects duplicate loads. Cleanup restores any time/cursor state owned by this controller so exiting play mode or unloading cannot leave the editor/game frozen. Dependencies: Step 1.
3. Integrate PlayerHealth.cs with the controller, using one terminal death transition and initial-zero handling. Integrate PlayerController2D.cs and Player_bow.cs guards, cached-input reset and safe direct-call behavior. Add StatsManager singleton cleanup. Keep optional controller lookup/null behavior safe for other scenes with these scripts. Dependencies: Step 2.
4. Create and wire the overlay UI in SampleScene.unity, using existing EventSystem and HUD style. Start with hidden panels, render above HUD and connect Resume to ResumeGame(). Controller starts active even if Player is disabled. Dependencies: Steps 2–3.
5. Verify compile/import, scene reference completeness and state transition behavior. Exercise keyboard and button interaction at timeScale=0; refine only layout and behavior within this feature. Dependencies: Steps 3–4.
6. Run repeated pause/death/restart tests and a Windows build or build-settings sanity check as available. Save only intended scene/script edits. Dependencies: Step 5.

# Verification & Testing
- Startup: overlays hidden, full authored health 10/10, normal movement/melee/bow/enemies, no missing references or new console errors.
- Escape opens pause exactly once per press; second Escape or Resume closes it. Rapid toggles never leave mismatched state/overlay/timeScale.
- While paused, player/enemy/projectile positions, physics, animations and scaled cooldowns do not advance. Movement, melee and bow commands, including direct Shoot(), cause no gameplay side effects. UI remains responsive.
- Resume restores the prior timeScale and gameplay input state. Movement keys pressed/released while paused do not cause stuck movement or queued attacks.
- Lethal damage and damage below zero clamp HP to zero, update the HUD and show GameOver once. Initial zero HP uses the same path. Further damage/healing does not revive or retrigger a dead run.
- GameOver overrides Paused; Resume cannot revive it. Verify enemy Attack's follow-up Knockback is safe when its damage caused death.
- Holding an attack/movement key at death does not immediately restart. Release it and press any keyboard key (including Escape) to restart. Multiple simultaneous keys trigger only one reload.
- Restart reloads SampleScene with full authored health, initial player/enemy positions, no old arrows, hidden overlays, working input and restored timeScale. Repeat at least three times to catch singleton/subscription leaks.
- Stop Play Mode while paused or dead; re-enter and confirm normal timeScale and no duplicate callback subscriptions.
- Layout checks: 1920x1080, 1280x720 and a resized non-16:9 window; titles/prompt/button remain readable and backdrop covers viewport.
- Verify existing health HUD and combat still behave normally outside frozen states. Validate scene remains enabled in build settings and keyboard pause/restart works in a standalone Windows build if build tooling is available.
