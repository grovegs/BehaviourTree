# CLAUDE.md

## Commands

```bash
dotnet build
dotnet format
dotnet test
dotnet pack -c Release
```

## Code Rules

- Use initializers only in constructor bodies, not field declarations (except for static constants and simple static readonly values)
- Use zero-allocation APIs (Span\<T\>, ReadOnlySpan\<T\>, stackalloc, etc.) when available
- net10.0 supports most optimizations natively
- netstandard2.1 includes Span\<T\>/ReadOnlySpan\<T\> natively
- For netstandard2.1: use official NuGet packages only when needed (e.g., `System.Threading.Channels`, `Microsoft.Bcl.TimeProvider`)
- When no official package exists, write polyfills in `Polyfills/` using C# 14 extension members
- Follow `.editorconfig` naming: `_camelCase` for private fields, `s_camelCase` for static, `IPascalCase` for interfaces
- Seal implementation classes unless designed for inheritance
- Interface-first design for public APIs
- Use readonly for fields that don't change after construction
- Use ArgumentNullException.ThrowIfNull(), ArgumentOutOfRangeException.ThrowIfGreaterThan(), and ObjectDisposedException.ThrowIf() for validation
- For thread-safe classes: use volatile int _disposed with Interlocked for disposal
- For single-threaded classes: use bool _disposed
- Create separate concurrent implementations when thread safety is needed (e.g., ObjectPool vs ConcurrentObjectPool)
- Only use volatile and Interlocked when concurrent access is required

## Performance Rules

- Avoid LINQ in hot paths (use for loops instead)
- Prefer structs for small data types (< 16 bytes)
- Use ArrayPool\<T\> for temporary buffers
- Use stackalloc for small allocations (< 1KB)
- Use FrozenDictionary/FrozenSet only when a collection is built once and read many times per entry; it costs about 10× more to build than Dictionary, and on netstandard2.1 it is a plain Dictionary copy
- Use ImmutableArray for immutable collections
- Use List\<T\> for mutable collections
- Prefer ValueTask over Task when result is often synchronous

## Testing Rules

- Use xUnit v3
- No mocking frameworks (no Moq)
- Create private test doubles as nested classes within test files
- Name test doubles with "Fake" prefix (e.g., FakeServiceProvider); types the test works on use "Test" (e.g., TestNode)
- Make test doubles private sealed nested classes
- Test file names mirror source file names with "Tests" suffix
- Each test file must be self-contained
- Use AAA pattern (Arrange-Act-Assert)
- Test method naming: MethodName_Condition_Expected

## Architecture

- Core library targets: `net10.0` (AOT enabled) and `netstandard2.1`
- `BehaviourNode` owns the node lifecycle and records the state; nodes never set it themselves. It and the built-in nodes are not generic, because calls inside generic classes are slow on Mono and IL2CPP; `BehaviourNode<TContext>` only passes the context to custom nodes
- `GroveGames.BehaviourTree.Generator` writes the builder methods for `[BehaviourNode]` classes and ships inside the core NuGet package
- Unity integrations live in `Integrations/`, each with its own asmdef that compiles only when the other package is installed
- Polyfills in `Polyfills/` folder for netstandard2.1 compatibility
- Unity package extends core via `netstandard2.1` dependency
- Godot addon extends core via `net10.0` dependency

## Unity/Godot Engine Code Rules

- Never throw C# exceptions (ArgumentNullException, ArgumentException, etc.) in engine implementations
- Use engine-specific error handling instead:
    - Unity: `Debug.LogError()`, `Debug.LogWarning()`, `Debug.Assert()`
    - Godot: `GD.PushError()`, `GD.PushWarning()`, `GD.Assert()`
- Check parameters for null and provide fallback values with engine logging
- Example Unity: `if (settings == null) { Debug.LogError("Settings cannot be null"); settings = CreateInstance<Settings>(); }`
- Example Godot: `if (settings == null) { GD.PushError("Settings cannot be null"); settings = new(); }`

## Unity/Godot Configuration Patterns

**Unity Settings:**

- The core has `I<Name>Settings` and a plain `<Name>Settings`. The Unity asset is `Unity<Name>Settings`, a ScriptableObject that implements the interface, stored at `Assets/Settings/GroveGames/<Name>Settings.asset`
- The editor registers the asset as an `EditorBuildSettings` config object and as a preloaded asset in Player Settings, so every build profile ships it. A build processor does the same before each build
- `GetOrCreate()` returns the config object in the Editor and the preloaded asset in a player. Never load settings with `Resources`
- Settings provider in Editor/ folder using UI Toolkit (PropertyField, VisualElement)
- No singletons - settings accessed via GetOrCreate()
- Factory accepts settings instance for DI-friendly architecture

**Unity C# Configuration:**

- Unity projects must include `csc.rsp` file in `Assets/` directory to enable C# 10 features:

    ```text
    -langversion:10
    -nullable:enable
    ```

- This enables nullable reference types and C# 10 language features (pattern matching, global usings, etc.)
- Required for compatibility with the core library that uses modern C# features
- The `csc.rsp` file is in the Unity project, not the package root (Unity compiles the project, not individual packages)

**Godot Settings:**

- Use Resource for project-wide settings (stored at res://addons/)
- Resource path registered in ProjectSettings for runtime access
- [GlobalClass] partial class inheriting from Resource
- No singletons - settings accessed via GetOrCreate()
- ResourceLoader.Load() for runtime (path from ProjectSettings)
- Factory accepts settings instance for DI-friendly architecture
- Optional: Reference same resource via [Export] in nodes for DI

## Agent Skills

- The rules for game code that uses this package are an agent skill. Its source is `skills/grovegames-behaviourtree/`: `SKILL.md` holds the rules that apply everywhere, `unity.md` and `godot.md` hold only what differs in that engine. An engine file is optional.
- The release writes the skill each engine package ships, the same way it copies the README and the license: `SKILL.md` followed by the engine file, when there is one. Never edit the copies under `Skills~/` or `addons/`; the next release replaces them.
- The NuGet package ships `skills/grovegames-behaviourtree/SKILL.md` as it is.
