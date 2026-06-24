---
name: boomburrow-ui-presentation
description: Work on Boomburrow runtime-built UI and presentation systems, including the main menu, local and network HUDs, UiKit, camera direction, projectile visuals, explosions, damage numbers, lighting, audio feedback, and reduced-motion behavior.
---

# Boomburrow UI And Presentation

Use this skill for player-facing visuals, UI, camera, effects, and audio hooks.

## Core Files

- `Assets/Boomburrow/Scripts/UI/MainMenu.cs`
- `Assets/Boomburrow/Scripts/UI/GameHud.cs`
- `Assets/Boomburrow/Scripts/UI/MatchHudUI.cs`
- `Assets/Boomburrow/Scripts/UI/NetworkHudUI.cs`
- `Assets/Boomburrow/Scripts/UI/UiKit.cs`
- `Assets/Boomburrow/Scripts/Presentation/CameraDirector.cs`
- `Assets/Boomburrow/Scripts/Presentation/ProjectileView.cs`
- `Assets/Boomburrow/Scripts/Presentation/ExplosionView.cs`
- `Assets/Boomburrow/Scripts/Presentation/MuzzleFlash.cs`
- `Assets/Boomburrow/Scripts/Presentation/DamageNumber.cs`
- `Assets/Boomburrow/Scripts/Presentation/BackgroundView.cs`
- `Assets/Boomburrow/Scripts/Audio/AudioManager.cs`
- `Assets/Boomburrow/Scripts/Audio/ProceduralAudio.cs`

## UI Model

- The UI is built at runtime with uGUI.
- `MainMenu` builds the live battlefield diorama and menu sections.
- `GameHud` is the shared base for local and network HUD styling.
- `MatchHudUI` adapts `GameHud` to `TurnManager`.
- `NetworkHudUI` adapts `GameHud` to `NetworkMatch` and connection state.
- `UiKit` holds shared UI primitives and palette.

## Presentation Rules

- Preserve the dark glass plus amber visual language unless the task asks for a redesign.
- Keep local and network HUDs visually consistent through `GameHud`.
- Route fire, explosion, game-over, and click audio through `AudioManager` when possible.
- Use `CameraDirector` for framing, following, shake, hitstop, and zoom punch.
- Respect reduced-motion behavior in the main menu.
- Keep effects presentation-only; do not move gameplay resolution into visual scripts.

## Change Workflow

1. Identify whether the change belongs to menu, shared HUD, local HUD adapter, network HUD adapter, camera/effects, or audio.
2. If both local and online should change, update `GameHud` or `UiKit` first.
3. If only one mode should change, update the correct adapter.
4. Verify UI controls still call `AimController.RequestFire()` or weapon-cycle hooks correctly.
5. Check that text, buttons, and overlays fit at the intended reference resolution.

