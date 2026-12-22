namespace GroveGames.BehaviourTree.Nodes.Decorators;

internal sealed class SuccessOnceNode : BehaviourNode
{
    private bool _hasSucceeded;

    internal override NodeHooks GetHooks()
    {
        return NodeHooks.Reset;
    }

    internal override StartCheck CheckStart()
    {
        return _hasSucceeded ? StartCheck.Blocked : GetChildNode(0).CheckStart();
    }

    internal override NodeState InvokeTick(float deltaTime)
    {
        if (_hasSucceeded)
        {
            return NodeState.Failure;
        }

        var state = RunOnlyChild(0, deltaTime);
        _hasSucceeded = state == NodeState.Success;
        return state;
    }

    internal override void InvokeReset()
    {
        _hasSucceeded = false;
    }
}
