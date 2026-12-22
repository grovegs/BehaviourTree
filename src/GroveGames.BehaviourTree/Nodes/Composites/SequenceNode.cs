namespace GroveGames.BehaviourTree.Nodes.Composites;

internal sealed class SequenceNode<TContext> : Composite<TContext>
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

            if (state != NodeState.Success)
            {
                return state;
            }
        }

        return NodeState.Success;
    }
}
