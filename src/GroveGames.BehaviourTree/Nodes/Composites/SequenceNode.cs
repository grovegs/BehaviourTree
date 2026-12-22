namespace GroveGames.BehaviourTree.Nodes.Composites;

internal sealed class SequenceNode : BehaviourNode
{
    private int _index;

    internal override bool IsCondition => HasOnlyConditions;

    internal override StartCheck CheckStart()
    {
        var result = StartCheck.Unknown;

        for (var i = 0; i < ChildCount; i++)
        {
            var child = GetChildNode(i);
            var check = child.CheckStart();

            if (check == StartCheck.Blocked)
            {
                return StartCheck.Blocked;
            }

            if (check == StartCheck.Ready)
            {
                result = StartCheck.Ready;
            }

            if (!child.IsCondition)
            {
                break;
            }
        }

        return result;
    }

    internal override BehaviourNode GetResumedNode()
    {
        return GetChildNode(_index).GetResumedNode();
    }

    internal override NodeState CompleteResumed(NodeState state, float deltaTime)
    {
        state = GetChildNode(_index).CompleteResumed(state, deltaTime);
        return Complete(state == NodeState.Success ? TickFrom(_index + 1, deltaTime) : state);
    }

    internal override NodeState InvokeTick(float deltaTime)
    {
        return TickFrom(IsChildRunning(_index) ? _index : 0, deltaTime);
    }

    private NodeState TickFrom(int index, float deltaTime)
    {
        var children = Children;

        for (var i = index; i < children.Length; i++)
        {
            _index = i;
            var state = RunActiveChild(children[i], deltaTime);

            if (state != NodeState.Success)
            {
                return state;
            }
        }

        return NodeState.Success;
    }
}
