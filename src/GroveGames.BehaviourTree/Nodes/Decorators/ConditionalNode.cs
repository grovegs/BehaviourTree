namespace GroveGames.BehaviourTree.Nodes.Decorators;

internal sealed class ConditionalNode<TContext> : BehaviourNode
{
    private readonly TContext _context;
    private readonly Func<TContext, bool> _condition;

    internal override bool IsCondition => HasOnlyConditions;

    public ConditionalNode(TContext context, Func<TContext, bool> condition)
    {
        _context = context;
        _condition = condition;
    }

    internal override StartCheck CheckStart()
    {
        return _condition(_context) && GetChildNode(0).CheckStart() != StartCheck.Blocked ? StartCheck.Ready : StartCheck.Blocked;
    }

    internal override NodeState InvokeTick(float deltaTime)
    {
        return _condition(_context) ? RunOnlyChild(0, deltaTime) : NodeState.Failure;
    }
}
