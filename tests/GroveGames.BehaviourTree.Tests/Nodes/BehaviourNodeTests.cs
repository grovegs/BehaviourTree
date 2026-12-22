using GroveGames.BehaviourTree.Nodes;
using GroveGames.BehaviourTree.Nodes.Composites;
using GroveGames.BehaviourTree.Nodes.Decorators;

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

    [Fact]
    public void State_ParentStartedAgain_IsNoneForNodesNotReachedYet()
    {
        var agent = new TestAgent(static root => root.Add(new TestComposite("parent"), static parent => parent.Sequence(static sequence => sequence
            .Add(new TestNode("first", 1))
            .Add(new TestNode("second", 2)))));
        var tree = Start(agent);
        tree.Tick(1f);
        tree.Tick(1f);
        var sequence = tree.Root.GetChild(0);
        var secondState = sequence.GetChild(1).State;

        tree.Start();

        Assert.Equal(NodeState.Success, secondState);
        Assert.Equal(NodeState.None, sequence.State);
        Assert.Equal(NodeState.None, sequence.GetChild(0).State);
        Assert.Equal(NodeState.None, sequence.GetChild(1).State);
    }

    [Fact]
    public void State_GrandparentStartsAgain_IsNoneForGrandchildrenOfTheOldRun()
    {
        var agent = new TestAgent(static root => root.Sequence(static sequence => sequence
            .Add(new TestNode("first", 2))
            .Inverter(static inverter => inverter.Add(new TestNode("inverted", 1)))));
        var tree = Start(agent);
        tree.Tick(1f);
        tree.Tick(1f);
        var inverted = tree.Root.GetChild(1).GetChild(0);
        var finishedState = inverted.State;

        tree.Tick(1f);

        Assert.Equal(NodeState.Success, finishedState);
        Assert.Equal(NodeState.None, inverted.State);
    }

    [Fact]
    public void Tick_NestedRunningNodeFinishes_ContinuesInEveryAncestor()
    {
        var agent = new TestAgent(static root => root.Sequence(static outer => outer
            .Selector(static selector => selector
                .Sequence(static inner => inner
                    .Add(new TestNode("first", 3))
                    .Add(new TestNode("second", 2))))
            .Add(new TestNode("third", 1))));
        var tree = Start(agent);

        for (var i = 0; i < 4; i++)
        {
            tree.Tick(1f);
        }

        Assert.Equal(["first.Enter", "first.Tick", "first.Tick", "first.Tick", "first.Exit", "second.Enter", "second.Tick", "second.Tick", "second.Exit", "third.Enter", "third.Tick", "third.Exit"], agent.Events);
        Assert.Equal(NodeState.Success, tree.Root.State);
    }

    [Fact]
    public void Tick_NestedRunningNodeThrows_AbortsEveryAncestorAndBeginsAgain()
    {
        var agent = new TestAgent(static root => root.Sequence(static outer => outer.Selector(static selector => selector
            .Add(new ThrowingOnTickNode(3)))));
        var tree = Start(agent);
        tree.Tick(1f);
        tree.Tick(1f);

        var exception = Record.Exception(() => tree.Tick(1f));
        var states = new[] { tree.Root.State, tree.Root.GetChild(0).State, tree.Root.GetChild(0).GetChild(0).State };
        tree.Tick(1f);

        Assert.IsType<InvalidOperationException>(exception);
        Assert.Equal([NodeState.None, NodeState.None, NodeState.None], states);
        Assert.Equal(["Enter", "Exit", "Enter"], agent.Events);
        Assert.Equal(NodeState.Running, tree.Root.State);
    }

    [Fact]
    public void Tick_ParentCatchesItsChildsException_StillExitsTheChild()
    {
        var agent = new TestAgent(static root => root.Add(new CatchingDecorator(), static decorator => decorator.Selector(static selector => selector
            .Add(new ThrowingNodeWithExit()))));
        var tree = Start(agent);

        tree.Tick(1f);

        Assert.Equal(["caught", "Exit"], agent.Events);
        Assert.Equal(NodeState.Failure, tree.Root.State);
    }

    [Fact]
    public void Tick_ExitThrowsWhileAFailedRunIsAborted_KeepsTheTreeUsable()
    {
        var agent = new TestAgent(static root => root.Add(new ThrowingTwiceNode()));
        var tree = Start(agent);
        Assert.Throws<InvalidOperationException>(() => tree.Tick(1f));

        tree.Tick(1f);

        Assert.Equal(["Tick", "Abort", "Exit", "Tick"], agent.Events);
        Assert.Equal(NodeState.Running, tree.Root.State);
    }

    [Fact]
    public void State_ReadInsideTick_IsRunning()
    {
        var node = new StateReadingNode();
        var agent = new TestAgent(root => root.Sequence(sequence => sequence.Add(node)));
        var tree = Start(agent);

        tree.Tick(1f);

        Assert.Equal(NodeState.Running, node.StateInTick);
        Assert.Equal(NodeState.Success, node.State);
    }

    [Fact]
    public void Tick_HooksComeFromABaseClass_RunsThem()
    {
        var agent = new TestAgent(static root => root.Add(new InheritingNode()));
        var tree = Start(agent);

        tree.Tick(1f);
        tree.Stop();

        Assert.Equal(["Enter", "Abort", "Exit"], agent.Events);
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
            TickChild(0, deltaTime);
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

    private sealed class ThrowingOnTickNode : BehaviourNode<TestAgent>
    {
        private readonly int _throwingTick;
        private int _tickCount;

        public ThrowingOnTickNode(int throwingTick)
        {
            _throwingTick = throwingTick;
        }

        protected override void Enter(TestAgent context)
        {
            context.Events.Add("Enter");
        }

        protected override NodeState Tick(TestAgent context, float deltaTime)
        {
            return ++_tickCount == _throwingTick ? throw new InvalidOperationException("Tick") : NodeState.Running;
        }

        protected override void Exit(TestAgent context)
        {
            context.Events.Add("Exit");
        }
    }

    private sealed class ThrowingNodeWithExit : BehaviourNode<TestAgent>
    {
        protected override NodeState Tick(TestAgent context, float deltaTime)
        {
            throw new InvalidOperationException("Tick");
        }

        protected override void Exit(TestAgent context)
        {
            context.Events.Add("Exit");
        }
    }

    private sealed class ThrowingTwiceNode : BehaviourNode<TestAgent>
    {
        private bool _hasTicked;
        private bool _hasExited;

        protected override NodeState Tick(TestAgent context, float deltaTime)
        {
            context.Events.Add("Tick");

            if (!_hasTicked)
            {
                _hasTicked = true;
                throw new InvalidOperationException("Tick");
            }

            return NodeState.Running;
        }

        protected override void Abort(TestAgent context)
        {
            context.Events.Add("Abort");
        }

        protected override void Exit(TestAgent context)
        {
            context.Events.Add("Exit");

            if (!_hasExited)
            {
                _hasExited = true;
                throw new InvalidOperationException("Exit");
            }
        }
    }

    private sealed class StateReadingNode : BehaviourNode<TestAgent>
    {
        private NodeState _stateInTick;

        public NodeState StateInTick => _stateInTick;

        protected override NodeState Tick(TestAgent context, float deltaTime)
        {
            _stateInTick = State;
            return NodeState.Success;
        }
    }

    private sealed class CatchingDecorator : Decorator<TestAgent>
    {
        protected override NodeState Tick(TestAgent context, float deltaTime)
        {
            try
            {
                return TickChild(deltaTime);
            }
            catch (InvalidOperationException)
            {
                context.Events.Add("caught");
                return NodeState.Failure;
            }
        }
    }

    private abstract class HookedNode : BehaviourNode<TestAgent>
    {
        protected override void Enter(TestAgent context)
        {
            context.Events.Add("Enter");
        }

        protected override void Abort(TestAgent context)
        {
            context.Events.Add("Abort");
        }

        protected override void Exit(TestAgent context)
        {
            context.Events.Add("Exit");
        }
    }

    private sealed class InheritingNode : HookedNode
    {
        protected override NodeState Tick(TestAgent context, float deltaTime)
        {
            return NodeState.Running;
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
