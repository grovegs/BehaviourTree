namespace GroveGames.BehaviourTree.Nodes.Decorators;

internal sealed class ConditionalNode<TContext> : Decorator<TContext>
{
    private readonly Func<TContext, bool> _condition;

    public ConditionalNode(Func<TContext, bool> condition)
    {
        _condition = condition;
    }

    protected override NodeState Tick(TContext context, float deltaTime)
    {
        return _condition(context) ? TickChild(context, deltaTime) : NodeState.Failure;
    }
}
