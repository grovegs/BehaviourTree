namespace GroveGames.BehaviourTree.Nodes;

public interface INode
{
    public string Name { get; }
    public NodeState State { get; }
    public int ChildCount { get; }

    public INode GetChild(int index);
}
