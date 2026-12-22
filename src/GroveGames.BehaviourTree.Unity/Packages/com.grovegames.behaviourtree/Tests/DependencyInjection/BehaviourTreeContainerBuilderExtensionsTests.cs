using System;
using GroveGames.BehaviourTree.Nodes;
using GroveGames.DependencyInjection;
#if GROVEGAMES_DEVELOPERTOOLS
using GroveGames.DeveloperTools.Unity;
#endif
using NUnit.Framework;

namespace GroveGames.BehaviourTree.Unity.DependencyInjection.Tests
{
    public sealed class BehaviourTreeContainerBuilderExtensionsTests
    {
        [Test]
        public void AddBehaviourTrees_NodeNeedsAService_GetsItFromTheContainer()
        {
            var service = new TestService();
            using var container = Build(false, builder => builder.AddSingleton(service));
            var agent = new TestAgent();

            var tree = container.Resolve<IBehaviourTreeFactory>().Create<TestTree, TestAgent>(agent);
            tree.Start();
            tree.Tick(1f);

            Assert.AreSame(service, agent.Service);
        }

        [Test]
        public void AddBehaviourTrees_ChildContainer_SeesTheServicesOfBoth()
        {
            var service = new TestService();
            var builder = new ContainerBuilder();
            builder.AddSingleton(service);
            using var parent = builder.Build();
            using var child = parent.CreateChild(childBuilder => childBuilder.AddBehaviourTrees(new TestSettings(false)));
            var agent = new TestAgent();

            var tree = child.Resolve<IBehaviourTreeFactory>().Create<TestTree, TestAgent>(agent);
            tree.Start();
            tree.Tick(1f);

            Assert.AreSame(service, agent.Service);
        }

        [Test]
        public void AddBehaviourTrees_ServiceIsNotRegistered_Throws()
        {
            using var container = Build(false, _ => { });
            var factory = container.Resolve<IBehaviourTreeFactory>();

            Assert.Throws<InvalidOperationException>(() => factory.Create<TestTree, TestAgent>(new TestAgent()));
        }

        [TestCase(true, 1)]
        [TestCase(false, 0)]
        public void AddBehaviourTrees_TracingSetting_DecidesWhetherRunningTreesAreListed(bool isTracingEnabled, int expectedCount)
        {
            using var container = Build(isTracingEnabled, builder => builder.AddSingleton(new TestService()));
            var tree = container.Resolve<IBehaviourTreeFactory>().Create<TestTree, TestAgent>(new TestAgent());

            tree.Start();
            var count = UnityBehaviourTreeFactory.Tracer.Trees.Count;
            tree.Stop();

            Assert.AreEqual(expectedCount, count);
            Assert.AreEqual(0, UnityBehaviourTreeFactory.Tracer.Trees.Count);
        }

        private static IContainer Build(bool isTracingEnabled, Action<IContainerBuilder> configure)
        {
            var builder = new ContainerBuilder();
#if GROVEGAMES_DEVELOPERTOOLS
            builder.AddDeveloperTools();
#endif
            configure(builder);
            builder.AddBehaviourTrees(new TestSettings(isTracingEnabled));
            return builder.Build();
        }

        private sealed class TestSettings : IBehaviourTreeSettings
        {
            private readonly bool _isTracingEnabled;

            public bool IsTracingEnabled => _isTracingEnabled;

            public TestSettings(bool isTracingEnabled)
            {
                _isTracingEnabled = isTracingEnabled;
            }
        }

        private sealed class TestService
        {
        }

        private sealed class TestAgent
        {
            private TestService? _service;

            public TestService? Service => _service;

            public void SetService(TestService service)
            {
                _service = service;
            }
        }

        private sealed class TestNode : BehaviourNode<TestAgent>
        {
            private readonly TestService _service;

            public TestNode(TestService service)
            {
                _service = service;
            }

            protected override NodeState Tick(TestAgent context, float deltaTime)
            {
                context.SetService(_service);
                return NodeState.Success;
            }
        }

        private sealed class TestTree : BehaviourTree<TestAgent>
        {
            protected override BehaviourNode Build(NodeBuilder<TestAgent> nodes)
            {
                return nodes.Add(new TestNode(nodes.GetService<TestService>()));
            }
        }
    }
}
