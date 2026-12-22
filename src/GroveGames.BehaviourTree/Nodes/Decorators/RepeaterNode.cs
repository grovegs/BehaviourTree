namespace GroveGames.BehaviourTree.Nodes.Decorators;

internal sealed class RepeaterNode<TContext> : Decorator<TContext>
{
    private readonly RepeatMode _mode;
    private readonly int _maxCount;
    private int _count;

    public RepeaterNode(RepeatMode mode, int maxCount)
    {
        if (mode == RepeatMode.FixedCount)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxCount);
        }

        _mode = mode;
        _maxCount = maxCount;
    }

    protected override void Enter(TContext context)
    {
        _count = 0;
    }

    protected override NodeState Tick(TContext context, float deltaTime)
    {
        var state = TickChild(context, deltaTime);

        if (state == NodeState.Running)
        {
            return NodeState.Running;
        }

        return _mode switch
        {
            RepeatMode.FixedCount => ++_count < _maxCount ? NodeState.Running : NodeState.Success,
            RepeatMode.UntilSuccess when state == NodeState.Success => NodeState.Success,
            RepeatMode.UntilFailure when state == NodeState.Failure => NodeState.Failure,
            _ => NodeState.Running,
        };
    }
}
