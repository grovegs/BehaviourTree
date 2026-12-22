#if GROVEGAMES_DEVELOPERTOOLS
using GroveGames.BehaviourTree.Nodes;
using NUnit.Framework;
using UnityEngine.UIElements;

namespace GroveGames.BehaviourTree.Unity.DependencyInjection.Tests
{
    public sealed class BehaviourTreePageTests
    {
        [Test]
        public void Refresh_TracingIsOff_SaysHowToTurnItOn()
        {
            var page = new BehaviourTreePage(new BehaviourTreeSettings(false));

            page.Refresh(true);

            StringAssert.Contains("Tracing Enabled", page.Root.Q<Label>().text);
        }

        [Test]
        public void Refresh_TreeIsRunning_ListsItsNodes()
        {
            var settings = new BehaviourTreeSettings(true);
            var page = new BehaviourTreePage(settings);
            var tree = UnityBehaviourTreeFactory.Create(settings).Create<TestTree, TestAgent>(new TestAgent());
            tree.Start();
            tree.Tick(1f);

            page.Refresh(true);
            var rowCount = page.Root.Q<ListView>().itemsSource.Count;
            tree.Stop();
            page.Refresh(true);

            Assert.AreEqual(3, rowCount);
            Assert.AreEqual(0, page.Root.Q<ListView>().itemsSource.Count);
        }

        private sealed class TestAgent
        {
        }

        private sealed class TestTree : BehaviourTree<TestAgent>
        {
            protected override BehaviourNode Build(NodeBuilder<TestAgent> nodes)
            {
                return nodes.Sequence(nodes.Condition(static _ => true), nodes.Condition(static _ => false));
            }
        }
    }
}
#endif
