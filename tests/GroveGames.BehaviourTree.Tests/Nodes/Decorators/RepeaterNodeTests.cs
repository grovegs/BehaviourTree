using GroveGames.BehaviourTree.Nodes;
using GroveGames.BehaviourTree.Nodes.Decorators;

namespace GroveGames.BehaviourTree.Tests.Nodes.Decorators;

public sealed class RepeaterNodeTests
{
    [Fact]
    public void Tick_LastRepeatFinishes_ReturnsSuccessOnTheSameTick()
    {
        var child = new TestNode(NodeState.Success);
        var tree = Start(root => root.Repeater(RepeatMode.FixedCount, repeater => repeater.Add(child), 2));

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
        var tree = Start(root => root.Repeater(RepeatMode.FixedCount, repeater => repeater.Add(child), 1));

        var firstState = Tick(tree);
        var secondState = Tick(tree);

        Assert.Equal(NodeState.Running, firstState);
        Assert.Equal(NodeState.Success, secondState);
    }

    [Fact]
    public void Start_FixedCountWasInterrupted_CountsFromZeroAgain()
    {
        var child = new TestNode(NodeState.Success);
        var tree = Start(root => root.Repeater(RepeatMode.FixedCount, repeater => repeater.Add(child), 2));
        Tick(tree);

        tree.Start();
        var state = Tick(tree);

        Assert.Equal(NodeState.Running, state);
    }

    [Fact]
    public void Tick_UntilSuccess_RepeatsFailures()
    {
        var child = new TestNode(NodeState.Failure, NodeState.Success);
        var tree = Start(root => root.Repeater(RepeatMode.UntilSuccess, decorator => decorator.Add(child)));

        var firstState = Tick(tree);
        var secondState = Tick(tree);

        Assert.Equal(NodeState.Running, firstState);
        Assert.Equal(NodeState.Success, secondState);
    }

    [Fact]
    public void Tick_UntilFailure_RepeatsSuccesses()
    {
        var child = new TestNode(NodeState.Success, NodeState.Failure);
        var tree = Start(root => root.Repeater(RepeatMode.UntilFailure, decorator => decorator.Add(child)));

        var firstState = Tick(tree);
        var secondState = Tick(tree);

        Assert.Equal(NodeState.Running, firstState);
        Assert.Equal(NodeState.Failure, secondState);
    }

    [Fact]
    public void Tick_Infinite_NeverFinishes()
    {
        var child = new TestNode(NodeState.Success, NodeState.Failure);
        var tree = Start(root => root.Repeater(RepeatMode.Infinite, decorator => decorator.Add(child)));

        Tick(tree);
        var state = Tick(tree);

        Assert.Equal(NodeState.Running, state);
        Assert.Equal(2, child.ExitCount);
    }

    [Fact]
    public void Repeater_FixedCountWithoutACount_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Start(root => root.Repeater(RepeatMode.FixedCount, repeater => repeater.Add(new TestNode(NodeState.Success)))));
    }

    private static TestTree Start(Action<NodeBuilder<TestAgent>> build)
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
        private readonly Action<NodeBuilder<TestAgent>> _build;
        private bool _isReady;

        public bool IsReady => _isReady;

        public TestAgent(Action<NodeBuilder<TestAgent>> build)
        {
            _build = build;
            _isReady = true;
        }

        public void BuildNodes(NodeBuilder<TestAgent> root)
        {
            _build(root);
        }

        public void SetReady(bool isReady)
        {
            _isReady = isReady;
        }
    }

    private sealed class TestTree : BehaviourTree<TestAgent>
    {
        protected override void Build(NodeBuilder<TestAgent> root)
        {
            root.Context.BuildNodes(root);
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
