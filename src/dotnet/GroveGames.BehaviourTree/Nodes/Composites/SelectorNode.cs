namespace GroveGames.BehaviourTree.Nodes.Composites;

internal sealed class SelectorNode<TContext> : Composite<TContext>
{
    private int _index;

    internal override StartCheck CheckStart(TContext context)
    {
        return CheckAnyStart(context);
    }

    internal override BehaviourNode<TContext> GetResumedNode()
    {
        return GetChildNode(_index).GetResumedNode();
    }

    internal override NodeState CompleteResumed(NodeState state, TContext context, float deltaTime)
    {
        state = GetChildNode(_index).CompleteResumed(state, context, deltaTime);
        return Complete(state == NodeState.Failure ? TickFrom(_index + 1, context, deltaTime) : state, context);
    }

    protected override NodeState Tick(TContext context, float deltaTime)
    {
        return TickFrom(IsChildRunning(_index) ? _index : 0, context, deltaTime);
    }

    private NodeState TickFrom(int index, TContext context, float deltaTime)
    {
        for (var i = index; i < ChildCount; i++)
        {
            _index = i;
            var state = RunActiveChild(i, context, deltaTime);

            if (state != NodeState.Failure)
            {
                return state;
            }
        }

        return NodeState.Failure;
    }
}
