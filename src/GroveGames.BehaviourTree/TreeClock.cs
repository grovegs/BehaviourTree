namespace GroveGames.BehaviourTree;

internal sealed class TreeClock
{
    private double _time;

    public double Time => _time;

    public void Advance(float deltaTime)
    {
        _time += deltaTime;
    }

    public void Restart()
    {
        _time = 0d;
    }
}
