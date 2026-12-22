namespace GroveGames.BehaviourTree.Nodes.Leaves;

internal sealed class ConditionNode<TContext> : BehaviourNode
{
    private readonly TContext _context;
    private readonly Func<TContext, bool> _condition;

    internal override bool IsCondition => true;

    public ConditionNode(TContext context, Func<TContext, bool> condition)
    {
        _context = context;
        _condition = condition;
    }

    internal override StartCheck CheckStart()
    {
        return _condition(_context) ? StartCheck.Ready : StartCheck.Blocked;
    }

    internal override NodeState InvokeTick(float deltaTime)
    {
        return _condition(_context) ? NodeState.Success : NodeState.Failure;
    }
}
