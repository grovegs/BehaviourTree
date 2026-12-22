using Godot;

using GroveGames.BehaviourTree;
using GroveGames.BehaviourTree.Nodes;

public partial class TestSceneController : Godot.Node
{
    [Export] private Node3D _enemy;
    [Export] private Node3D _entity;

    private CharacterTree _tree;

    public override void _Ready()
    {
        var debugger = new GodotBehaviourTreeDebugger();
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

public sealed class Character
{
    private readonly Node3D _body;
    private readonly Node3D _target;

    public float TargetDistance => _body.Position.DistanceTo(_target.Position);

    public Character(Node3D body, Node3D target)
    {
        _body = body;
        _target = target;
    }

    public void MoveToTarget(float distance)
    {
        _body.Position = _body.Position.MoveToward(_target.Position, distance);
    }
}

public sealed class CharacterTree : BehaviourTree<Character>
{
    private const float AttackRange = 1f;

    protected override void Build(NodeBuilder<Character> root)
    {
        root.Selector(static selector => selector
            .Conditional(static character => character.TargetDistance <= AttackRange, static near => near.Cooldown(1f, static cooldown => cooldown.Attack()))
            .MoveToTarget(3f, AttackRange));
    }
}

[BehaviourNode]
public sealed class AttackNode : BehaviourNode<Character>
{
    protected override NodeState Tick(Character context, float deltaTime)
    {
        GD.Print("Attacking");
        return NodeState.Success;
    }
}

[BehaviourNode]
public sealed class MoveToTargetNode : BehaviourNode<Character>
{
    private readonly float _speed;
    private readonly float _stoppingDistance;

    public MoveToTargetNode([NodeParameter] float speed, [NodeParameter] float stoppingDistance)
    {
        _speed = speed;
        _stoppingDistance = stoppingDistance;
    }

    protected override NodeState Tick(Character context, float deltaTime)
    {
        context.MoveToTarget(_speed * deltaTime);
        return context.TargetDistance <= _stoppingDistance ? NodeState.Success : NodeState.Running;
    }
}
