namespace GroveGames.BehaviourTree.Nodes.Decorators;

internal sealed class CooldownNode<TContext> : Decorator<TContext>
{
    private readonly float _duration;
    private double _readyTime;

    public CooldownNode(float duration)
    {
        _duration = duration;
    }

    internal override StartCheck CheckStart(TContext context)
    {
        return Time < _readyTime ? StartCheck.Blocked : GetChildNode(0).CheckStart(context);
    }

    protected override NodeState Tick(TContext context, float deltaTime)
    {
        if (ChildState != NodeState.Running && Time < _readyTime)
        {
            return NodeState.Failure;
        }

        var state = TickChild(context, deltaTime);

        if (state != NodeState.Running)
        {
            _readyTime = Time + _duration;
        }

        return state;
    }

    protected override void Reset()
    {
        _readyTime = 0d;
    }
}
