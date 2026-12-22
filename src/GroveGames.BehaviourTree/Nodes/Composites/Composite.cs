namespace GroveGames.BehaviourTree.Nodes.Composites;

public abstract class Composite<TContext> : BehaviourNode<TContext>
{
    internal StartCheck CheckAnyStart(TContext context)
    {
        var result = StartCheck.Blocked;

        for (var i = 0; i < ChildCount; i++)
        {
            var check = GetChildNode(i).CheckStart(context);

            if (check == StartCheck.Ready)
            {
                return StartCheck.Ready;
            }

            if (check == StartCheck.Unknown)
            {
                result = StartCheck.Unknown;
            }
        }

        return result;
    }

    protected NodeState GetChildState(int index)
    {
        return GetStateOfChild(index);
    }

    protected NodeState TickChild(int index, TContext context, float deltaTime)
    {
        return RunChild(index, context, deltaTime);
    }

    protected void AbortChild(int index, TContext context)
    {
        GetChildNode(index).Interrupt(context);
    }
}
