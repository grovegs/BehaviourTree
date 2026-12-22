using GroveGames.BehaviourTree;
using GroveGames.BehaviourTree.Nodes;

public sealed class CharacterTree : BehaviourTree<Character>
{
    private const float AttackRange = 1f;

    protected override BehaviourNode Build(NodeBuilder<Character> nodes)
    {
        return nodes.Selector(
            nodes.While(static character => character.TargetDistance <= AttackRange, nodes.Cooldown(1f, nodes.Attack())),
            nodes.MoveToTarget(3f, AttackRange));
    }
}
