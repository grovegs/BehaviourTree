using GroveGames.BehaviourTree.Nodes;

namespace GroveGames.BehaviourTree.Tests.Nodes.Composites;

public sealed class PrioritySelectorNodeTests
{
    [Fact]
    public void Tick_HigherConditionTurnsTrue_AbortsTheRunningBranchBeforeStartingTheHigherOne()
    {
        var agent = new TestAgent(static root => root.PrioritySelector(static selector => selector
            .Conditional(static agent => agent.IsReady, static attack => attack.Add(new TestNode("attack", NodeState.Running)))
            .Add(new TestNode("patrol", NodeState.Running))));
        var tree = Start(agent);
        tree.Tick(1f);
        agent.SetReady(true);

        tree.Tick(1f);

        Assert.Equal(["patrol.Enter", "patrol.Tick", "patrol.Abort", "patrol.Exit", "attack.Enter", "attack.Tick"], agent.Events);
    }

    [Fact]
    public void Tick_HigherConditionStaysFalse_ContinuesTheRunningBranch()
    {
        var agent = new TestAgent(static root => root.PrioritySelector(static selector => selector
            .Conditional(static agent => agent.IsReady, static attack => attack.Add(new TestNode("attack", NodeState.Running)))
            .Add(new TestNode("patrol", NodeState.Running))));
        var tree = Start(agent);

        tree.Tick(1f);
        tree.Tick(1f);

        Assert.Equal(["patrol.Enter", "patrol.Tick", "patrol.Tick"], agent.Events);
    }

    [Fact]
    public void Tick_LowerConditionIsTrue_DoesNotInterruptTheHigherBranch()
    {
        var agent = new TestAgent(static root => root.PrioritySelector(static selector => selector
            .Add(new TestNode("attack", NodeState.Running))
            .Conditional(static agent => agent.IsReady, static patrol => patrol.Add(new TestNode("patrol", NodeState.Running)))));
        var tree = Start(agent);
        agent.SetReady(true);

        tree.Tick(1f);
        tree.Tick(1f);

        Assert.Equal(["attack.Enter", "attack.Tick", "attack.Tick"], agent.Events);
    }

    [Fact]
    public void Tick_HigherConditionTurnsFalse_FallsBackToTheLowerBranch()
    {
        var agent = new TestAgent(static root => root.PrioritySelector(static selector => selector
            .Conditional(static agent => agent.IsReady, static attack => attack.Add(new TestNode("attack", NodeState.Running)))
            .Add(new TestNode("patrol", NodeState.Running))));
        agent.SetReady(true);
        var tree = Start(agent);
        tree.Tick(1f);
        agent.SetReady(false);

        tree.Tick(1f);

        Assert.Equal(["attack.Enter", "attack.Tick", "attack.Abort", "attack.Exit", "patrol.Enter", "patrol.Tick"], agent.Events);
    }

    [Fact]
    public void Tick_HigherBranchHasNoCondition_DoesNotInterrupt()
    {
        var agent = new TestAgent(static root => root.PrioritySelector(static selector => selector
            .Add(new TestNode("first", NodeState.Failure))
            .Add(new TestNode("second", NodeState.Running))));
        var tree = Start(agent);

        tree.Tick(1f);
        tree.Tick(1f);

        Assert.Equal(["first.Enter", "first.Tick", "first.Exit", "second.Enter", "second.Tick", "second.Tick"], agent.Events);
    }

    [Fact]
    public void Tick_HigherSequenceBeginsWithConditions_InterruptsWhenAllAreTrue()
    {
        var agent = new TestAgent(static root => root.PrioritySelector(static selector => selector
            .Sequence(static attack => attack
                .Condition(static _ => true)
                .Condition(static agent => agent.IsReady)
                .Add(new TestNode("attack", NodeState.Running)))
            .Add(new TestNode("patrol", NodeState.Running))));
        var tree = Start(agent);
        tree.Tick(1f);
        tree.Tick(1f);
        agent.SetReady(true);

        tree.Tick(1f);

        Assert.Equal(["patrol.Enter", "patrol.Tick", "patrol.Tick", "patrol.Abort", "patrol.Exit", "attack.Enter", "attack.Tick"], agent.Events);
    }

    [Fact]
    public void Tick_HigherBranchIsOnCooldown_DoesNotInterruptUntilItIsReady()
    {
        var agent = new TestAgent(static root => root.PrioritySelector(static selector => selector
            .Conditional(static agent => agent.IsReady, static attack => attack.Cooldown(2f, static cooldown => cooldown.Add(new TestNode("attack", NodeState.Failure))))
            .Add(new TestNode("patrol", NodeState.Running))));
        agent.SetReady(true);
        var tree = Start(agent);
        tree.Tick(1f);
        agent.Events.Clear();

        tree.Tick(1f);
        var eventsOnCooldown = agent.Events.ToArray();
        agent.Events.Clear();
        tree.Tick(1f);

        Assert.Equal(["patrol.Tick"], eventsOnCooldown);
        Assert.Equal(["patrol.Abort", "patrol.Exit", "attack.Enter", "attack.Tick", "attack.Exit", "patrol.Enter", "patrol.Tick"], agent.Events);
    }

