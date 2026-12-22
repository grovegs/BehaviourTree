using GroveGames.BehaviourTree.Nodes;

namespace GroveGames.BehaviourTree.Tests.Nodes.Composites;

public sealed class SelectorNodeTests
{
    [Fact]
    public void Tick_FirstChildFails_ReturnsTheNextResult()
    {
        var first = new TestNode(NodeState.Failure);
        var second = new TestNode(NodeState.Success);
        var tree = Start(root => root.Selector(children => children.Add(first).Add(second)));

        var state = Tick(tree);

        Assert.Equal(NodeState.Success, state);
        Assert.Equal(1, first.TickCount);
    }

    [Fact]
    public void Tick_ChildSucceeds_SkipsTheRest()
    {
        var first = new TestNode(NodeState.Success);
        var second = new TestNode(NodeState.Success);
        var tree = Start(root => root.Selector(children => children.Add(first).Add(second)));

        Tick(tree);

        Assert.Equal(0, second.TickCount);
    }

    [Fact]
    public void Tick_EveryChildFails_ReturnsFailure()
    {
        var first = new TestNode(NodeState.Failure);
        var second = new TestNode(NodeState.Failure);
        var tree = Start(root => root.Selector(children => children.Add(first).Add(second)));

        var state = Tick(tree);

        Assert.Equal(NodeState.Failure, state);
    }

    [Fact]
    public void Tick_ChildIsRunning_ResumesThatChild()
    {
        var first = new TestNode(NodeState.Failure);
        var second = new TestNode(NodeState.Running);
        var tree = Start(root => root.Selector(children => children.Add(first).Add(second)));

        Tick(tree);
        Tick(tree);

        Assert.Equal(1, first.TickCount);
        Assert.Equal(2, second.TickCount);
    }

    [Fact]
    public void Tick_AfterFinishing_StartsFromTheFirstChild()
    {
        var first = new TestNode(NodeState.Failure);
        var second = new TestNode(NodeState.Success);
        var tree = Start(root => root.Selector(children => children.Add(first).Add(second)));

        Tick(tree);
        Tick(tree);

        Assert.Equal(2, first.TickCount);
    }

    [Fact]
    public void Tick_NoChildren_ReturnsFailure()
    {
        var tree = Start(root => root.Selector(_ => { }));

        var state = Tick(tree);

        Assert.Equal(NodeState.Failure, state);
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
