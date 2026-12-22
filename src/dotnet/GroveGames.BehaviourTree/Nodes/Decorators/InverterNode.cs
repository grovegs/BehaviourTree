namespace GroveGames.BehaviourTree.Nodes.Decorators;

internal sealed class InverterNode<TContext> : Decorator<TContext>
{
    protected override NodeState Tick(TContext context, float deltaTime)
    {
        return TickChild(context, deltaTime) switch
        {
            NodeState.Success => NodeState.Failure,
            NodeState.Failure => NodeState.Success,
            var state => state,
        };
    }
}
