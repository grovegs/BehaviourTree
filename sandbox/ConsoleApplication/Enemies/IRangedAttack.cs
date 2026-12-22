namespace ConsoleApplication.Enemies;

public interface IRangedAttack
{
    public float Shoot(Enemy enemy);
    public void Cancel(Enemy enemy);
}
