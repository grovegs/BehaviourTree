namespace GroveGames.BehaviourTree.Nodes.Composites;

internal sealed class PrioritySelectorNode<TContext> : Composite<TContext>
{
    private int _index;

    internal override StartCheck CheckStart(TContext context)
    {
        return CheckAnyStart(context);
    }

    protected override NodeState Tick(TContext context, float deltaTime)
    {
        if (!IsChildRunning(_index))
        {
            return TickFrom(0, context, deltaTime);
        }

        for (var i = 0; i < _index; i++)
        {
            if (GetChildNode(i).CheckStart(context) == StartCheck.Ready)
            {
                AbortChild(_index, context);
                return TickFrom(i, context, deltaTime);
            }
        }

        return TickFrom(_index, context, deltaTime);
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
