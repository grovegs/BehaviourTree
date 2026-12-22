using GroveGames.BehaviourTree.Nodes;

namespace ConsoleApplication.Enemies;

[BehaviourNode]
public sealed class MoveNode : BehaviourNode<Enemy>
{
    private readonly float _stoppingDistance;

    public MoveNode([NodeParameter] float stoppingDistance)
    {
        _stoppingDistance = stoppingDistance;
    }

    protected override NodeState Tick(Enemy context, float deltaTime)
    {
        if (context.TargetDistance <= _stoppingDistance)
        {
            return NodeState.Success;
        }

        context.MoveToTarget(deltaTime);
        return NodeState.Running;
    }

    protected override void Exit(Enemy context)
    {
        context.StopMoving();
    }
}
