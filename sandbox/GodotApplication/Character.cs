using Godot;

public sealed class Character
{
    private readonly Node3D _body;
    private readonly Node3D _target;

    public float TargetDistance => _body.Position.DistanceTo(_target.Position);

    public Character(Node3D body, Node3D target)
    {
        _body = body;
        _target = target;
    }

    public void MoveToTarget(float distance)
    {
        _body.Position = _body.Position.MoveToward(_target.Position, distance);
    }
}
