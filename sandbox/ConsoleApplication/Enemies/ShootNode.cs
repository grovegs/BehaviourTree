using GroveGames.BehaviourTree.Nodes;

namespace ConsoleApplication.Enemies;

[BehaviourNode]
public sealed class ShootNode : BehaviourNode<Enemy>
{
    private readonly IRangedAttack _attack;
    private float _remainingTime;

    public ShootNode(IRangedAttack attack)
    {
        _attack = attack;
        _remainingTime = 0f;
    }

    protected override void Enter(Enemy context)
    {
        _remainingTime = _attack.Shoot(context);
    }

    protected override NodeState Tick(Enemy context, float deltaTime)
    {
        _remainingTime -= deltaTime;
        return _remainingTime > 0f ? NodeState.Running : NodeState.Success;
    }

    protected override void Abort(Enemy context)
    {
        _attack.Cancel(context);
    }
}
