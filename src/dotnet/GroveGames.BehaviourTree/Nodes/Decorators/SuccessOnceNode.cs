namespace GroveGames.BehaviourTree.Nodes.Decorators;

internal sealed class SuccessOnceNode<TContext> : Decorator<TContext>
{
    private bool _hasSucceeded;

    internal override StartCheck CheckStart(TContext context)
    {
        return _hasSucceeded ? StartCheck.Blocked : GetChildNode(0).CheckStart(context);
    }

    protected override NodeState Tick(TContext context, float deltaTime)
    {
        if (_hasSucceeded)
        {
            return NodeState.Failure;
        }

        var state = TickChild(context, deltaTime);
        _hasSucceeded = state == NodeState.Success;
        return state;
    }

    protected override void Reset()
    {
        _hasSucceeded = false;
    }
}
