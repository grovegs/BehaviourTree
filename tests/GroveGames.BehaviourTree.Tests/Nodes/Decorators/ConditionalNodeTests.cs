using GroveGames.BehaviourTree.Nodes;

namespace GroveGames.BehaviourTree.Tests.Nodes.Decorators;

public sealed class ConditionalNodeTests
{
    [Fact]
    public void Tick_ConditionIsTrue_RunsTheChild()
    {
        var child = new TestNode(NodeState.Success);
        var tree = Start(root => root.Conditional(static agent => agent.IsReady, decorator => decorator.Add(child)));

        var state = Tick(tree);

        Assert.Equal(NodeState.Success, state);
    }

    [Fact]
    public void Tick_ConditionTurnsFalse_AbortsTheRunningChild()
    {
        var child = new TestNode(NodeState.Running);
        var tree = Start(root => root.Conditional(static agent => agent.IsReady, decorator => decorator.Add(child)));
        Tick(tree);
        tree.Context.SetReady(false);

        var state = Tick(tree);

        Assert.Equal(NodeState.Failure, state);
        Assert.Equal(1, child.AbortCount);
        Assert.Equal(1, child.TickCount);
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
