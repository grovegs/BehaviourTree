namespace GroveGames.BehaviourTree.Nodes.Composites;

internal sealed class PrioritySelectorNode : BehaviourNode
{
    private int _index;

    internal override bool IsCondition => HasOnlyConditions;

    internal override StartCheck CheckStart()
    {
        return CheckAnyStart();
    }

    internal override NodeState InvokeTick(float deltaTime)
    {
        if (!IsChildRunning(_index))
        {
            return TickFrom(0, deltaTime);
        }

        for (var i = 0; i < _index; i++)
        {
            if (GetChildNode(i).CheckStart() == StartCheck.Ready)
            {
                GetChildNode(_index).Interrupt();
                return TickFrom(i, deltaTime);
            }
        }

        return TickFrom(_index, deltaTime);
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
