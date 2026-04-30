# AGENTS.md - Unity Project: NewWorld

## Project Overview
Unity C# project using Universal Render Pipeline (URP). 3D game with character movement, camera follow, NavMesh pathfinding, and mouse-driven interaction.

## Project Structure
```
Assets/
  Script/           # All game scripts (flat structure, no subfolders)
  Scenes/           # Unity scene files
  Res/              # Resources/assets
  URPSetting/       # URP configuration
```

## Build & Compilation
This is a Unity project — there is no CLI build system. Compilation happens inside the Unity Editor.

- **Open project**: Launch Unity Hub, open `D:\Program Files\U3D\NewWorld`
- **Compile**: Unity auto-compiles on file save; or trigger via Unity menu > Assets > Reimport All
- **Solution file**: `NewWorld.sln` (auto-generated, do not edit manually)
- **Assembly**: `Assembly-CSharp.csproj` contains all scripts under `Assets/Script/`
- **No dotnet build**: Do NOT run `dotnet build` — Unity manages compilation

## Testing
- **No test infrastructure exists** — no test assemblies, no NUnit/Unity Test Framework tests
- To add tests: create `Assets/Tests/` folder, add `.asmdef` with `Test Assemblies` checked
- Run tests via Unity Test Window (Window > General > Test Runner)

## Linting & Formatting
- **No linter configured** — no `.editorconfig`, no Roslyn analyzers, no StyleCop
- Follow existing code style conventions (see below)
- IDE formatting (Rider/VS) is acceptable; Unity will reformat on import

## Code Style Guidelines

### Imports
```csharp
using System;              // System namespaces first
using System.Collections;  // (only if actually needed — avoid unused imports)
using UnityEngine;         // Unity namespaces second
using UnityEngine.AI;      // Alphabetical within each group
```
- Remove unused `using` directives (e.g., `Unity.VisualScripting` in `CameraMouseControl.cs` is unused)
- Do not include `System.Collections.Generic` unless using List/Dictionary/etc.

### Naming Conventions
| Element | Convention | Example |
|---------|-----------|---------|
| Classes | PascalCase | `MouseManager`, `PlayerManager` |
| Public fields | camelCase | `moveSpeed`, `mainCamera` |
| Private fields | camelCase | `offset`, `hotSpot` |
| Static/Singleton | PascalCase | `Instance` |
| Methods | PascalCase | `MoveToPosition`, `HandleMouseRaycast` |
| Parameters | camelCase | `destination`, `target` |
| Events | PascalCase with On prefix | `OnMouseClicked` |

### File Organization
- One MonoBehaviour per file
- Filename must match class name (e.g., `CameraFollow.cs` contains `CameraFollow`)
- Place all scripts in `Assets/Script/` (current flat structure)
- Script order: `using` → class declaration → fields → Unity lifecycle → public methods → private methods

### Unity-Specific Patterns
```csharp
// Singleton pattern (used in MouseManager, PlayerManager)
public static ClassName Instance { get; private set; }
private void Awake()
{
    if (Instance != null && Instance != this) Destroy(this.gameObject);
    else Instance = this;
}

// Inspector attributes — use [Header] for grouping, [Tooltip] for documentation
[Header("Section Name")]
[Tooltip("Description of this field")]
public float smoothSpeed = 10f;

// Lifecycle method order: Awake → Start → Update → LateUpdate → FixedUpdate
// Camera follow uses LateUpdate to avoid jitter after character movement
```

### Types & Fields
- Prefer `public` for Inspector-exposed fields (no `[SerializeField]` unless hiding from Inspector)
- Use `private` for implementation details not shown in Inspector
- Use `event Action<T>` for public events, invoke with `?.Invoke()`
- Prefer `Vector3`, `Quaternion`, `Transform` — Unity value types over custom structs

### Error Handling
```csharp
// Null checks before using references (Unity objects can be destroyed)
if (target == null) return;
if (mainCamera == null) return;

// Use Debug.Log for development logging
Debug.LogError("PlayerManager: 未绑定玩家的 NavMeshAgent！");

// Guard clauses over nested if-else
if (playerAgent == null) return;
playerAgent.SetDestination(destination);
```

### General Style
- Use Allman braces (opening brace on new line)
- Indent with 4 spaces
- Keep methods short (< 40 lines preferred)
- Remove empty `Start()`/`Update()` methods if unused
- Prefer `string interpolation` or `+` concatenation for simple cases (no preference in codebase)
- Unity event methods (`Start`, `Update`, `LateUpdate`, `Awake`) use `private` or no access modifier

## Common Pitfalls
- **Never destroy** the `Library/` folder — it contains Unity's compiled metadata
- **Do not manually edit** `.csproj` or `.sln` files — Unity regenerates them
- **NavMeshAgent**: Bake NavMesh before testing pathfinding (Window > AI > Navigation)
- **LayerMask**: Assign `interactableLayer` in Inspector; layer values are bitmasks
- **Input.GetMouseButtonDown** uses 0=left, 1=right, 2=middle

## Key Dependencies (via Unity Package Manager)
- Universal Render Pipeline (URP)
- AI Navigation (`UnityEngine.AI`)
- TextMeshPro
- Cinemachine
- Visual Scripting
- Polybrush

## Git Recommendations
- Add to `.gitignore`: `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `*.csproj`, `*.sln`
- Commit: `Assets/`, `Packages/`, `ProjectSettings/`
