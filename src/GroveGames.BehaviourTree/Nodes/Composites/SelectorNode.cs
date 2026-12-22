namespace GroveGames.BehaviourTree.Nodes.Composites;

internal sealed class SelectorNode<TContext> : Composite<TContext>
{
    private int _index;

    protected override void Enter(TContext context)
    {
        _index = 0;
    }

    protected override NodeState Tick(TContext context, float deltaTime)
    {
        for (; _index < ChildCount; _index++)
        {
            var state = TickChild(_index, context, deltaTime);

            if (state != NodeState.Failure)
            {
                return state;
            }
        }

        return NodeState.Failure;
    }
}
