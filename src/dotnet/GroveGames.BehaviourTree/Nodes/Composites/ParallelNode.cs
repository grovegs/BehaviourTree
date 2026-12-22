namespace GroveGames.BehaviourTree.Nodes.Composites;

internal sealed class ParallelNode<TContext> : Composite<TContext>
{
    private readonly ParallelPolicy _policy;

    public ParallelNode(ParallelPolicy policy)
    {
        _policy = policy;
    }

    protected override NodeState Tick(TContext context, float deltaTime)
    {
        var isAnyRunning = false;
        var isAnyFailed = false;

        for (var i = 0; i < ChildCount; i++)
        {
            var state = GetChildState(i);

            if (state is NodeState.None or NodeState.Running)
            {
                state = TickChild(i, context, deltaTime);
            }

            switch (state)
            {
                case NodeState.Success when _policy == ParallelPolicy.AnySuccess:
                    return NodeState.Success;
                case NodeState.Failure when _policy == ParallelPolicy.FirstFailure:
                    return NodeState.Failure;
                case NodeState.Failure:
                    isAnyFailed = true;
                    break;
                case NodeState.Running:
                    isAnyRunning = true;
                    break;
            }
        }

        if (isAnyRunning)
        {
            return NodeState.Running;
        }

        return isAnyFailed || _policy == ParallelPolicy.AnySuccess ? NodeState.Failure : NodeState.Success;
    }
}
