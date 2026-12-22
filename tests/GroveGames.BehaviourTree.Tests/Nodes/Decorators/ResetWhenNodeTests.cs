using GroveGames.BehaviourTree.Nodes;

namespace GroveGames.BehaviourTree.Tests.Nodes.Decorators;

public sealed class ResetWhenNodeTests
{
    [Fact]
    public void Tick_ConditionTurnsTrue_ClearsWhatTheBranchRemembers()
    {
        var child = new TestNode(NodeState.Success);
        var tree = Start(nodes => nodes.ResetWhen(static agent => !agent.IsReady, nodes.SuccessOnce(nodes.Add(child))));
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
    public void Tick_ConditionTurnsTrue_ResetsCustomNodesWithTheContext()
    {
        var child = new ResettableNode();
        var tree = Start(nodes => nodes.ResetWhen(static agent => !agent.IsReady, nodes.Add(child)));
        Tick(tree);
        tree.Context.SetReady(false);

        Tick(tree);

        Assert.Equal(2, child.ResetCount);
        Assert.Same(tree.Context, child.ResetContext);
    }

    [Fact]
    public void Tick_ConditionTurnsTrue_AbortsTheRunningChild()
    {
        var child = new TestNode(NodeState.Running);
        var tree = Start(nodes => nodes.ResetWhen(static agent => !agent.IsReady, nodes.Add(child)));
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
        var tree = Start(nodes => nodes.ResetWhen(static agent => !agent.IsReady, nodes.Sequence(
            nodes.SuccessOnce(nodes.Add(child)),
            nodes.Add(new ThrowingNode()))));
        Tick(tree);
        tree.Context.SetReady(false);

        var exception = Record.Exception(() => tree.Tick(1f));
        tree.Context.SetReady(true);
        Tick(tree);

        Assert.IsType<InvalidOperationException>(exception);
        Assert.Equal(2, child.TickCount);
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

    private sealed class ResettableNode : BehaviourNode<TestAgent>
    {
        private TestAgent? _resetContext;
        private int _resetCount;

        public TestAgent? ResetContext => _resetContext;
        public int ResetCount => _resetCount;

        protected override NodeState Tick(TestAgent context, float deltaTime)
        {
            return NodeState.Running;
        }

        protected override void Reset(TestAgent context)
        {
            _resetContext = context;
            _resetCount++;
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
