## Unity

- With GroveGames.DependencyInjection, call `builder.AddBehaviourTrees()` in the container whose services the nodes need, and inject `IBehaviourTreeFactory`.
- To inspect live trees, turn on Tracing Enabled in Project Settings → GroveGames → Behaviour Tree and open the Behaviour Tree Debugger window.
- An asmdef that overrides references lists `GroveGames.BehaviourTree.dll` in its precompiled references.
