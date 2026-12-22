using GroveGames.BehaviourTree.Nodes;
using GroveGames.BehaviourTree.Nodes.Decorators;

namespace GroveGames.BehaviourTree.Tests.Nodes.Decorators;

public sealed class RepeatNodeTests
{
    [Fact]
    public void Tick_LastRepeatFinishes_ReturnsSuccessOnTheSameTick()
    {
        var child = new TestNode(NodeState.Success);
        var tree = Start(nodes => nodes.Repeat(RepeatMode.FixedCount, nodes.Add(child), 2));

        var firstState = Tick(tree);
        var secondState = Tick(tree);

        Assert.Equal(NodeState.Running, firstState);
        Assert.Equal(NodeState.Success, secondState);
        Assert.Equal(2, child.TickCount);
    }

    [Fact]
    public void Tick_ChildIsRunning_DoesNotCountARepeat()
    {
        var child = new TestNode(NodeState.Running, NodeState.Success);
        var tree = Start(nodes => nodes.Repeat(RepeatMode.FixedCount, nodes.Add(child), 1));

        var firstState = Tick(tree);
        var secondState = Tick(tree);

        Assert.Equal(NodeState.Running, firstState);
        Assert.Equal(NodeState.Success, secondState);
    }

    [Fact]
    public void Start_FixedCountWasInterrupted_CountsFromZeroAgain()
    {
        var child = new TestNode(NodeState.Success);
        var tree = Start(nodes => nodes.Repeat(RepeatMode.FixedCount, nodes.Add(child), 2));
        Tick(tree);

        tree.Start();
        var state = Tick(tree);

        Assert.Equal(NodeState.Running, state);
    }

    [Fact]
    public void Tick_UntilSuccess_RepeatsFailures()
    {
        var child = new TestNode(NodeState.Failure, NodeState.Success);
        var tree = Start(nodes => nodes.Repeat(RepeatMode.UntilSuccess, nodes.Add(child)));

        var firstState = Tick(tree);
        var secondState = Tick(tree);

        Assert.Equal(NodeState.Running, firstState);
        Assert.Equal(NodeState.Success, secondState);
    }

    [Fact]
    public void Tick_UntilFailure_RepeatsSuccesses()
    {
        var child = new TestNode(NodeState.Success, NodeState.Failure);
        var tree = Start(nodes => nodes.Repeat(RepeatMode.UntilFailure, nodes.Add(child)));

        var firstState = Tick(tree);
        var secondState = Tick(tree);

        Assert.Equal(NodeState.Running, firstState);
        Assert.Equal(NodeState.Failure, secondState);
    }

    [Fact]
    public void Tick_Infinite_NeverFinishes()
    {
        var child = new TestNode(NodeState.Success, NodeState.Failure);
        var tree = Start(nodes => nodes.Repeat(RepeatMode.Infinite, nodes.Add(child)));

        Tick(tree);
        var state = Tick(tree);

        Assert.Equal(NodeState.Running, state);
        Assert.Equal(2, child.ExitCount);
    }

    [Fact]
    public void Repeater_FixedCountWithoutACount_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Start(nodes => nodes.Repeat(RepeatMode.FixedCount, nodes.Add(new TestNode(NodeState.Success)))));
    }

    private static TestTree Start(Func<NodeBuilder<TestAgent>, BehaviourNode> build)
    {
        var tree = new BehaviourTreeFactory().Create<TestTree, TestAgent>(new TestAgent(build));
        tree.Start();
        return tree;
    }

    private static NodeState Tick(TestTree tree, float deltaTime = 1f)
    {
        tree.Tick(deltaTime);
        return tree.Root.State;
    }

    private sealed class TestAgent
    {
        private readonly Func<NodeBuilder<TestAgent>, BehaviourNode> _build;
        private bool _isReady;

        public bool IsReady => _isReady;

        public TestAgent(Func<NodeBuilder<TestAgent>, BehaviourNode> build)
        {
            _build = build;
            _isReady = true;
        }

        public BehaviourNode BuildNodes(NodeBuilder<TestAgent> nodes)
        {
            return _build(nodes);
        }

        public void SetReady(bool isReady)
        {
            _isReady = isReady;
        }
    }

    private sealed class TestTree : BehaviourTree<TestAgent>
    {
        protected override BehaviourNode Build(NodeBuilder<TestAgent> nodes)
        {
            return nodes.Context.BuildNodes(nodes);
        }
    }

    private sealed class TestNode : BehaviourNode<TestAgent>
    {
        private readonly NodeState[] _results;
        private int _tickCount;
        private int _abortCount;
        private int _exitCount;

        public int TickCount => _tickCount;
        public int AbortCount => _abortCount;
        public int ExitCount => _exitCount;

        public TestNode(params NodeState[] results)
        {
            _results = results;
        }

        protected override NodeState Tick(TestAgent context, float deltaTime)
        {
            var result = _results[Math.Min(_tickCount, _results.Length - 1)];
            _tickCount++;
            return result;
        }

        protected override void Abort(TestAgent context)
        {
            _abortCount++;
        }

        protected override void Exit(TestAgent context)
        {
            _exitCount++;
        }
    }
}
