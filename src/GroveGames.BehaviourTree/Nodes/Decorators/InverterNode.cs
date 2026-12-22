namespace GroveGames.BehaviourTree.Nodes.Decorators;

internal sealed class InverterNode : BehaviourNode
{
    internal override bool IsCondition => HasOnlyConditions;

    internal override StartCheck CheckStart()
    {
        if (!HasOnlyConditions)
        {
            return StartCheck.Unknown;
        }

        return GetChildNode(0).CheckStart() switch
        {
            StartCheck.Ready => StartCheck.Blocked,
            StartCheck.Blocked => StartCheck.Ready,
            var check => check,
        };
    }

    internal override NodeState InvokeTick(float deltaTime)
    {
        return RunOnlyChild(0, deltaTime) switch
        {
            NodeState.Success => NodeState.Failure,
            NodeState.Failure => NodeState.Success,
            var state => state,
        };
    }
}
