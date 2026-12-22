namespace GroveGames.BehaviourTree.Nodes.Decorators;

internal sealed class SucceederNode<TContext> : Decorator<TContext>
{
    protected override NodeState Tick(TContext context, float deltaTime)
    {
        return TickChild(context, deltaTime) == NodeState.Running ? NodeState.Running : NodeState.Success;
    }
}
