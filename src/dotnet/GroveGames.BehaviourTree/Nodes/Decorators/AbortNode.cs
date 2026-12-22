namespace GroveGames.BehaviourTree.Nodes.Decorators;

internal sealed class AbortNode<TContext> : Decorator<TContext>
{
    private readonly Func<TContext, bool> _condition;

    public AbortNode(Func<TContext, bool> condition)
    {
        _condition = condition;
    }

    protected override NodeState Tick(TContext context, float deltaTime)
    {
        return _condition(context) ? NodeState.Success : TickChild(context, deltaTime);
    }
}
