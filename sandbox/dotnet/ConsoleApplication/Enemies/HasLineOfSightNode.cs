using GroveGames.BehaviourTree.Nodes;

namespace ConsoleApplication.Enemies;

[BehaviourNode]
public sealed class HasLineOfSightNode : BehaviourNode<Enemy>
{
    private readonly ILineOfSight _lineOfSight;

    public HasLineOfSightNode(ILineOfSight lineOfSight)
    {
        _lineOfSight = lineOfSight;
    }

    protected override NodeState Tick(Enemy context, float deltaTime)
    {
        return _lineOfSight.HasLineOfSight(context) ? NodeState.Success : NodeState.Failure;
    }
}
