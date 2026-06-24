---
name: boomburrow-architecture
description: Map and explain the TankGame / Boomburrow Unity project architecture. Use when orienting to the codebase, answering where a feature lives, planning a change, or checking which systems own gameplay, terrain, networking, UI, scenes, prefabs, assets, or build settings.
---

# Boomburrow Architecture

Use this skill to get oriented before making or explaining project-level changes.

## Project Identity

- Repository/project product name: `TankGame`
- Game/code namespace and in-game title: `Boomburrow`
- Unity version: `6000.5.0f1`
- Runtime root: `Assets/Boomburrow`
- Main scenes: `Assets/Scenes/Main.unity`, `Assets/Scenes/Match.unity`, `Assets/Scenes/Network.unity`
- Key packages: URP 2D, Unity Input System, uGUI, 2D SpriteShape, Photon Fusion

## First Files To Read

- `Assets/Boomburrow/Scripts/Match/TurnManager.cs`
- `Assets/Boomburrow/Scripts/Match/MatchTypes.cs`
- `Assets/Boomburrow/Scripts/Match/MatchResolver.cs`
- `Assets/Boomburrow/Scripts/Simulation/ProjectileSimulator.cs`
- `Assets/Boomburrow/Scripts/Terrain/DestructibleTerrain.cs`
- `Assets/Boomburrow/Scripts/Net/Fusion/NetworkMatch.cs`
- `Packages/manifest.json`
- `ProjectSettings/EditorBuildSettings.asset`

## Ownership Map

- Match flow: `Scripts/Match`
- Deterministic projectile simulation: `Scripts/Simulation` plus `MatchResolver`
- Terrain model and rendering: `Scripts/Terrain`
- Tanks, aim, and player state: `Scripts/Units`
- Weapon data: `Scripts/Weapons` and `Assets/Boomburrow/Weapons`
- Presentation effects: `Scripts/Presentation`
- Runtime UI: `Scripts/UI`
- Online play: `Scripts/Net/Fusion`
- Optional editor tools: `Assets/Boomburrow/Editor`

## Architectural Rules

- Preserve the deterministic boundary: `MatchResolver` and `ProjectileSimulator` must not read scene objects, Unity physics state, `Time.deltaTime`, or unseeded randomness.
- Keep live scene mutation in orchestrators such as `TurnManager` and `NetworkMatch`.
- Do not duplicate gameplay rules separately for local and online play.
- Treat `seed + ordered shot/carve events` as the foundation for terrain synchronization.
- Avoid editing `Library`, `Temp`, generated build output, or unrelated project settings unless required.

## Working Pattern

1. Use `rg --files Assets/Boomburrow` to map relevant files.
2. Read the local and network versions of any system you touch.
3. Identify whether the change belongs in simulation, orchestration, presentation, content, editor setup, or build validation.
4. Make the smallest scoped change that respects existing ownership.
5. Validate with Unity compile/play/build checks when possible.

