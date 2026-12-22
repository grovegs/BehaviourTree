namespace GroveGames.BehaviourTree;

public sealed class BehaviourTreeSettings : IBehaviourTreeSettings
{
    private readonly bool _isTracingEnabled;

    public bool IsTracingEnabled => _isTracingEnabled;

    public BehaviourTreeSettings(bool isTracingEnabled)
    {
        _isTracingEnabled = isTracingEnabled;
    }
}
