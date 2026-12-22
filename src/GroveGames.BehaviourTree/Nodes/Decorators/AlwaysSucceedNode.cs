namespace GroveGames.BehaviourTree.Nodes.Decorators;

internal sealed class AlwaysSucceedNode : BehaviourNode
{
    internal override NodeState InvokeTick(float deltaTime)
    {
        return RunOnlyChild(0, deltaTime) == NodeState.Running ? NodeState.Running : NodeState.Success;
    }
}
