namespace GroveGames.BehaviourTree.Nodes.Decorators;

internal sealed class ResetNode<TContext> : Decorator<TContext>
{
    private readonly Func<TContext, bool> _condition;

    public ResetNode(Func<TContext, bool> condition)
    {
        _condition = condition;
    }

    protected override NodeState Tick(TContext context, float deltaTime)
    {
        if (!_condition(context))
        {
            return TickChild(context, deltaTime);
        }

        ResetChild(context);
        return NodeState.Success;
    }
}
