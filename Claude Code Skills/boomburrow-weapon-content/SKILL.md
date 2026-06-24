---
name: boomburrow-weapon-content
description: Add, tune, explain, or debug Boomburrow weapon content. Use for WeaponDefinition ScriptableObjects, weapon balance, terrain effects, projectile colors/scales, arsenal UI, scene-builder weapon creation, and weapon behavior that should remain a sidegrade rather than raw damage escalation.
---

# Boomburrow Weapon Content

Use this skill when changing the arsenal or explaining how weapons work.

## Core Files

- `Assets/Boomburrow/Scripts/Weapons/WeaponDefinition.cs`
- `Assets/Boomburrow/Weapons/*.asset`
- `Assets/Boomburrow/Scripts/Match/MatchResolver.cs`
- `Assets/Boomburrow/Scripts/Units/CritterUnit.cs`
- `Assets/Boomburrow/Scripts/Units/AimController.cs`
- `Assets/Boomburrow/Scripts/UI/MainMenu.cs`
- `Assets/Boomburrow/Scripts/Presentation/ProjectileView.cs`

## Existing Arsenal Baseline

- `Mortar`: damage 34, blast 2.2, crater 2.0, speed 1.00
- `HeavyShell`: damage 46, blast 2.6, crater 3.0, speed 0.90
- `Sniper`: damage 42, blast 1.2, crater 1.0, speed 1.65
- `Cluster`: damage 26, blast 3.2, crater 1.6, speed 1.00
- `Spade`: damage 10, blast 1.0, crater 2.6, speed 1.05
- `Sprout`: damage 6, blast 1.0, build 1.8, speed 1.00

## Content Rules

- Treat weapons as data-driven sidegrades.
- Balance weapons by terrain interaction, blast shape, speed, and utility, not only damage.
- Keep weapon fields compatible with `MatchResolver`, `ProjectileView`, `AimController`, menu weapon demos, local match, and network match.
- Prefer Unity's asset workflow for ScriptableObject assets.
- If editor tooling regenerates weapon assets, update that tooling when adding default weapons.

## Adding A Weapon

1. Add or update the `WeaponDefinition` asset under `Assets/Boomburrow/Weapons`.
2. Ensure Match, Main, and Network scenes receive the weapon in their weapon lists.
3. If a builder script exists, add the weapon to the default deck there too.
4. Verify projectile color, explosion color, blast radius, terrain radius, terrain op, and speed multiplier.
5. Test local shot, aim preview, menu demo shot, and online replay if possible.

## Avoid

- Do not add weapon-specific branches to `TurnManager` or `NetworkMatch` unless the weapon genuinely needs a new contract.
- Do not duplicate local-only and network-only weapon behavior.
- Do not make a weapon depend on scene objects from inside `MatchResolver`.

