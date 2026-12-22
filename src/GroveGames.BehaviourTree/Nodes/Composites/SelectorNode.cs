namespace GroveGames.BehaviourTree.Nodes.Composites;

internal sealed class SelectorNode : BehaviourNode
{
    private int _index;

    internal override bool IsCondition => HasOnlyConditions;

    internal override StartCheck CheckStart()
    {
        return CheckAnyStart();
    }

    internal override BehaviourNode GetResumedNode()
    {
        return GetChildNode(_index).GetResumedNode();
    }

    internal override NodeState CompleteResumed(NodeState state, float deltaTime)
    {
        state = GetChildNode(_index).CompleteResumed(state, deltaTime);
        return Complete(state == NodeState.Failure ? TickFrom(_index + 1, deltaTime) : state);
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

            if (state != NodeState.Failure)
            {
                return state;
            }
        }

        return NodeState.Failure;
    }
}
