using GroveGames.BehaviourTree;

namespace ConsoleApplication.Enemies;

public sealed class EnemyTree : BehaviourTree<Enemy>
{
    private const float StoppingMargin = 0.1f;
    private const float AttackCooldown = 1f;

    protected override void Build(NodeBuilder<Enemy> root)
    {
        root.Selector("Decide", static decide => decide
            .Sequence("Attack", static attack => attack
                .HasLineOfSight()
                .Move(attack.Context.AttackRange - StoppingMargin)
                .Cooldown(AttackCooldown, static cooldown => cooldown.Shoot()))
            .MoveUntilLineOfSight());
    }
}
