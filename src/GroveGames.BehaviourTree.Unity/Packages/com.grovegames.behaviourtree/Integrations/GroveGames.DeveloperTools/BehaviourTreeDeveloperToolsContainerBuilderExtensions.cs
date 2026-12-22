using GroveGames.DependencyInjection;
using GroveGames.DeveloperTools.Unity;

namespace GroveGames.BehaviourTree.Unity
{
    public static class BehaviourTreeDeveloperToolsContainerBuilderExtensions
    {
        public static IContainerBuilder AddBehaviourTreesPage(this IContainerBuilder builder)
        {
            return builder.AddDeveloperToolsPage<BehaviourTreesPage>();
        }
    }
}
