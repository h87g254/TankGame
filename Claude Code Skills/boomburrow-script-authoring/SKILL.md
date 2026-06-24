---
name: boomburrow-script-authoring
description: Create or modify Boomburrow runtime Unity C# scripts. Use when adding MonoBehaviours, gameplay managers, UI adapters, presentation effects, input handlers, ScriptableObject definitions, helper classes, or runtime systems under Assets/Boomburrow/Scripts.
---

# Boomburrow Runtime Script Authoring

Use this skill when creating or editing normal runtime C# scripts.

## Runtime Script Locations

- Gameplay orchestration: `Assets/Boomburrow/Scripts/Match`
- Deterministic simulation: `Assets/Boomburrow/Scripts/Simulation`
- Units and input: `Assets/Boomburrow/Scripts/Units`
- Terrain: `Assets/Boomburrow/Scripts/Terrain`
- Weapons: `Assets/Boomburrow/Scripts/Weapons`
- UI: `Assets/Boomburrow/Scripts/UI`
- Presentation: `Assets/Boomburrow/Scripts/Presentation`
- Audio: `Assets/Boomburrow/Scripts/Audio`
- Networking: `Assets/Boomburrow/Scripts/Net/Fusion`
- Core helpers: `Assets/Boomburrow/Scripts/Core`

## Script Style

- Use namespace `Boomburrow` for runtime scripts.
- Prefer `sealed` classes for concrete MonoBehaviours unless inheritance is intended.
- Use `[Header]`, `[Tooltip]`, and serialized public fields consistently with existing scripts.
- Keep comments concise and useful.
- Keep deterministic logic out of MonoBehaviours when it must match local and online play.
- Reuse existing helper types such as `MatchSimContext`, `ShotRequest`, `ShotResult`, `TerrainField`, `CarveEvent`, `WeaponDefinition`, and `UiKit`.

## Runtime Safety Rules

- Do not use `UnityEditor` APIs in runtime scripts.
- Do not put runtime scripts under an `Editor` folder.
- Keep gameplay authority and presentation separate.
- Avoid `FindObjectOfType` in hot paths. Prefer assigned references or known singletons already used by the project.
- For networked behavior, check both local and Fusion paths before adding state.
- If a script affects shot results, preserve deterministic simulation rules.

## Creating A New Runtime Script

1. Choose the folder based on ownership.
2. Use namespace `Boomburrow`.
3. Add serialized fields for scene references and tuning knobs.
4. Wire the script through an existing scene/prefab or document the required inspector wiring.
5. If the script must be generated into scenes, update or create editor tooling separately.
6. Validate compile and, when relevant, play mode behavior in `Main`, `Match`, and `Network`.

## Quick Template

```csharp
using UnityEngine;

namespace Boomburrow
{
    public sealed class ExampleRuntimeScript : MonoBehaviour
    {
        [Header("Refs")]
        public Transform target;

        [Header("Tuning")]
        public float speed = 1f;

        private void Update()
        {
            if (target == null) return;
        }
    }
}
```

