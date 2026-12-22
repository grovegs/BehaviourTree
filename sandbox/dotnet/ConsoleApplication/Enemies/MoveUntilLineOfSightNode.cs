using GroveGames.BehaviourTree.Nodes;

namespace ConsoleApplication.Enemies;

[BehaviourNode]
public sealed class MoveUntilLineOfSightNode : BehaviourNode<Enemy>
{
    private readonly ILineOfSight _lineOfSight;

    public MoveUntilLineOfSightNode(ILineOfSight lineOfSight)
    {
        _lineOfSight = lineOfSight;
    }

    protected override NodeState Tick(Enemy context, float deltaTime)
    {
        if (_lineOfSight.HasLineOfSight(context))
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
