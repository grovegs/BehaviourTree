namespace GroveGames.BehaviourTree.Generator;

internal readonly struct NodeSource : IEquatable<NodeSource>
{
    private readonly string _fileName;
    private readonly string _code;

    public string FileName => _fileName;
    public string Code => _code;

    public NodeSource(string fileName, string code)
    {
        _fileName = fileName;
        _code = code;
    }

    public bool Equals(NodeSource other)
    {
        return _fileName == other._fileName && _code == other._code;
    }

    public override bool Equals(object? obj)
    {
        return obj is NodeSource other && Equals(other);
    }

    public override int GetHashCode()
    {
        return _code.GetHashCode();
    }
}
