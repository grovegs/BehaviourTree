using System.ComponentModel.Design;
using System.Numerics;

using ConsoleApplication.Enemies;

using GroveGames.BehaviourTree;

namespace ConsoleApplication;

public static class Program
{
    private const float DeltaTime = 0.25f;
    private const int TickCount = 32;

    public static void Main()
    {
        using var services = new ServiceContainer();
        services.AddService(typeof(ILineOfSight), new WallLineOfSight(2f));
        services.AddService(typeof(IRangedAttack), new ConsoleRangedAttack());
        var enemy = new Enemy(2f, 4f);
        enemy.SetTargetPosition(new Vector2(10f, 0f));
        var tree = new BehaviourTreeFactory(services).Create<EnemyTree, Enemy>(enemy);

        tree.Start();

        for (var i = 0; i < TickCount; i++)
        {
            tree.Tick(DeltaTime);
            Console.WriteLine($"{(i + 1) * DeltaTime:0.00}s  x={enemy.Position.X:0.0}  moving={enemy.IsMoving}");
        }

        tree.Stop();
    }
}
