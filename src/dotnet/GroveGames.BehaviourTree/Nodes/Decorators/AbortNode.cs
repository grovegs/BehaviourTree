namespace GroveGames.BehaviourTree.Nodes.Decorators;

internal sealed class AbortNode<TContext> : BehaviourNode
{
    private readonly TContext _context;
    private readonly Func<TContext, bool> _condition;

    public AbortNode(TContext context, Func<TContext, bool> condition)
    {
        _context = context;
        _condition = condition;
    }

    internal override NodeState InvokeTick(float deltaTime)
    {
        return _condition(_context) ? NodeState.Success : RunOnlyChild(0, deltaTime);
    }
}
