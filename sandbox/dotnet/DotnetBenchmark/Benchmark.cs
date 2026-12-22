using BenchmarkDotNet.Attributes;

using GroveGames.BehaviourTree;
using GroveGames.BehaviourTree.Nodes;
using GroveGames.BehaviourTree.Nodes.Composites;
using GroveGames.BehaviourTree.Nodes.Decorators;

namespace DotnetBenchmark;

[MemoryDiagnoser]
public class Benchmark
{
    private const float DeltaTime = 0.016f;

    private RunningTree _runningTree = null!;
    private FinishingTree _finishingTree = null!;
    private RunningTree _restartedTree = null!;

    [GlobalSetup]
    public void Setup()
    {
        var factory = new BehaviourTreeFactory();
        _runningTree = factory.Create<RunningTree, Agent>(new Agent());
        _runningTree.Start();
        _finishingTree = factory.Create<FinishingTree, Agent>(new Agent());
        _finishingTree.Start();
        _restartedTree = factory.Create<RunningTree, Agent>(new Agent());
    }

    [Benchmark]
    public void TickRunningBranch()
    {
        _runningTree.Tick(DeltaTime);
    }

    [Benchmark]
    public void TickFinishingBranches()
    {
        _finishingTree.Tick(DeltaTime);
    }

    [Benchmark]
    public void StartTickStop()
    {
        _restartedTree.Start();
        _restartedTree.Tick(DeltaTime);
        _restartedTree.Stop();
    }

    private sealed class Agent
    {
        private readonly bool _isAttacked;

        public bool IsAttacked => _isAttacked;

        public Agent()
        {
            _isAttacked = false;
        }
    }

    private sealed class FixedNode : BehaviourNode<Agent>
    {
        private readonly NodeState _result;

        public FixedNode(NodeState result)
        {
            _result = result;
        }

        protected override NodeState Tick(Agent context, float deltaTime)
        {
            return _result;
        }
    }

    private sealed class RunningTree : BehaviourTree<Agent>
    {
        protected override void Build(NodeBuilder<Agent> root)
        {
            root.Selector(static selector => selector
                .Conditional(static agent => agent.IsAttacked, static defend => defend.Add(new FixedNode(NodeState.Success)))
                .Sequence(static chase => chase
                    .Add(new FixedNode(NodeState.Success))
                    .Parallel(ParallelPolicy.AllSuccess, static move => move
                        .Add(new FixedNode(NodeState.Running))
                        .Inverter(static inverter => inverter.Add(new FixedNode(NodeState.Running))))));
        }
    }

    private sealed class FinishingTree : BehaviourTree<Agent>
    {
        protected override void Build(NodeBuilder<Agent> root)
        {
            root.Selector(static selector => selector
                .Conditional(static agent => agent.IsAttacked, static defend => defend.Add(new FixedNode(NodeState.Success)))
                .Sequence(static attack => attack
                    .Add(new FixedNode(NodeState.Success))
                    .Add(new FixedNode(NodeState.Failure)))
                .Sequence(static idle => idle
                    .Add(new FixedNode(NodeState.Success))
                    .Repeater(RepeatMode.UntilSuccess, static repeater => repeater.Add(new FixedNode(NodeState.Success)))));
        }
    }
}
