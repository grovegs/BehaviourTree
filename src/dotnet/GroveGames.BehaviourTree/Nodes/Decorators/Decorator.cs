namespace GroveGames.BehaviourTree.Nodes.Decorators;

public abstract class Decorator<TContext> : BehaviourNode<TContext>
{
    protected NodeState ChildState => GetStateOfChild(0);

    protected NodeState TickChild(float deltaTime)
    {
        return RunOnlyChild(0, deltaTime);
    }

    protected void AbortChild()
    {
        GetChildNode(0).Interrupt();
    }

    protected void ResetChild()
    {
        ResetChildBranch(0);
    }
}
