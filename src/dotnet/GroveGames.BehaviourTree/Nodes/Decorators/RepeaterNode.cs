namespace GroveGames.BehaviourTree.Nodes.Decorators;

internal sealed class RepeaterNode : BehaviourNode
{
    private readonly RepeatMode _mode;
    private readonly int _maxCount;
    private int _count;
    private int _countedRun;

    public RepeaterNode(RepeatMode mode, int maxCount)
    {
        if (mode == RepeatMode.FixedCount)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxCount);
        }

        _mode = mode;
        _maxCount = maxCount;
    }

    internal override NodeState InvokeTick(float deltaTime)
    {
        var state = RunOnlyChild(0, deltaTime);

        if (state == NodeState.Running)
        {
            return NodeState.Running;
        }

        return _mode switch
        {
            RepeatMode.FixedCount => CountRepeat() < _maxCount ? NodeState.Running : NodeState.Success,
            RepeatMode.UntilSuccess when state == NodeState.Success => NodeState.Success,
            RepeatMode.UntilFailure when state == NodeState.Failure => NodeState.Failure,
            _ => NodeState.Running,
        };
    }

    private int CountRepeat()
    {
        if (_countedRun != RunNumber)
        {
            _countedRun = RunNumber;
            _count = 0;
        }

        return ++_count;
    }
}
