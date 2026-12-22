using GroveGames.BehaviourTree.Nodes;
using GroveGames.BehaviourTree.Nodes.Composites;

namespace GroveGames.BehaviourTree.Tests.Nodes;

public sealed class BehaviourNodeTests
{
    [Fact]
    public void Tick_NodeFinishes_EntersTicksAndExits()
    {
        var agent = new TestAgent(static root => root.Add(new TestNode("node", 2)));
        var tree = Start(agent);

        tree.Tick(1f);
        tree.Tick(1f);

        Assert.Equal(["node.Enter", "node.Tick", "node.Tick", "node.Exit"], agent.Events);
    }

    [Fact]
    public void Stop_NodeIsRunning_AbortsThenExits()
    {
        var agent = new TestAgent(static root => root.Add(new TestNode("node", 5)));
        var tree = Start(agent);
        tree.Tick(1f);

        tree.Stop();

        Assert.Equal(["node.Enter", "node.Tick", "node.Abort", "node.Exit"], agent.Events);
        Assert.Equal(NodeState.None, tree.Root.State);
    }

    [Fact]
    public void Stop_NodeHasFinished_DoesNotAbort()
    {
        var agent = new TestAgent(static root => root.Add(new TestNode("node", 1)));
        var tree = Start(agent);
        tree.Tick(1f);

        tree.Stop();

        Assert.Equal(["node.Enter", "node.Tick", "node.Exit"], agent.Events);
    }

    [Fact]
    public void Stop_NestedNodesAreRunning_AbortsTheChildBeforeItsParent()
    {
        var agent = new TestAgent(static root => root.Add(new TestComposite("parent"), static parent => parent.Add(new TestNode("child", 5))));
        var tree = Start(agent);
        tree.Tick(1f);
        agent.Events.Clear();

        tree.Stop();

        Assert.Equal(["child.Abort", "child.Exit", "parent.Abort", "parent.Exit"], agent.Events);
    }

    [Fact]
    public void Tick_ParentFinishesWhileItsChildRuns_AbortsTheChild()
    {
        var agent = new TestAgent(static root => root.Add(new TestComposite("parent", 2), static parent => parent.Add(new TestNode("child", 5))));
        var tree = Start(agent);
        tree.Tick(1f);
        agent.Events.Clear();

        tree.Tick(1f);

        Assert.Equal(["child.Tick", "child.Abort", "child.Exit", "parent.Exit"], agent.Events);
    }

    [Fact]
    public void Stop_AbortThrows_StillExitsEveryRunningNode()
    {
        var agent = new TestAgent(static root => root.Parallel(ParallelPolicy.AllSuccess, static parallel => parallel
            .Add(new ThrowingNode(isTickThrowing: false))
            .Add(new TestNode("second", 5))
            .Add(new TestNode("third", 5))));
        var tree = Start(agent);
        tree.Tick(1f);
        agent.Events.Clear();

        var exception = Record.Exception(tree.Stop);

        Assert.IsType<InvalidOperationException>(exception);
        Assert.Equal(["throwing.Exit", "second.Abort", "second.Exit", "third.Abort", "third.Exit"], agent.Events);
        Assert.False(tree.IsRunning);
    }

    [Fact]
    public void Tick_TickThrows_ReachesTheCallerAndExitsTheNode()
    {
        var agent = new TestAgent(static root => root.Add(new ThrowingNode(isTickThrowing: true)));
        var tree = Start(agent);

        var tickException = Record.Exception(() => tree.Tick(1f));
        var stopException = Record.Exception(tree.Stop);

        Assert.IsType<InvalidOperationException>(tickException);
        Assert.Null(stopException);
        Assert.Equal(["throwing.Exit"], agent.Events);
    }

    [Theory]
    [InlineData("Enter", new[] { "Enter", "Abort", "Exit", "Enter", "Tick", "Exit" })]
    [InlineData("Tick", new[] { "Enter", "Tick", "Abort", "Exit", "Enter", "Tick", "Exit" })]
    [InlineData("Exit", new[] { "Enter", "Tick", "Exit", "Enter", "Tick", "Exit" })]
    public void Tick_AfterAnException_BeginsAtTheRootAgain(string failingMethod, string[] expectedEvents)
    {
        var agent = new TestAgent(root => root.Sequence(sequence => sequence.Add(new FailingOnceNode(failingMethod))));
        var tree = Start(agent);

        var exception = Record.Exception(() => tree.Tick(1f));
        tree.Tick(1f);

        Assert.IsType<InvalidOperationException>(exception);
        Assert.True(tree.IsRunning);
        Assert.Equal(expectedEvents, agent.Events);
        Assert.Equal(NodeState.Success, tree.Root.State);
    }

    [Fact]
    public void Start_AbortThrows_StillRestarts()
    {
        var agent = new TestAgent(static root => root.Add(new ThrowingNode(isTickThrowing: false)));
        var tree = Start(agent);
        tree.Tick(1f);

        var exception = Record.Exception(tree.Start);

        Assert.IsType<InvalidOperationException>(exception);
        Assert.True(tree.IsRunning);
        Assert.Equal(["throwing.Exit"], agent.Events);
    }

