# GroveGames Behaviour Tree

[![Build Status](https://github.com/grovegs/BehaviourTree/actions/workflows/release.yml/badge.svg)](https://github.com/grovegs/BehaviourTree/actions/workflows/release.yml)
[![Checks](https://github.com/grovegs/BehaviourTree/actions/workflows/checks.yml/badge.svg)](https://github.com/grovegs/BehaviourTree/actions/workflows/checks.yml)
[![Latest Release](https://img.shields.io/github/v/release/grovegs/BehaviourTree)](https://github.com/grovegs/BehaviourTree/releases/latest)
[![NuGet](https://img.shields.io/nuget/v/GroveGames.BehaviourTree)](https://www.nuget.org/packages/GroveGames.BehaviourTree)

A behaviour tree framework for AI in C#, with **Unity** and **Godot** integrations. Nodes have a clear lifecycle and a typed context, trees are described with a fluent builder, and ticking a tree allocates nothing.

## Table of Contents

- [Features](#features)
- [Installation](#installation)
  - [.NET](#net)
  - [Unity](#unity)
  - [Godot](#godot)
- [Getting Started](#getting-started)
  - [The Context](#the-context)
  - [Creating Nodes](#creating-nodes)
  - [Building a Tree](#building-a-tree)
  - [Running a Tree](#running-a-tree)
- [Built-in Nodes](#built-in-nodes)
- [Custom Decorators and Composites](#custom-decorators-and-composites)
- [Analyzers](#analyzers)
- [Blackboard](#blackboard)
- [Unity Integration](#unity-integration)
  - [Dependency Injection](#dependency-injection)
  - [Settings](#settings)
  - [Visual Debugger](#visual-debugger)
  - [Developer Tools](#developer-tools)
- [Godot Integration](#godot-integration)
- [Migrating from 1.x](#migrating-from-1x)
- [Contributing](#contributing)
- [License](#license)

## Features

- **Reliable lifecycle**: every node that was entered gets exactly one `Exit`, and `Abort` only when it was interrupted.
- **Typed context**: nodes and conditions receive your own context type, so lambdas can be `static` and capture nothing.
- **Generated builder methods**: `[BehaviourNode]` on `MoveNode` gives you `.Move(...)`, with services resolved for you.
- **No allocations** on `Start`, `Tick` and `Stop`.
- **Its own clock**: a tree's time only moves in `Tick`, so cooldowns pause with the tree.
- **AOT friendly**: works with IL2CPP and NativeAOT. Targets `netstandard2.1` and `net10.0`.
- **Unity integration**: dependency injection, settings, a visual debugger and an on-device view.
- **Godot integration**: a debugger panel in the Godot editor.

## Installation

### .NET

```bash
dotnet add package GroveGames.BehaviourTree
```

### Unity

Install `GroveGames.BehaviourTree` with [NuGetForUnity](https://github.com/GlitchEnzo/NuGetForUnity); it holds the core library and the source generator. Then add the package via **Package Manager → Add package from git URL**:

```text
https://github.com/grovegs/BehaviourTree.git?path=src/unity/com.grovegames.behaviourtree
```

Alternatively, download the `.tgz` from the [latest release](https://github.com/grovegs/BehaviourTree/releases/latest) and add it as a local tarball package.

The core library uses modern C# features, so add a `csc.rsp` file to your project's `Assets/` directory:

```text
-langversion:10
-nullable:enable
```

### Godot

```bash
dotnet add package GroveGames.BehaviourTree
```

Download the Godot addon from the [latest release](https://github.com/grovegs/BehaviourTree/releases/latest), extract it into your project's `addons/` folder and enable it under **Project → Project Settings → Plugins**.

## Getting Started

### The Context

A tree works on one context object: the agent it controls. Every node gets it as an argument.

```csharp
public sealed class Enemy
{
    public float AttackRange { get; }
    public float TargetDistance { get; }
    public bool IsStunned { get; }

    public void MoveToTarget(float deltaTime) { }
    public void StopMoving() { }
}
```

### Creating Nodes

Inherit from `BehaviourNode<TContext>`. Only `Tick` is required:

```csharp
using GroveGames.BehaviourTree.Nodes;

[BehaviourNode]
public sealed class MoveNode : BehaviourNode<Enemy>
{
    private readonly IPathfinder _pathfinder;
    private readonly float _stoppingDistance;

    public MoveNode(IPathfinder pathfinder, [NodeParameter] float stoppingDistance)
    {
        _pathfinder = pathfinder;
        _stoppingDistance = stoppingDistance;
    }

    protected override NodeState Tick(Enemy context, float deltaTime)
    {
        if (context.TargetDistance <= _stoppingDistance)
        {
            return NodeState.Success;
        }

        context.MoveToTarget(deltaTime);
        return NodeState.Running;
    }

    protected override void Exit(Enemy context)
    {
        context.StopMoving();
    }
}
```

| Method  | Called                                                                                         |
| ------- | ---------------------------------------------------------------------------------------------- |
| `Enter` | Before the first `Tick` of a run                                                               |
| `Tick`  | Every tick while the node runs; returns `Running`, `Success` or `Failure`                      |
| `Abort` | When the node is interrupted while it runs, before `Exit`                                      |
| `Exit`  | When the run ends, whether it finished or was interrupted                                      |
| `Reset` | When the tree starts, or a `Reset` node clears its branch: forget everything kept between runs |

`[BehaviourNode]` generates a builder method named after the class, without its `Node` suffix. Constructor parameters marked `[NodeParameter]` become the method's parameters. The rest are services, which come from the `IServiceProvider` the factory was given; a missing service throws when the tree is created, even if the parameter is optional.

A node without the attribute can still be added with `.Add(new MoveNode(...))`.

### Building a Tree

Inherit from `BehaviourTree<TContext>` and describe the nodes in `Build`:

```csharp
using GroveGames.BehaviourTree;

public sealed class EnemyTree : BehaviourTree<Enemy>
{
    protected override void Build(NodeBuilder<Enemy> root)
    {
        root.Selector("Decide", static decide => decide
            .Sequence("Attack", static attack => attack
                .Condition(static enemy => !enemy.IsStunned)
                .HasLineOfSight()
                .Move(attack.Context.AttackRange - 0.1f)
                .Cooldown(1f, static cooldown => cooldown.Shoot()))
            .Wander());
    }
}
```

```mermaid
graph TD
    Decide["Selector: Decide"] --> Attack["Sequence: Attack"]
    Attack --> Condition
    Attack --> HasLineOfSight
    Attack --> Move
    Attack --> Cooldown["Cooldown 1s"]
    Cooldown --> Shoot
    Decide --> Wander
```

`Build` runs once, when the tree is created. A branch used in several trees is a static method that takes a `NodeBuilder<TContext>`: `.Sequence(AttackBranch.Build)`.

### Running a Tree

```csharp
IBehaviourTreeFactory factory = new BehaviourTreeFactory(serviceProvider);
var tree = factory.Create<EnemyTree, Enemy>(enemy);

tree.Start();
tree.Tick(deltaTime);
tree.Stop();
```

- The owner calls `Tick`. To pause a tree, stop ticking it.
- `Stop` aborts what is running. `Start` begins clean: cooldowns and everything else nodes keep are cleared. On a running tree it restarts. A pooled agent calls `Stop` when it returns to the pool and `Start` when it is rented.
- `Start` and `Stop` can be called from inside a node; they take effect when the current tick ends.
- An exception thrown by a node reaches the caller of `Tick`. The run it broke is aborted, and the next `Tick` begins again at the root.
- When the root finishes, the next `Tick` runs it again.

## Built-in Nodes

| Method                     | Behaviour                                                                                       |
| -------------------------- | ----------------------------------------------------------------------------------------------- |
| `Selector`                 | Runs children in order until one succeeds; resumes the running child                            |
| `PrioritySelector`         | Like `Selector`, but a higher child takes over as soon as its conditions hold                   |
| `Sequence`                 | Runs children in order until one fails; resumes the running child                               |
| `Parallel(policy)`         | Runs all children each tick; a child that finished is not run again until the node starts again |
| `Condition(condition)`     | A leaf: `Success` when the condition is true, otherwise `Failure`                               |
| `Conditional(condition)`   | Runs its child while the condition is true; aborts it and fails when it turns false             |
| `Abort(condition)`         | Runs its child until the condition is true, then aborts it and succeeds                         |
| `Reset(condition)`         | Like `Abort`, and also clears what the branch remembers                                         |
| `Cooldown(duration)`       | Fails for `duration` seconds after its child finishes, even while the branch is not visited     |
| `Delayer(duration)`        | Waits once, then runs its child                                                                 |
| `Repeater(mode, maxCount)` | Runs its child again: a fixed count, until success, until failure or forever                    |
| `Inverter`                 | Swaps `Success` and `Failure`                                                                   |
| `Succeeder`, `Failer`      | Always `Success` or `Failure` once the child finishes                                           |
| `SuccessOnce`              | Fails after its child has succeeded once                                                        |

`Parallel` policies: `AnySuccess` succeeds with the first success, `FirstFailure` fails with the first failure and succeeds when every child does, `AllSuccess` waits for every child. Children still running when it resolves are aborted.

### Priority Selector

A `Selector` stays with its running child until that child finishes. A `PrioritySelector` also checks the children above it on every tick, and switches when one of them is ready:

```csharp
root.PrioritySelector(static decide => decide
    .Conditional(static enemy => enemy.IsAttacked, static defend => defend.Defend())
    .Wander());
```

The running child is aborted and exited before the higher one is entered. The check only looks at conditions and never enters a node:

- `Condition` is ready when its condition is true. `Conditional` is too, unless its child is blocked.
- `Inverter` is ready when it wraps only conditions and they do not hold.
- `Sequence` is ready when all of its leading conditions are true.
- `Selector` and `PrioritySelector` are ready when one of their children is.
- `Cooldown` and `SuccessOnce` are not ready while they block their child.

Other nodes, custom ones included, do not interrupt on their own. Put them under a `Conditional`.

A ready branch that fails right away still interrupts, so the lower branch starts again on every such tick. Put everything that decides whether a branch can run in its conditions.

## Custom Decorators and Composites

Inherit from `Decorator<TContext>` or `Composite<TContext>` and run children with `TickChild`. A child that is still running when its parent finishes is aborted for you.

```csharp
using GroveGames.BehaviourTree.Nodes;
using GroveGames.BehaviourTree.Nodes.Decorators;

[BehaviourNode]
public sealed class TimeLimitNode<TContext> : Decorator<TContext>
{
    private readonly float _duration;
    private double _endTime;

    public TimeLimitNode([NodeParameter] float duration)
    {
        _duration = duration;
    }

    protected override void Enter(TContext context)
    {
        _endTime = Time + _duration;
    }

    protected override NodeState Tick(TContext context, float deltaTime)
    {
        return Time < _endTime ? TickChild(deltaTime) : NodeState.Failure;
    }
}
```

The generated method takes the build function after the required parameters: `.TimeLimit(5f, static limit => limit.Move(1f))`.

## Analyzers

| ID      | Severity | Reported for                                                                   |
| ------- | -------- | ------------------------------------------------------------------------------ |
| GGBT001 | Error    | A `[BehaviourNode]` class that does not inherit from `BehaviourNode<TContext>` |
| GGBT002 | Error    | An abstract `[BehaviourNode]` class                                            |
| GGBT003 | Error    | A `[BehaviourNode]` class the generated code cannot reach                      |
| GGBT004 | Error    | A `[BehaviourNode]` class without exactly one public or internal constructor   |
| GGBT005 | Error    | A `ref`, `in` or `out` constructor parameter                                   |
| GGBT006 | Error    | A name that `NodeBuilder` already uses                                         |
| GGBT007 | Error    | A value type or `string` constructor parameter without `[NodeParameter]`       |

## Blackboard

Shared state normally lives in the context. When the data is not known up front, put a `Blackboard` in the context.

Access is type-safe through `BlackboardKey<T>`: a key carries its value type, so reads and writes are checked at compile time, and value types are stored without boxing.

A name and a value type together identify a key, so two keys with the same name and different types hold separate values. Each key has its own slot, so reading and writing is an array lookup without hashing. Only the first write of a key to a blackboard allocates.

Define your keys once as static fields:

```csharp
using GroveGames.BehaviourTree.Collections;

public static class BlackboardKeys
{
    public static readonly BlackboardKey<int> Health = new("health");
    public static readonly BlackboardKey<float> DetectionRange = new("detection_range");
    public static readonly BlackboardKey<ITarget> Target = new("target");
}
```

Then read and write values through the keys:

```csharp
var blackboard = new Blackboard();

blackboard.SetValue(BlackboardKeys.Health, 100);
blackboard.SetValue(BlackboardKeys.DetectionRange, 12.5f);

if (blackboard.TryGetValue(BlackboardKeys.Target, out var target))
{
    // use target
}

blackboard.DeleteValue(BlackboardKeys.Target);
blackboard.Clear();
```

A stored `null` counts as a value: `TryGetValue` returns `true` until the key is deleted.

Creating a key looks its name up in a table that lives as long as the application, so do not create keys from names made at runtime.

## Unity Integration

### Dependency Injection

With [GroveGames.DependencyInjection](https://github.com/grovegs/DependencyInjection) installed:

```csharp
builder.AddBehaviourTrees();
```

```csharp
_tree = _treeFactory.Create<EnemyTree, Enemy>(enemy);
```

Nodes get their services from the container `AddBehaviourTrees` was called on, and from its parents. Without a container, use `UnityBehaviourTreeFactory.Create(UnityBehaviourTreeSettings.GetOrCreate())`.

### Settings

**Project Settings → GroveGames → Behaviour Tree**. A build profile can override them.

| Setting         | Default | Effect                                                                |
| --------------- | ------- | --------------------------------------------------------------------- |
| Tracing Enabled | Off     | Lists running trees in the Visual Debugger and in the developer tools |

### Visual Debugger

Turn on **Tracing Enabled**, open **Tools → GroveGames → Behaviour Tree Debugger** and enter Play Mode. The window lists every running tree and shows the selected one with live node states and its active path. Override `Name` in a tree to tell agents apart.

![Unity Visual Debugger](docs/ExampleUnityTree.png)

### Developer Tools

With [GroveGames.DeveloperTools](https://github.com/grovegs/DeveloperTools) installed and `GROVEGAMES_DEVELOPERTOOLS` defined, `AddBehaviourTrees` also adds a **Behaviour Trees** page that shows the running nodes on the device. It needs **Tracing Enabled** too.

## Godot Integration

Create and tick the tree as above. To see it under the editor's **Debugger** tab, enable the addon and hand the tree to a `GodotBehaviourTreeDebugger`:

```csharp
public partial class EnemyController : Godot.Node
{
    private EnemyTree _tree;

    public override void _Ready()
    {
        _tree = new BehaviourTreeFactory().Create<EnemyTree, Enemy>(new Enemy());
        _tree.Start();

        var debugger = new GodotBehaviourTreeDebugger();
        debugger.SetTree(_tree);
        AddChild(debugger);
    }

    public override void _Process(double delta)
    {
        _tree.Tick((float)delta);
    }

    public override void _ExitTree()
    {
        _tree.Stop();
    }
}
```

The panel shows one tree at a time: the last one set. To see another, turn **Is Shown** off and on again on its debugger node in the remote scene tree.

![Godot Visual Debugger](docs/ExampleGodotTree.png)

`VariantBlackboard` is an `IBlackboard` that stores Godot `Variant` values. It identifies a key by its name alone.

## Migrating from 1.x

| 1.x                                              | 2.0                                                     |
| ------------------------------------------------ | ------------------------------------------------------- |
| `Evaluate(deltaTime)`, `return _nodeState = ...` | `Tick(context, deltaTime)`, `return ...`                |
| `StartEvaluate`, `EndEvaluate`                   | `Enter`, `Exit`                                         |
| `Abort()` and `Reset()` both cleaning up         | `Exit` cleans up; `Abort` only handles the interruption |
| `SetupTree`, `Attach(new Move())`                | `Build`, `.Move()`                                      |
| `Enable`, `Disable`, `Abort`, `Reset` on a tree  | `Start`, `Stop`                                         |
| `ChildTree`                                      | A static method that takes a `NodeBuilder<TContext>`    |
| `BehaviourTreeMono`, `GodotBehaviourTree`        | Any owner that ticks the tree                           |

These behave differently:

- `Cooldown` and `SuccessOnce` keep their state when their parent finishes, and cooldowns run down while their branch is not visited.
- `Delayer` waits once instead of before every tick of its child, counted from the moment it is entered.
- `Parallel` does not run finished children again, and `FirstFailure` can succeed.
- `Repeater` finishes on the tick of its last repeat instead of one tick later.
- `Blackboard` keeps reference values of different types under the same name apart; in 1.x the last write replaced the other. A stored `null` now counts as a value.

The Unity package moved to `src/unity/com.grovegames.behaviourtree`. If you install it from a Git URL, change the path.

## Contributing

Contributions are welcome! To contribute:

1. Fork the repository.
2. Create a new branch (`git checkout -b feature/your-feature`).
3. Commit your changes (`git commit -am 'Add new feature'`).
4. Push the branch (`git push origin feature/your-feature`).
5. Open a Pull Request.

## License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.
