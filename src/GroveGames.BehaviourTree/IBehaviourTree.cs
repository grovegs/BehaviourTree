using GroveGames.BehaviourTree.Nodes;

namespace GroveGames.BehaviourTree;

public interface IBehaviourTree
{
    public string Name { get; }
    public INode Root { get; }
    public bool IsRunning { get; }

    public void Start();
    public void Tick(float deltaTime);
    public void Stop();
}
