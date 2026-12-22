using GroveGames.BehaviourTree.Nodes.Leaves;

namespace GroveGames.BehaviourTree.Nodes.Composites;

internal sealed class SequenceNode<TContext> : Composite<TContext>
{
    private int _index;

    internal override StartCheck CheckStart(TContext context)
    {
        var result = StartCheck.Unknown;

        for (var i = 0; i < ChildCount; i++)
        {
            var child = GetChildNode(i);
            var check = child.CheckStart(context);

            if (check == StartCheck.Blocked)
            {
                return StartCheck.Blocked;
            }

            if (check == StartCheck.Ready)
            {
                result = StartCheck.Ready;
            }

            if (child is not ConditionNode<TContext>)
            {
                break;
            }
        }

        return result;
    }

    internal override BehaviourNode<TContext> GetResumedNode()
    {
        return GetChildNode(_index).GetResumedNode();
    }

    internal override NodeState CompleteResumed(NodeState state, TContext context, float deltaTime)
    {
        state = GetChildNode(_index).CompleteResumed(state, context, deltaTime);
        return Complete(state == NodeState.Success ? TickFrom(_index + 1, context, deltaTime) : state, context);
    }

    protected override NodeState Tick(TContext context, float deltaTime)
    {
        return TickFrom(IsChildRunning(_index) ? _index : 0, context, deltaTime);
    }

    private NodeState TickFrom(int index, TContext context, float deltaTime)
    {
        for (var i = index; i < ChildCount; i++)
        {
            _index = i;
            var state = RunActiveChild(i, context, deltaTime);

            if (state != NodeState.Success)
            {
                return state;
            }
        }

        return NodeState.Success;
    }
}
