namespace GroveGames.BehaviourTree.Nodes.Decorators;

internal sealed class ResetWhenNode<TContext> : BehaviourNode
{
    private readonly TContext _context;
    private readonly Func<TContext, bool> _condition;

    public ResetWhenNode(TContext context, Func<TContext, bool> condition)
    {
        _context = context;
        _condition = condition;
    }

    internal override NodeState InvokeTick(float deltaTime)
    {
        if (!_condition(_context))
        {
            return RunOnlyChild(0, deltaTime);
        }

        ResetChildBranch(0);
        return NodeState.Success;
    }
}
