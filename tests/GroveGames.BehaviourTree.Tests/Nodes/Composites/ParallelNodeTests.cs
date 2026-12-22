using GroveGames.BehaviourTree.Nodes;
using GroveGames.BehaviourTree.Nodes.Composites;

namespace GroveGames.BehaviourTree.Tests.Nodes.Composites;

public sealed class ParallelNodeTests
{
    [Fact]
    public void Tick_ChildHasFinished_IsNotRunAgain()
    {
        var finished = new TestNode(NodeState.Success);
        var running = new TestNode(NodeState.Running);
        var tree = Start(root => root.Parallel(ParallelPolicy.AllSuccess, children => children.Add(finished).Add(running)));

        Tick(tree);
        Tick(tree);

        Assert.Equal(1, finished.TickCount);
        Assert.Equal(2, running.TickCount);
    }

    [Fact]
    public void Tick_ParallelStartsAgain_RunsEveryChildAgain()
    {
        var first = new TestNode(NodeState.Success);
        var second = new TestNode(NodeState.Success);
        var tree = Start(root => root.Parallel(ParallelPolicy.AllSuccess, children => children.Add(first).Add(second)));

        Tick(tree);
        Tick(tree);

        Assert.Equal(2, first.TickCount);
        Assert.Equal(2, second.TickCount);
    }

    [Fact]
    public void Tick_AnySuccessResolves_AbortsRunningChildren()
    {
        var running = new TestNode(NodeState.Running);
        var succeeding = new TestNode(NodeState.Success);
        var tree = Start(root => root.Parallel(ParallelPolicy.AnySuccess, children => children.Add(running).Add(succeeding)));

        var state = Tick(tree);

        Assert.Equal(NodeState.Success, state);
        Assert.Equal(1, running.AbortCount);
        Assert.Equal(1, running.ExitCount);
        Assert.Equal(0, succeeding.AbortCount);
    }

    [Fact]
    public void Tick_AnySuccessAndEveryChildFails_ReturnsFailure()
    {
        var first = new TestNode(NodeState.Failure);
        var second = new TestNode(NodeState.Failure);
        var tree = Start(root => root.Parallel(ParallelPolicy.AnySuccess, children => children.Add(first).Add(second)));

        var state = Tick(tree);

        Assert.Equal(NodeState.Failure, state);
    }

    [Fact]
    public void Tick_AllSuccessAndEveryChildSucceeds_ReturnsSuccess()
    {
        var first = new TestNode(NodeState.Running, NodeState.Success);
        var second = new TestNode(NodeState.Success);
        var tree = Start(root => root.Parallel(ParallelPolicy.AllSuccess, children => children.Add(first).Add(second)));

        var firstState = Tick(tree);
        var secondState = Tick(tree);

        Assert.Equal(NodeState.Running, firstState);
        Assert.Equal(NodeState.Success, secondState);
    }

    [Fact]
    public void Tick_AllSuccessAndChildFails_WaitsForTheRestThenFails()
    {
        var failing = new TestNode(NodeState.Failure);
        var running = new TestNode(NodeState.Running, NodeState.Success);
        var tree = Start(root => root.Parallel(ParallelPolicy.AllSuccess, children => children.Add(failing).Add(running)));

        var firstState = Tick(tree);
        var secondState = Tick(tree);

        Assert.Equal(NodeState.Running, firstState);
        Assert.Equal(NodeState.Failure, secondState);
        Assert.Equal(1, failing.TickCount);
    }

    [Fact]
    public void Tick_FirstFailureAndChildFails_AbortsRunningChildren()
    {
        var running = new TestNode(NodeState.Running);
        var failing = new TestNode(NodeState.Failure);
        var tree = Start(root => root.Parallel(ParallelPolicy.FirstFailure, children => children.Add(running).Add(failing)));

        var state = Tick(tree);

        Assert.Equal(NodeState.Failure, state);
        Assert.Equal(1, running.AbortCount);
    }

    [Fact]
    public void Tick_FirstFailureAndEveryChildSucceeds_ReturnsSuccess()
    {
        var first = new TestNode(NodeState.Success);
        var second = new TestNode(NodeState.Success);
        var tree = Start(root => root.Parallel(ParallelPolicy.FirstFailure, children => children.Add(first).Add(second)));

        var state = Tick(tree);

        Assert.Equal(NodeState.Success, state);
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
