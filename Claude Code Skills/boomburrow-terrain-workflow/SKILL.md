---
name: boomburrow-terrain-workflow
description: Work on Boomburrow procedural and destructible terrain, heightfield generation, craters, build/mound terrain operations, SpriteShape or mesh terrain rendering, and terrain sync from seed plus carve log. Use for terrain bugs, terrain rendering changes, generation tuning, or terrain-network consistency.
---

# Boomburrow Terrain Workflow

Use this skill whenever terrain generation, terrain deformation, or terrain rendering is involved.

## Core Files

- `Assets/Boomburrow/Scripts/Terrain/DestructibleTerrain.cs`
- `Assets/Boomburrow/Scripts/Terrain/TerrainField.cs`
- `Assets/Boomburrow/Scripts/Terrain/TerrainGenerator.cs`
- `Assets/Boomburrow/Scripts/Terrain/CarveEvent.cs`
- `Assets/Boomburrow/Scripts/Terrain/MeshTerrainRenderer.cs`
- `Assets/Boomburrow/Scripts/Terrain/SpriteShapeTerrainRenderer.cs`
- `Assets/Boomburrow/Scripts/Terrain/ITerrainRenderer.cs`

## Source Of Truth

- `TerrainField` is the authoritative terrain model.
- `DestructibleTerrain` owns the field, seed, and ordered carve log.
- Renderers rebuild visuals from `TerrainField`; they should not own gameplay geometry.
- Terrain reconstruction should work from seed plus ordered `CarveEvent` data.

## Terrain Operations

- `TerrainOp.Crater` removes terrain.
- `TerrainOp.Build` adds terrain.
- `TerrainOp.None` leaves terrain intact.
- Weapons produce terrain operations through `WeaponDefinition.terrainOp` and `terrainRadius`.
- Projectile collision checks the heightfield, not Physics2D colliders.

## Determinism Rules

- Keep generation deterministic for a given seed and settings.
- Keep carve application deterministic and ordered.
- Do not introduce scene-dependent terrain state into simulation.
- Keep terrain bounds consistent across local and network scenes.

## Change Workflow

1. Identify whether the issue is generation, carve math, rendering, tank settling, or network reconstruction.
2. Read `TerrainField` and `DestructibleTerrain` before editing renderers.
3. If changing carve behavior, verify both crater and build operations.
4. If changing rendering, verify mesh and SpriteShape paths if both are supported.
5. If changing scene defaults, update editor tooling so regenerated scenes keep the change.

