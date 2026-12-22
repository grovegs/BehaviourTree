using GroveGames.BehaviourTree.Nodes;

namespace GroveGames.BehaviourTree.Tests.Nodes.Decorators;

public sealed class AlwaysSucceedNodeTests
{
    [Theory]
    [InlineData(NodeState.Success, NodeState.Success)]
    [InlineData(NodeState.Failure, NodeState.Success)]
    [InlineData(NodeState.Running, NodeState.Running)]
    public void Tick_ChildResult_IsMapped(NodeState childState, NodeState expected)
    {
        var tree = Start(nodes => nodes.AlwaysSucceed(nodes.Add(new TestNode(childState))));

        var state = Tick(tree);

        Assert.Equal(expected, state);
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
