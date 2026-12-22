namespace GroveGames.BehaviourTree.Nodes.Decorators;

public abstract class Decorator<TContext> : BehaviourNode<TContext>
{
    protected NodeState ChildState => GetChildNode(0).State;

    protected NodeState TickChild(TContext context, float deltaTime)
    {
        return GetChildNode(0).Run(context, deltaTime);
    }

    protected void AbortChild(TContext context)
    {
        GetChildNode(0).Interrupt(context);
    }

    protected void ResetChild(TContext context)
    {
        var child = GetChildNode(0);

        try
        {
            child.Interrupt(context);
        }
        finally
        {
            child.ResetBranch();
        }
    }
}
