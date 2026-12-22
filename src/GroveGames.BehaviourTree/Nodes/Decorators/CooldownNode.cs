namespace GroveGames.BehaviourTree.Nodes.Decorators;

internal sealed class CooldownNode : BehaviourNode
{
    private readonly float _duration;
    private double _readyTime;

    public CooldownNode(float duration)
    {
        _duration = duration;
    }

    internal override NodeHooks GetHooks()
    {
        return NodeHooks.Reset;
    }

    internal override StartCheck CheckStart()
    {
        return Time < _readyTime ? StartCheck.Blocked : GetChildNode(0).CheckStart();
    }

    internal override NodeState InvokeTick(float deltaTime)
    {
        if (GetStateOfChild(0) != NodeState.Running && Time < _readyTime)
        {
            return NodeState.Failure;
        }

        var state = RunOnlyChild(0, deltaTime);

        if (state != NodeState.Running)
        {
            _readyTime = Time + _duration;
        }

        return state;
    }

    internal override void InvokeReset()
    {
        _readyTime = 0d;
    }
}
