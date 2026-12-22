using GroveGames.BehaviourTree.Nodes;
using GroveGames.BehaviourTree.Nodes.Composites;
using GroveGames.BehaviourTree.Nodes.Decorators;

namespace GroveGames.BehaviourTree.Tests;

public sealed class NodeBuilderTests
{
    [Fact]
    public void Build_NestedNodes_KeepTheirOrderAndNames()
    {
        var root = Build(static root => root.Selector("Decide", static decide => decide
            .Sequence("Attack", static attack => attack
                .Condition(static _ => true, "InRange")
                .Condition(static _ => true))
            .Cooldown(1f, static cooldown => cooldown.Condition(static _ => true), "Rest")));

        Assert.Equal("Decide", root.Name);
        Assert.Equal(2, root.ChildCount);
        Assert.Equal("Attack", root.GetChild(0).Name);
        Assert.Equal("InRange", root.GetChild(0).GetChild(0).Name);
        Assert.Equal("Condition", root.GetChild(0).GetChild(1).Name);
        Assert.Equal("Rest", root.GetChild(1).Name);
    }

    [Fact]
    public void Build_NoRoot_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => Build(static _ => { }));
    }

    [Fact]
    public void Build_TwoRoots_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => Build(static root => root.Condition(static _ => true).Condition(static _ => true)));
    }

    [Fact]
    public void Build_DecoratorWithTwoChildren_NamesTheDecorator()
    {
        var exception = Assert.Throws<InvalidOperationException>(() => Build(static root => root.Inverter(static inverter => inverter
            .Condition(static _ => true)
            .Condition(static _ => true))));

        Assert.StartsWith("Inverter", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Add_SameNodeTwice_Throws()
    {
        var node = new TestNode();

        Assert.Throws<InvalidOperationException>(() => Build(root => root.Sequence(sequence => sequence.Add(node).Add(node))));
    }

    [Fact]
    public void Add_DecoratorWithoutChildren_Throws()
    {
        Assert.Throws<ArgumentException>(() => Build(static root => root.Add(new TestDecorator())));
    }

    [Fact]
    public void Add_CompositeWithoutChildren_Throws()
    {
        Assert.Throws<ArgumentException>(() => Build(static root => root.Add(new TestComposite())));
    }

    private static INode Build(Action<NodeBuilder<TestAgent>> build)
    {
        return new BehaviourTreeFactory().Create<TestTree, TestAgent>(new TestAgent(build)).Root;
    }

    private sealed class TestAgent
    {
        private readonly Action<NodeBuilder<TestAgent>> _build;

        public TestAgent(Action<NodeBuilder<TestAgent>> build)
        {
            _build = build;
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
        protected override NodeState Tick(TestAgent context, float deltaTime)
        {
            return NodeState.Success;
        }
    }

    private sealed class TestDecorator : Decorator<TestAgent>
    {
        protected override NodeState Tick(TestAgent context, float deltaTime)
        {
            return TickChild(context, deltaTime);
        }
    }

    private sealed class TestComposite : Composite<TestAgent>
    {
        protected override NodeState Tick(TestAgent context, float deltaTime)
        {
            return NodeState.Success;
        }
    }
}
