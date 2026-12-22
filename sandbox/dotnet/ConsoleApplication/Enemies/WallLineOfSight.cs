namespace ConsoleApplication.Enemies;

public sealed class WallLineOfSight : ILineOfSight
{
    private readonly float _wallPosition;

    public WallLineOfSight(float wallPosition)
    {
        _wallPosition = wallPosition;
    }

    public bool HasLineOfSight(Enemy enemy)
    {
        return enemy.Position.X >= _wallPosition;
    }
}
