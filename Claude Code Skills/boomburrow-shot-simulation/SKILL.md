---
name: boomburrow-shot-simulation
description: Work on Boomburrow projectile physics, deterministic shot resolution, wind, aim preview, damage falloff, direct hits, and shot request/result contracts. Use when changing firing behavior, projectile paths, blast damage, terrain impact rules, or keeping local and Photon Fusion play consistent.
---

# Boomburrow Shot Simulation

Use this skill for any change that affects how a shot is aimed, simulated, resolved, displayed, or replayed.

## Core Files

- `Assets/Boomburrow/Scripts/Match/MatchTypes.cs`
- `Assets/Boomburrow/Scripts/Match/MatchResolver.cs`
- `Assets/Boomburrow/Scripts/Simulation/ProjectileSimulator.cs`
- `Assets/Boomburrow/Scripts/Match/TurnManager.cs`
- `Assets/Boomburrow/Scripts/Units/AimController.cs`
- `Assets/Boomburrow/Scripts/Net/Fusion/NetworkMatch.cs`
- `Assets/Boomburrow/Scripts/Weapons/WeaponDefinition.cs`

## Determinism Rules

- Keep `MatchResolver.Resolve()` pure with respect to scene state.
- Keep `ProjectileSimulator.Simulate()` fixed-step and data-only.
- Do not use Unity physics colliders for authoritative hit resolution.
- Do not use `Time.deltaTime`, wall-clock time, unseeded randomness, scene object lookup, or MonoBehaviour state inside the canonical resolver.
- If a new simulation input is needed, add it to `MatchSimContext`, `ShotRequest`, or weapon data.

## Local And Network Consistency

- `TurnManager` builds a `ShotRequest` and `MatchSimContext`, then replays `ShotResult` into the scene.
- `NetworkMatch` replicates shot intent by RPC, then every client resolves and replays the same deterministic shot.
- `AimController` uses `ProjectileSimulator` for preview; keep its launch math and sim parameters aligned with `MatchResolver`.
- Update both local and network call sites if a shot contract changes.

## Damage And Impact Rules

- Terrain hits set `TerrainHit` and may create a `CarveEvent`.
- Unit hits set `DirectHitUnit`.
- Blast damage uses linear falloff from impact center to `weapon.blastRadius`.
- Direct hits should continue to guarantee at least full weapon damage.
- Off-map shots should produce a path but no carve and no damage.

## Change Workflow

1. Read the core files listed above.
2. Decide whether the change is data, physics, resolution, input, replay, or presentation.
3. Update the smallest shared layer possible.
4. Ensure aim preview, local play, and online replay all use the same parameters.
5. Validate direct hit, terrain hit, off-map miss, and wind-affected shots.

