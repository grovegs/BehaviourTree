namespace GroveGames.BehaviourTree.Nodes.Decorators;

internal sealed class DelayNode : BehaviourNode
{
    private readonly float _duration;
    private double _readyTime;

    public DelayNode(float duration)
    {
        _duration = duration;
    }

    internal override NodeHooks GetHooks()
    {
        return NodeHooks.Enter;
    }

    internal override void InvokeEnter()
    {
        _readyTime = Time + _duration;
    }

    internal override NodeState InvokeTick(float deltaTime)
    {
        return Time < _readyTime ? NodeState.Running : RunOnlyChild(0, deltaTime);
    }
}
