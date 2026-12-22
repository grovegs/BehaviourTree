namespace GroveGames.BehaviourTree.Nodes.Leaves;

internal sealed class ConditionNode<TContext> : BehaviourNode<TContext>
{
    private readonly Func<TContext, bool> _condition;

    public ConditionNode(Func<TContext, bool> condition)
    {
        _condition = condition;
    }

    protected override NodeState Tick(TContext context, float deltaTime)
    {
        return _condition(context) ? NodeState.Success : NodeState.Failure;
    }
}
