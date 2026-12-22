namespace GroveGames.BehaviourTree.Nodes.Decorators;

internal sealed class FailerNode<TContext> : Decorator<TContext>
{
    protected override NodeState Tick(TContext context, float deltaTime)
    {
        return TickChild(context, deltaTime) == NodeState.Running ? NodeState.Running : NodeState.Failure;
    }
}
