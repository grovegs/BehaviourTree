namespace GroveGames.BehaviourTree.Nodes.Decorators;

internal sealed class RepeatNode : BehaviourNode
{
    private readonly RepeatMode _mode;
    private readonly int _targetCount;
    private int _count;
    private int _countedRun;

    public RepeatNode(RepeatMode mode)
    {
        _mode = mode;
        _targetCount = 0;
        _count = 0;
        _countedRun = 0;
    }

    public RepeatNode(int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count);

        _mode = RepeatMode.FixedCount;
        _targetCount = count;
        _count = 0;
        _countedRun = 0;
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
            RepeatMode.FixedCount => CountRepeat() < _targetCount ? NodeState.Running : NodeState.Success,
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
