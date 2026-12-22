namespace GroveGames.BehaviourTree.Nodes.Decorators;

internal sealed class AlwaysFailNode : BehaviourNode
{
    internal override NodeState InvokeTick(float deltaTime)
    {
        return RunOnlyChild(0, deltaTime) == NodeState.Running ? NodeState.Running : NodeState.Failure;
    }
}
