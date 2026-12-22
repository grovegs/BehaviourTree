using GroveGames.BehaviourTree.Nodes;

namespace GroveGames.BehaviourTree.Tests.Nodes.Decorators;

public sealed class CooldownNodeTests
{
    [Fact]
    public void Tick_ParentFinished_KeepsTheCooldown()
    {
        var child = new TestNode(NodeState.Success);
        var tree = Start(nodes => nodes.Sequence(nodes.Cooldown(5f, nodes.Add(child))));
        Tick(tree);

        var state = Tick(tree);

        Assert.Equal(NodeState.Failure, state);
        Assert.Equal(1, child.TickCount);
    }

    [Fact]
    public void Tick_DurationHasPassed_RunsTheChildAgain()
    {
        var child = new TestNode(NodeState.Success);
        var tree = Start(nodes => nodes.Cooldown(2f, nodes.Add(child)));
        Tick(tree);
        Tick(tree);

        var state = Tick(tree);

        Assert.Equal(NodeState.Success, state);
        Assert.Equal(2, child.TickCount);
    }

    [Fact]
    public void Tick_BranchWasNotVisited_CooldownStillRanDown()
    {
        var child = new TestNode(NodeState.Success);
        var tree = Start(nodes => nodes.While(static agent => agent.IsReady, nodes.Cooldown(3f, nodes.Add(child))));
        Tick(tree);
        tree.Context.SetReady(false);
        Tick(tree);
        Tick(tree);
        tree.Context.SetReady(true);

        Tick(tree);

        Assert.Equal(2, child.TickCount);
    }

    [Fact]
    public void Tick_ChildIsRunning_DoesNotCoolDown()
    {
        var child = new TestNode(NodeState.Running);
        var tree = Start(nodes => nodes.Cooldown(5f, nodes.Add(child)));

        Tick(tree);
        Tick(tree);

        Assert.Equal(2, child.TickCount);
    }

    [Fact]
    public void Tick_ChildWasInterrupted_StartsNoCooldown()
    {
        var child = new TestNode(NodeState.Running);
        var tree = Start(nodes => nodes.While(static agent => agent.IsReady, nodes.Cooldown(5f, nodes.Add(child))));
        Tick(tree);
        tree.Context.SetReady(false);
        Tick(tree);
        tree.Context.SetReady(true);

        Tick(tree);

        Assert.Equal(2, child.TickCount);
    }

    [Fact]
    public void Start_AfterStop_ClearsTheCooldown()
    {
        var child = new TestNode(NodeState.Success);
        var tree = Start(nodes => nodes.Cooldown(5f, nodes.Add(child)));
        Tick(tree);
        tree.Stop();
        tree.Start();

        Tick(tree);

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
