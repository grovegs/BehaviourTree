namespace ConsoleApplication.Enemies;

public sealed class ConsoleRangedAttack : IRangedAttack
{
    private const float Duration = 0.5f;

    public float Shoot(Enemy enemy)
    {
        Console.WriteLine($"Shoots from {enemy.TargetDistance:0.0} away");
        return Duration;
    }

    public void Cancel(Enemy enemy)
    {
        Console.WriteLine("Cancels its shot");
    }
}
