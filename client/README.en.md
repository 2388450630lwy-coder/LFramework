# Unity Game Client Project

## Project Introduction

This project is a Unity-based game client framework that integrates HybridCLR hot updates, Luban data configuration, YooAsset resource management, and other features, providing a complete solution for game development.

## Tech Stack

- **Unity 2022.3+** - Game Engine
- **HybridCLR** - Hot update solution, supports full AOT and Hot Update interoperability
- **YooAsset** - Resource management system, supports multiple loading modes
- **Luban** - Data configuration tool, supports Excel editing and code generation
- **GameLogger** - Lightweight logging system, supports channels and priority
- **GameDebugger** - Runtime debugging tool, provides various debug windows

## Core Modules

### HybridCLR Hot Update Module

HybridCLR is the core hot update solution for this project, providing complete AOT and Hot Update interoperability capabilities:

- Supports seamless switching between Editor environment and Physical Device environment
- Automatically handles AOT generic dependencies
- Deeply integrated with YooAsset, assemblies loaded as AssetBundles
- Supports incremental compilation, fast compile speed

### YooAsset Resource Management

YooAsset provides a unified resource loading interface, supporting:

- **Editor Simulate Mode**: Test hot update code without building
- **Offline Mode**: Local resource loading
- **Online Mode**: CDN resource updates
- **Three Package Types**: Res Package, Table Package, DLL Package

### Luban Data Configuration

Luban provides a complete data configuration solution:

- Excel editor supports cell editing, undo, redo, search
- One-click generation of C# code and data files
- Strict type validation and error hints
- Supports Bean, Enum, and Table data structures

### Event System

EventManager provides two event modes:

- **Strong-typed Events**: Compile-time safe, supports any type
- **Integer Events**: High performance, suitable for high-frequency scenarios
- Supports Middleware extensions
- Complete registration and broadcast logging

### Debug System

GameDebugger provides various runtime debugging capabilities:

- **Console Window**: Log viewing and filtering
- **GM Window**: Game Master commands
- **Hierarchy Window**: Scene object tree
- **Memory Window**: Memory usage analysis
- **FPS Counter**: Performance monitoring

## Project Structure

```
Assets/
├── Scripts/
│   ├── HotPatch/          # Hot update code
│   │   ├── Core/          # Core framework (GameCenter, EventManager, etc.)
│   │   ├── Tables/        # Luban generated table code
│   │   └── GamePlay/      # Gameplay logic
│   ├── Patch/             # Startup and hot update flow
│   │   ├── Component/     # Common components
│   │   ├── InitialCtrl/   # Initialization UI control
│   │   ├── Procedure/     # Flow state machine
│   │   └── Settings/      # Configuration resources
│   ├── Editor/            # Editor tools
│   │   ├── Luban/         # Luban configuration editor
│   │   └── Event/         # Event debug window
│   └── ThirdParty/        # Third-party libraries
│       ├── GameLogger/    # Logging system
│       └── GameDebugger/  # Debugging tools
├── GameRes/               # Game resources
│   ├── Art/               # Art resources (Sound effects, VFX, UI, etc.)
│   ├── DLL/               # AOT assemblies
│   └── Table/             # Table data
└── Resources/             # Unity resources

../Tables/                 # Sibling of client: Luban sources and tools
├── Excel/                 # Excel data configuration
├── Tools/                 # Luban toolchain
└── README.md              # Configuration documentation
```

## Quick Start

### Environment Requirements

- Unity 2022.3 or higher
- .NET Standard 2.1
- HybridCLR Plugin (Install via Package Manager)

### Configuration Steps

1. Open project, import HybridCLR plugin
2. Configure `PatchSettings` resources (PatchResourcesConfig, PatchHybridConfig)
3. Edit Luban tables and generate code
4. Select run mode (Editor Simulate / Offline / Online)
5. Build and test

### Development Flow

1. **Table Development**: Edit Excel using `游戏框架/Luban/配表编辑器` menu
2. **Hot Update Development**: Write code in `Assets/Scripts/HotPatch` directory
3. **Debug Run**: Open each data directory using `游戏框架/打开目录` menu
4. **Hot Update Build**: Build resources via `HybridCLR/Build/BuildAssets` menu

## Development Standards

### Code Style

- Follow C# coding standards (see `.cursor/skills/csharp-code-style.mdc`)
- Use PascalCase for naming classes and methods
- Use `_camelCase` prefix for private fields
- Use `Async` suffix for async methods

### Event Registration

- Prefer strong-typed events
- Remember to unregister events at appropriate times
- Avoid frequent registration/unregistration in Update

### Logging Standards

- Use `GameLogger.Log()` instead of `Debug.Log()`
- Specify appropriate Channel and Priority
- Production environment should only output necessary logs

## Frequently Asked Questions

### HybridCLR Build Failure

Ensure the HybridCLR plugin is installed and configured correctly in `Project Settings > HybridCLR Settings`.

### Table Import Error

Check if the Excel format complies with Luban specifications, use `游戏框架/Luban/配表编辑器` menu to open the editor and view error messages.

### Resource Loading Failure

Check if the URL configured in `PatchServerTypeEnum` is correct according to the resource configuration, and confirm the target server is reachable.

## Related Documents

- [Luban Configuration Documentation](../Tables/README.md)
- [Development Records](DevRecord/DevRecord.md)
- [Framework Documentation](DevRecord/FrameWork.md)

## License

This project follows relevant open-source licenses.