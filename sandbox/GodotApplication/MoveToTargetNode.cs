using GroveGames.BehaviourTree.Nodes;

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
