using GroveGames.BehaviourTree.Nodes;

namespace GroveGames.BehaviourTree.Tests.Nodes.Decorators;

public sealed class ResetNodeTests
{
    [Fact]
    public void Tick_ConditionTurnsTrue_ClearsWhatTheBranchRemembers()
    {
        var child = new TestNode(NodeState.Success);
        var tree = Start(root => root.Reset(static agent => !agent.IsReady, reset => reset.SuccessOnce(once => once.Add(child))));
        Tick(tree);
        Tick(tree);
        tree.Context.SetReady(false);

        var state = Tick(tree);
        tree.Context.SetReady(true);
        Tick(tree);

        Assert.Equal(NodeState.Success, state);
        Assert.Equal(2, child.TickCount);
    }

    [Fact]
    public void Tick_ConditionTurnsTrue_AbortsTheRunningChild()
    {
        var child = new TestNode(NodeState.Running);
        var tree = Start(root => root.Reset(static agent => !agent.IsReady, decorator => decorator.Add(child)));
        Tick(tree);
        tree.Context.SetReady(false);

        Tick(tree);

        Assert.Equal(1, child.AbortCount);
        Assert.Equal(1, child.ExitCount);
    }

    [Fact]
    public void Tick_AbortThrows_StillClearsWhatTheBranchRemembers()
    {
        var child = new TestNode(NodeState.Success);
        var tree = Start(root => root.Reset(static agent => !agent.IsReady, reset => reset.Sequence(sequence => sequence
            .SuccessOnce(once => once.Add(child))
            .Add(new ThrowingNode()))));
        Tick(tree);
        tree.Context.SetReady(false);

        var exception = Record.Exception(() => tree.Tick(1f));
        tree.Context.SetReady(true);
        Tick(tree);

        Assert.IsType<InvalidOperationException>(exception);
        Assert.Equal(2, child.TickCount);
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

    private sealed class ThrowingNode : BehaviourNode<TestAgent>
    {
        protected override NodeState Tick(TestAgent context, float deltaTime)
        {
            return NodeState.Running;
        }

        protected override void Abort(TestAgent context)
        {
            throw new InvalidOperationException("Abort");
        }
    }
}