    [Fact]
    public void Tick_NodeReturnsNone_Throws()
    {
        var agent = new TestAgent(static root => root.Add(new NoResultNode()));
        var tree = Start(agent);

        var exception = Record.Exception(() => tree.Tick(1f));

        Assert.IsType<InvalidOperationException>(exception);
        Assert.Contains("NoResult", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Time_TreeIsTicked_IsTheTimeSinceStart()
    {
        var node = new TimeNode();
        var agent = new TestAgent(root => root.Add(node));
        var tree = Start(agent);
        tree.Tick(0.5f);
        tree.Tick(0.25f);
        var firstTime = node.LastTime;

        tree.Start();
        tree.Tick(0.5f);

        Assert.Equal(0.75d, firstTime);
        Assert.Equal(0.5d, node.LastTime);
    }

    [Fact]
    public void Name_NoNameGiven_IsTheTypeNameWithoutNode()
    {
        var agent = new TestAgent(static root => root.Add(new TimeNode()));

        var tree = Start(agent);

        Assert.Equal("Time", tree.Root.Name);
    }

    private static TestTree Start(TestAgent agent)
    {
        var tree = new BehaviourTreeFactory().Create<TestTree, TestAgent>(agent);
        tree.Start();
        return tree;
    }

    private sealed class TestAgent
    {
        private readonly Action<NodeBuilder<TestAgent>> _build;
        private readonly List<string> _events;

        public List<string> Events => _events;

        public TestAgent(Action<NodeBuilder<TestAgent>> build)
        {
            _build = build;
            _events = [];
        }

        public void BuildNodes(NodeBuilder<TestAgent> root)
        {
            _build(root);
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
        private readonly string _label;
        private readonly int _duration;
        private int _tickCount;

        public TestNode(string label, int duration)
        {
            _label = label;
            _duration = duration;
        }

        protected override void Enter(TestAgent context)
        {
            _tickCount = 0;
            context.Events.Add($"{_label}.Enter");
        }

        protected override NodeState Tick(TestAgent context, float deltaTime)
        {
            context.Events.Add($"{_label}.Tick");
            return ++_tickCount < _duration ? NodeState.Running : NodeState.Success;
        }

        protected override void Abort(TestAgent context)
        {
            context.Events.Add($"{_label}.Abort");
        }

        protected override void Exit(TestAgent context)
        {
            context.Events.Add($"{_label}.Exit");
        }
    }

    private sealed class TestComposite : Composite<TestAgent>
    {
        private readonly string _label;
        private readonly int _duration;
        private int _tickCount;

        public TestComposite(string label, int duration = int.MaxValue)
        {
            _label = label;
            _duration = duration;
        }

        protected override NodeState Tick(TestAgent context, float deltaTime)
        {
            TickChild(0, context, deltaTime);
            return ++_tickCount < _duration ? NodeState.Running : NodeState.Success;
        }

        protected override void Abort(TestAgent context)
        {
            context.Events.Add($"{_label}.Abort");
        }

        protected override void Exit(TestAgent context)
        {
            context.Events.Add($"{_label}.Exit");
        }
    }

    private sealed class FailingOnceNode : BehaviourNode<TestAgent>
    {
        private readonly string _failingMethod;
        private bool _hasFailed;

        public FailingOnceNode(string failingMethod)
        {
            _failingMethod = failingMethod;
        }

        protected override void Enter(TestAgent context)
        {
            Record(context, "Enter");
        }

        protected override NodeState Tick(TestAgent context, float deltaTime)
        {
            Record(context, "Tick");
            return NodeState.Success;
        }

        protected override void Abort(TestAgent context)
        {
            Record(context, "Abort");
        }

        protected override void Exit(TestAgent context)
        {
            Record(context, "Exit");
        }

        private void Record(TestAgent context, string method)
        {
            context.Events.Add(method);

            if (method == _failingMethod && !_hasFailed)
            {
                _hasFailed = true;
                throw new InvalidOperationException(method);
            }
        }
    }

    private sealed class ThrowingNode : BehaviourNode<TestAgent>
    {
        private readonly bool _isTickThrowing;

        public ThrowingNode(bool isTickThrowing)
        {
            _isTickThrowing = isTickThrowing;
        }

        protected override NodeState Tick(TestAgent context, float deltaTime)
        {
            return _isTickThrowing ? throw new InvalidOperationException("Tick") : NodeState.Running;
        }

        protected override void Abort(TestAgent context)
        {
            throw new InvalidOperationException("Abort");
        }

        protected override void Exit(TestAgent context)
        {
            context.Events.Add("throwing.Exit");
        }
    }

    private sealed class NoResultNode : BehaviourNode<TestAgent>
    {
        protected override NodeState Tick(TestAgent context, float deltaTime)
        {
            return NodeState.None;
        }
    }

    private sealed class TimeNode : BehaviourNode<TestAgent>
    {
        private double _lastTime;

        public double LastTime => _lastTime;

        protected override NodeState Tick(TestAgent context, float deltaTime)
        {
            _lastTime = Time;
            return NodeState.Running;
        }
    }
}
