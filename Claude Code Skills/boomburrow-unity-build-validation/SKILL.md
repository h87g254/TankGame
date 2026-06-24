---
name: boomburrow-unity-build-validation
description: Validate, rebuild, and package the Boomburrow Unity project. Use for Unity compile checks, scene regeneration, generated prefab/asset wiring, build settings, WebGL export, itch.io build setup, and avoiding unwanted Library/Temp/build-output churn.
---

# Boomburrow Unity Build Validation

Use this skill for verification, generated scene work, and build preparation.

## Project Facts

- Unity version: `6000.5.0f1`
- Build scenes:
  - `Assets/Scenes/Main.unity`
  - `Assets/Scenes/Match.unity`
  - `Assets/Scenes/Network.unity`
- Web build output: `Builds/Web`
- Runtime code root: `Assets/Boomburrow`

## Validation Workflow

1. Check code compile first when possible.
2. If scene wiring changed, prefer a scene builder when one exists.
3. Confirm `ProjectSettings/EditorBuildSettings.asset` lists Main, Match, and Network.
4. For WebGL, keep Brotli compression and decompression fallback enabled for itch.io.
5. Review generated diffs carefully before committing scenes, prefabs, or `.meta` files.

## Repository Hygiene

- Do not edit or commit `Library`, `Temp`, `Logs`, or generated build output unless explicitly requested.
- Be cautious with `.meta` files; Unity asset moves/creates usually require matching metadata.
- If Unity is unavailable, report that validation could not be run and give the exact command or menu item that should be run.

## Batch Mode Pattern

Use the installed Unity editor matching `ProjectSettings/ProjectVersion.txt` when available. A typical Windows batch-mode call is:

```powershell
& "D:\Unity\6000.5.0f1\Editor\Unity.exe" -batchmode -projectPath "F:\TankGame" -quit -logFile "Logs\Validation.log"
```

Adjust the Unity path if the editor is installed elsewhere.

