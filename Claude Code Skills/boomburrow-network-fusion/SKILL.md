---
name: boomburrow-network-fusion
description: Work on Boomburrow Photon Fusion online 1v1 multiplayer, including room launch, shared-mode authority, replicated tank state, turn sync, RPC shot playback, online HUD state, Photon App Id setup messaging, and deterministic multiplayer debugging.
---

# Boomburrow Network Fusion

Use this skill when touching online play or Photon Fusion code.

## Core Files

- `Assets/Boomburrow/Scripts/Net/Fusion/NetworkLauncher.cs`
- `Assets/Boomburrow/Scripts/Net/Fusion/NetworkMatch.cs`
- `Assets/Boomburrow/Scripts/Net/Fusion/NetworkTank.cs`
- `Assets/Boomburrow/Scripts/Net/Fusion/NetworkSceneRefs.cs`
- `Assets/Boomburrow/Scripts/Net/Fusion/NetworkHudUI.cs`
- `Assets/Photon/Fusion/Resources/PhotonAppSettings.asset`

## Online Model

- Photon Fusion Shared Mode.
- Room flow starts through `NetworkLauncher`.
- Player count is capped at 2 for 1v1.
- The shared-mode master spawns the single `NetworkMatch`.
- Each client owns its own `NetworkTank` state and input authority.
- `NetworkMatch` owns replicated match state: seed, turn team, wind, shot count, winner.

## Deterministic Shot Rule

- Online play should replicate shot intent, not final terrain geometry.
- `RpcFire` sends shooter team, angle, power, and weapon index.
- Every client resolves the shot through `MatchResolver`.
- Terrain stays in sync because every client starts from the same seed and applies the same ordered shot results.
- Do not add local-only gameplay branches inside network replay.

## Authority Rules

- Only match state authority should advance turns and write shared match state.
- Each tank owner writes its own HP through `ApplyDamageIfOwned`.
- Local aiming should only be active for the local player's tank when it is their turn and both players are present.
- Keep `BothPresent` gating so one player cannot fire before the room is ready.

## Change Workflow

1. Read `NetworkLauncher`, `NetworkMatch`, and `NetworkTank` before editing online behavior.
2. Compare the online path to `TurnManager` for local parity.
3. Keep network messages small and intent-based.
4. Verify that changes work for host/master and non-master clients.
5. If connection fails, check Photon App Id setup and user-facing status text before changing gameplay code.

