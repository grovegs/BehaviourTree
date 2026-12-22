namespace GroveGames.BehaviourTree.Nodes.Composites;

public abstract class Composite<TContext> : BehaviourNode<TContext>
{
    protected NodeState GetChildState(int index)
    {
        return GetStateOfChild(index);
    }

    protected NodeState TickChild(int index, float deltaTime)
    {
        return RunChild(index, deltaTime);
    }

    protected void AbortChild(int index)
    {
        GetChildNode(index).Interrupt();
    }
}
