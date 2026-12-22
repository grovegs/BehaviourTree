using GroveGames.BehaviourTree.Nodes;

namespace GroveGames.BehaviourTree.Tests;

public sealed class BehaviourTreeFactoryTests
{
    [Fact]
    public void Create_Services_ReachTheNodes()
    {
        var service = new TestService();
        var factory = new BehaviourTreeFactory(new FakeServiceProvider(service));

        var tree = factory.Create<TestTree, TestAgent>(new TestAgent());

        Assert.Same(service, tree.Service);
    }

    [Fact]
    public void Create_MissingService_NamesTheService()
    {
        var factory = new BehaviourTreeFactory();

        var exception = Assert.Throws<InvalidOperationException>(() => factory.Create<TestTree, TestAgent>(new TestAgent()));

        Assert.Contains(nameof(TestService), exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Create_Tracer_HoldsTheTreeWhileItRuns()
    {
        var tracer = new BehaviourTreeTracer();
        var factory = new BehaviourTreeFactory(new FakeServiceProvider(new TestService()), tracer);
        var tree = factory.Create<TestTree, TestAgent>(new TestAgent());
        var countBeforeStart = tracer.Trees.Count;

        tree.Start();
        tree.Start();
        var runningTrees = tracer.Trees.ToArray();
        tree.Stop();

        Assert.Equal(0, countBeforeStart);
        Assert.Equal([tree], runningTrees);
        Assert.Empty(tracer.Trees);
    }

    private sealed class TestAgent
    {
    }

    private sealed class TestService
    {
    }

    private sealed class FakeServiceProvider : IServiceProvider
    {
        private readonly object _service;

        public FakeServiceProvider(object service)
        {
            _service = service;
        }

        public object? GetService(Type serviceType)
        {
            return serviceType.IsInstanceOfType(_service) ? _service : null;
        }
    }

    private sealed class TestTree : BehaviourTree<TestAgent>
    {
        private TestService? _service;

        public TestService? Service => _service;

        protected override BehaviourNode Build(NodeBuilder<TestAgent> nodes)
        {
            _service = nodes.GetService<TestService>();
            return nodes.Condition(static _ => true);
        }
    }
}