    [Fact]
    public void Tick_ConditionAfterANestedConditionIsFalse_DoesNotInterrupt()
    {
        var agent = new TestAgent(static root => root.PrioritySelector(static selector => selector
            .Sequence(static attack => attack
                .Selector(static any => any.Condition(static _ => false).Condition(static _ => true))
                .Inverter(static not => not.Condition(static agent => agent.IsReady))
                .Condition(static agent => agent.IsReady)
                .Add(new TestNode("attack", NodeState.Running)))
            .Add(new TestNode("patrol", NodeState.Running))));
        var tree = Start(agent);

        tree.Tick(1f);
        tree.Tick(1f);
        agent.SetReady(true);
        tree.Tick(1f);

        Assert.Equal(["patrol.Enter", "patrol.Tick", "patrol.Tick", "patrol.Tick"], agent.Events);
    }

    [Fact]
    public void Tick_HigherBranchHasAnInvertedCondition_InterruptsWhenItTurnsFalse()
    {
        var agent = new TestAgent(static root => root.PrioritySelector(static selector => selector
            .Sequence(static attack => attack
                .Inverter(static not => not.Condition(static agent => agent.IsReady))
                .Add(new TestNode("attack", NodeState.Running)))
            .Add(new TestNode("patrol", NodeState.Running))));
        agent.SetReady(true);
        var tree = Start(agent);
        tree.Tick(1f);
        agent.SetReady(false);

        tree.Tick(1f);

        Assert.Equal(["patrol.Enter", "patrol.Tick", "patrol.Abort", "patrol.Exit", "attack.Enter", "attack.Tick"], agent.Events);
    }

    [Fact]
    public void Tick_HigherBranchIsASelectorWithAReadyChild_Interrupts()
    {
        var agent = new TestAgent(static root => root.PrioritySelector(static selector => selector
            .Selector(static combat => combat
                .Conditional(static _ => false, static flee => flee.Add(new TestNode("flee", NodeState.Running)))
                .Conditional(static agent => agent.IsReady, static attack => attack.Add(new TestNode("attack", NodeState.Running))))
            .Add(new TestNode("patrol", NodeState.Running))));
        var tree = Start(agent);
        tree.Tick(1f);
        tree.Tick(1f);
        agent.SetReady(true);

        tree.Tick(1f);

        Assert.Equal(["patrol.Enter", "patrol.Tick", "patrol.Tick", "patrol.Abort", "patrol.Exit", "attack.Enter", "attack.Tick"], agent.Events);
    }

    [Fact]
    public void Tick_InsideASequence_StillInterrupts()
    {
        var agent = new TestAgent(static root => root.Sequence(static sequence => sequence.PrioritySelector(static selector => selector
            .Conditional(static agent => agent.IsReady, static attack => attack.Add(new TestNode("attack", NodeState.Success)))
            .Add(new TestNode("patrol", NodeState.Running)))));
        var tree = Start(agent);
        tree.Tick(1f);
        tree.Tick(1f);
        agent.SetReady(true);

        tree.Tick(1f);

        Assert.Equal(NodeState.Success, tree.Root.State);
        Assert.Equal(["patrol.Enter", "patrol.Tick", "patrol.Tick", "patrol.Abort", "patrol.Exit", "attack.Enter", "attack.Tick", "attack.Exit"], agent.Events);
    }

    [Fact]
    public void Tick_NoChildren_ReturnsFailure()
    {
        var tree = Start(new TestAgent(static root => root.PrioritySelector("empty", static _ => { })));

        tree.Tick(1f);

        Assert.Equal(NodeState.Failure, tree.Root.State);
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
        private bool _isReady;

        public List<string> Events => _events;
        public bool IsReady => _isReady;

        public TestAgent(Action<NodeBuilder<TestAgent>> build)
        {
            _build = build;
            _events = [];
            _isReady = false;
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
        private readonly string _label;
        private readonly NodeState _result;

        public TestNode(string label, NodeState result)
        {
            _label = label;
            _result = result;
        }

        protected override void Enter(TestAgent context)
        {
            context.Events.Add($"{_label}.Enter");
        }

        protected override NodeState Tick(TestAgent context, float deltaTime)
        {
            context.Events.Add($"{_label}.Tick");
            return _result;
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
}
