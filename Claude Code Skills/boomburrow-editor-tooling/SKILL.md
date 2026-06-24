---
name: boomburrow-editor-tooling
description: Create or maintain Boomburrow Unity Editor scripts and tooling. Use when building menu commands, scene builders, prefab builders, asset setup helpers, WebGL build automation, SpriteShape setup, lighting/post-processing setup, or scripts under Assets/Boomburrow/Editor that create Boomburrow -> menu items.
---

# Boomburrow Editor Tooling

Use this skill when creating editor-only tools, including scripts that add Unity top-menu commands like `Boomburrow -> Build Player`.

## Editor Script Location

- Put editor-only scripts under `Assets/Boomburrow/Editor`.
- Use namespace `Boomburrow.EditorTools`.
- It is acceptable for editor scripts to use `UnityEditor`, `UnityEditor.SceneManagement`, `PrefabUtility`, `AssetDatabase`, `EditorBuildSettings`, and `BuildPipeline`.
- Never reference editor-only scripts from runtime scripts.

## Typical Tool Types

- Scene builders for `Main`, `Match`, and `Network`
- Prefab builders for tanks, projectiles, network objects, or reusable UI
- ScriptableObject asset generators for weapons and terrain profiles
- Texture/material setup helpers for tank art, terrain art, normals, and URP 2D lighting
- Build helpers for WebGL/itch.io export
- Build Settings helpers that keep scene order correct

## MenuItem Pattern

```csharp
using UnityEditor;

namespace Boomburrow.EditorTools
{
    public static class ExampleTool
    {
        [MenuItem("Boomburrow/Example Tool")]
        public static void Run()
        {
            // Editor-only setup here.
        }
    }
}
```

## Scene Builder Rules

- Make builders idempotent where possible.
- Create missing folders before creating assets.
- Use stable asset paths under `Assets/Boomburrow`.
- Save generated scenes to `Assets/Scenes`.
- Add generated scenes to `EditorBuildSettings`.
- Use `EditorUtility.SetDirty`, `AssetDatabase.SaveAssets`, and `AssetDatabase.Refresh` after asset changes.
- Prefer assigned scene references over runtime search.

## Common Builder Responsibilities

- Create camera, lighting, terrain, background, audio, EventSystem, HUD canvas, and match/network managers.
- Instantiate prefabs through `PrefabUtility.InstantiatePrefab`.
- Save prefabs through `PrefabUtility.SaveAsPrefabAsset`.
- Ensure weapon assets exist and are wired into local, menu, and network scenes.
- Configure URP 2D materials and SpriteShape terrain assets.

## Validation

1. Confirm editor scripts compile only in the Editor assembly.
2. Run the specific menu item or batch-mode `-executeMethod`.
3. Open regenerated scenes and check inspector references.
4. Check `ProjectSettings/EditorBuildSettings.asset` includes `Main`, `Match`, and `Network`.
5. Verify generated assets include matching `.meta` files.

