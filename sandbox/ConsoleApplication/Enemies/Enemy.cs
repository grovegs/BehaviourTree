using System.Numerics;

namespace ConsoleApplication.Enemies;

public sealed class Enemy
{
    private readonly float _speed;
    private readonly float _attackRange;
    private Vector2 _position;
    private Vector2 _targetPosition;
    private bool _isMoving;

    public float AttackRange => _attackRange;
    public Vector2 Position => _position;
    public Vector2 TargetPosition => _targetPosition;
    public float TargetDistance => Vector2.Distance(_position, _targetPosition);
    public bool IsMoving => _isMoving;

    public Enemy(float speed, float attackRange)
    {
        _speed = speed;
        _attackRange = attackRange;
        _position = Vector2.Zero;
        _targetPosition = Vector2.Zero;
        _isMoving = false;
    }

    public void SetTargetPosition(Vector2 targetPosition)
    {
        _targetPosition = targetPosition;
    }

    public void MoveToTarget(float deltaTime)
    {
        _isMoving = true;
        _position += Vector2.Normalize(_targetPosition - _position) * _speed * deltaTime;
    }

    public void StopMoving()
    {
        _isMoving = false;
    }
}
