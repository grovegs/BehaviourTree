namespace GroveGames.BehaviourTree.Nodes.Decorators;

internal sealed class DelayerNode<TContext> : Decorator<TContext>
{
    private readonly float _duration;
    private double _readyTime;

    public DelayerNode(float duration)
    {
        _duration = duration;
    }

    protected override void Enter(TContext context)
    {
        _readyTime = Time + _duration;
    }

    protected override NodeState Tick(TContext context, float deltaTime)
    {
        return Time < _readyTime ? NodeState.Running : TickChild(context, deltaTime);
    }
}
