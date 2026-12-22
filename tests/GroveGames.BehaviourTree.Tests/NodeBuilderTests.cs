using GroveGames.BehaviourTree.Nodes;
using GroveGames.BehaviourTree.Nodes.Composites;
using GroveGames.BehaviourTree.Nodes.Decorators;

namespace GroveGames.BehaviourTree.Tests;

public sealed class NodeBuilderTests
{
    [Fact]
    public void Build_NestedNodes_KeepTheirOrderAndNames()
    {
        var root = Build(static nodes => nodes.Selector("Decide",
            nodes.Sequence("Attack",
                nodes.Condition(static _ => true, "InRange"),
                nodes.Condition(static _ => true)),
            nodes.Cooldown(1f, nodes.Condition(static _ => true), "Rest")));

        Assert.Equal("Decide", root.Name);
        Assert.Equal(2, root.ChildCount);
        Assert.Equal("Attack", root.GetChild(0).Name);
        Assert.Equal("InRange", root.GetChild(0).GetChild(0).Name);
        Assert.Equal("Condition", root.GetChild(0).GetChild(1).Name);
        Assert.Equal("Rest", root.GetChild(1).Name);
    }

    [Fact]
    public void Build_ReturnsNull_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => Build(static _ => null!));
    }

    [Fact]
    public void Build_ReturnsANodeThatWasNotAdded_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => Build(static _ => new TestNode()));
    }

    [Fact]
    public void Build_NodeIsNotUnderTheRoot_NamesTheNode()
    {
        var exception = Assert.Throws<InvalidOperationException>(() => Build(static nodes =>
        {
            nodes.Condition(static _ => true, "Forgotten");
            return nodes.Condition(static _ => true);
        }));

        Assert.StartsWith("Forgotten", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_ReturnsAChild_NamesItsParent()
    {
        var exception = Assert.Throws<InvalidOperationException>(() => Build(static nodes =>
        {
            var child = nodes.Condition(static _ => true);
            nodes.Invert(child);
            return child;
        }));

        Assert.StartsWith("Invert", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_NodeInTwoPlaces_NamesTheNode()
    {
        var exception = Assert.Throws<InvalidOperationException>(() => Build(static nodes =>
        {
            var shared = nodes.Condition(static _ => true, "Shared");
            return nodes.Selector(nodes.Invert(shared), shared);
        }));

        Assert.StartsWith("Shared", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_ChildWasNotAdded_NamesItsType()
    {
        var exception = Assert.Throws<InvalidOperationException>(() => Build(static nodes => nodes.Sequence(new TestNode())));

        Assert.StartsWith(nameof(TestNode), exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_ChildOfAnotherTree_Throws()
    {
        BehaviourNode? other = null;
        Build(nodes => other = nodes.Condition(static _ => true, "Other"));

        var exception = Assert.Throws<InvalidOperationException>(() => Build(nodes => nodes.Invert(other!)));

        Assert.StartsWith("Other", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_NullChild_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => Build(static nodes => nodes.Invert(null!)));
        Assert.Throws<ArgumentNullException>(() => Build(static nodes => nodes.Sequence(nodes.Condition(static _ => true), null!)));
    }

    [Fact]
    public void Build_ChildrenArrayChangesLater_KeepsTheTree()
    {
        var children = new BehaviourNode[1];

        var root = Build(nodes =>
        {
            children[0] = nodes.Condition(static _ => true, "First");
            return nodes.Sequence(children);
        });
        children[0] = null!;

        Assert.Equal("First", root.GetChild(0).Name);
    }

    [Fact]
    public void Add_SameNodeTwice_Throws()
    {
        var node = new TestNode();

        Assert.Throws<InvalidOperationException>(() => Build(nodes => nodes.Sequence(nodes.Add(node), nodes.Add(node))));
    }

    [Fact]
    public void Add_CustomParents_KeepTheirChildrenAndNames()
    {
        var root = Build(static nodes => nodes.Add(new TestComposite(), "Group",
            nodes.Add(new TestDecorator(), nodes.Add(new TestNode()), "Wrapper"),
            nodes.Add(new TestComposite(), nodes.Add(new TestNode(), "Leaf"))));

        Assert.Equal("Group", root.Name);
        Assert.Equal("Wrapper", root.GetChild(0).Name);
        Assert.Equal("TestComposite", root.GetChild(1).Name);
        Assert.Equal("Leaf", root.GetChild(1).GetChild(0).Name);
    }

    [Fact]
    public void Add_DecoratorWithoutAChild_Throws()
    {
        Assert.Throws<ArgumentException>(() => Build(static nodes => nodes.Add(new TestDecorator())));
    }

    [Fact]
    public void Add_NodeIsItsOwnChild_Throws()
    {
        var composite = new TestComposite();
        var decorator = new TestDecorator();

        Assert.Throws<InvalidOperationException>(() => Build(nodes => nodes.Add(composite, composite)));
        Assert.Throws<InvalidOperationException>(() => Build(nodes => nodes.Add(decorator, decorator)));
    }

    [Fact]
    public void Add_CompositeWithoutChildren_Throws()
    {
        Assert.Throws<ArgumentException>(() => Build(static nodes => nodes.Add(new TestComposite())));
        Assert.Throws<ArgumentException>(() => Build(static nodes => nodes.Add(new TestComposite(), "Group")));
    }

    [Fact]
    public void Add_CompositeAsALeaf_Throws()
    {
        BehaviourNode<TestAgent> composite = new TestComposite();

        Assert.Throws<ArgumentException>(() => Build(nodes => nodes.Add(composite)));
    }

    private static INode Build(Func<NodeBuilder<TestAgent>, BehaviourNode> build)
    {
        return new BehaviourTreeFactory().Create<TestTree, TestAgent>(new TestAgent(build)).Root;
    }

    private sealed class TestAgent
    {
        private readonly Func<NodeBuilder<TestAgent>, BehaviourNode> _build;

        public TestAgent(Func<NodeBuilder<TestAgent>, BehaviourNode> build)
        {
            _build = build;
        }

        public BehaviourNode BuildNodes(NodeBuilder<TestAgent> nodes)
        {
            return _build(nodes);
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
        protected override NodeState Tick(TestAgent context, float deltaTime)
        {
            return NodeState.Success;
        }
    }

    private sealed class TestDecorator : Decorator<TestAgent>
    {
        protected override NodeState Tick(TestAgent context, float deltaTime)
        {
            return TickChild(deltaTime);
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
