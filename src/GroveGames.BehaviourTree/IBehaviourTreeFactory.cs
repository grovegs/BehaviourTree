namespace GroveGames.BehaviourTree;

public interface IBehaviourTreeFactory
{
    public TTree Create<TTree, TContext>(TContext context) where TTree : BehaviourTree<TContext>, new();
}
