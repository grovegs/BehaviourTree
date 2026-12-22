using GroveGames.BehaviourTree;
using GroveGames.BehaviourTree.Nodes;

namespace ConsoleApplication.Enemies;

public sealed class EnemyTree : BehaviourTree<Enemy>
{
    private const float StoppingMargin = 0.1f;
    private const float AttackCooldown = 1f;

    protected override BehaviourNode Build(NodeBuilder<Enemy> nodes)
    {
        return nodes.Selector("Decide",
            nodes.Sequence("Attack",
                nodes.HasLineOfSight(),
                nodes.Move(nodes.Context.AttackRange - StoppingMargin),
                nodes.Cooldown(AttackCooldown, nodes.Shoot())),
            nodes.MoveUntilLineOfSight());
    }
}
