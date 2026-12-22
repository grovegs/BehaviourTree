namespace GroveGames.BehaviourTree.Nodes.Composites;

public abstract class Composite<TContext> : BehaviourNode<TContext>
{
    protected NodeState GetChildState(int index)
    {
        return GetChildNode(index).State;
    }

    protected NodeState TickChild(int index, TContext context, float deltaTime)
    {
        return GetChildNode(index).Run(context, deltaTime);
    }

    protected void AbortChild(int index, TContext context)
    {
        GetChildNode(index).Interrupt(context);
    }
}
