---
name: grovegames-behaviourtree
description: Rules for AI behaviour trees in game code with GroveGames.BehaviourTree. Use when writing or reviewing a behaviour tree, a tree node, a tree's context, or code that starts, ticks or stops a tree.
---

# Using GroveGames.BehaviourTree

Rules for game code that uses this package. They hold in every game. The API is in the package's `README.md`.

- Return the root from `Build` as nested calls on the `NodeBuilder<TContext>`. Write conditions as `static` lambdas that use the context they receive; `nodes.Context` in `Build` is read only once.
- Use each node in one place. A node that is used twice or left out of the tree makes creating the tree throw.
- Use `Selector` when a started branch should finish, and `PrioritySelector` when a more important branch should interrupt it. A branch interrupts only through conditions, so start it with `While` or `Condition`.
- One node does one thing. Inherit from `BehaviourNode<TContext>`, mark it `[BehaviourNode]` and end its class name in `Node`.
- Take services through the node's constructor. Mark values that the tree provides `[NodeParameter]`.
- Start work in `Enter` and undo it in `Exit`, which always runs. Use `Abort` only for what an interruption needs, such as cancelling an attack.
- Override `Reset` only when a node keeps something between runs.
- A node must not block or wait; return `Running` and continue on the next tick. Use `Cooldown` and `Delay` for timing, and `Time` in custom nodes.
- Nodes hold state, so every agent needs its own tree. Create trees with `IBehaviourTreeFactory`, never with `new`.
- The owner ticks the tree. Call `Stop` when the agent is disabled or returned to a pool and `Start` when it is used again.
- Put a branch that is used more than once in a static method that takes the `NodeBuilder<TContext>` and returns a node.
- Keep state that nodes share in the context, as typed members.
- Keep game rules in services; a node calls a service and reports the result.

## Unity

- With GroveGames.DependencyInjection, call `builder.AddBehaviourTrees()` in the container whose services the nodes need, and inject `IBehaviourTreeFactory`.
- To inspect live trees, turn on Tracing Enabled in Project Settings → GroveGames → Behaviour Tree and open the Behaviour Tree Debugger window.
- An asmdef that overrides references lists `GroveGames.BehaviourTree.dll` in its precompiled references.
