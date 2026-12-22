namespace GroveGames.BehaviourTree.Nodes.Decorators;

public abstract class Decorator<TContext> : BehaviourNode<TContext>
{
    protected NodeState ChildState => GetStateOfChild(0);

    protected NodeState TickChild(TContext context, float deltaTime)
    {
        return RunOnlyChild(0, context, deltaTime);
    }

    protected void AbortChild(TContext context)
    {
        GetChildNode(0).Interrupt(context);
    }

    protected void ResetChild(TContext context)
    {
        try
        {
            GetChildNode(0).Interrupt(context);
        }
        finally
        {
            GetChildNode(0).ResetBranch();
        }
    }
}
