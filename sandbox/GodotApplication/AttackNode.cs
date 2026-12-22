using Godot;

using GroveGames.BehaviourTree.Nodes;

[BehaviourNode]
public sealed class AttackNode : BehaviourNode<Character>
{
    protected override NodeState Tick(Character context, float deltaTime)
    {
        GD.Print("Attacking");
        return NodeState.Success;
    }
}
