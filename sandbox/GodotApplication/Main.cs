using Godot;

using GroveGames.BehaviourTree;
using GroveGames.BehaviourTree.Godot;

public partial class Main : Node
{
    [Export] private Node3D _enemy;
    [Export] private Node3D _entity;

    private CharacterTree _tree;

    public override void _Ready()
    {
        var debugger = new BehaviourTreeDebugger();
        _tree = new BehaviourTreeFactory().Create<CharacterTree, Character>(new Character(_entity, _enemy));
        _tree.Start();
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
