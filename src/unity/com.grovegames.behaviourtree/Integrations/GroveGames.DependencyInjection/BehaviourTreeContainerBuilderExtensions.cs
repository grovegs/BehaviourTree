using GroveGames.DependencyInjection;

namespace GroveGames.BehaviourTree.Unity
{
    public static class BehaviourTreeContainerBuilderExtensions
    {
        public static IContainerBuilder AddBehaviourTrees(this IContainerBuilder builder)
        {
            return builder.AddBehaviourTrees(UnityBehaviourTreeSettings.GetOrCreate());
        }

        public static IContainerBuilder AddBehaviourTrees(this IContainerBuilder builder, IBehaviourTreeSettings settings)
        {
            builder.AddSingleton<IBehaviourTreeSettings>(settings);
            builder.AddSingleton<IBehaviourTreeFactory>(resolver => UnityBehaviourTreeFactory.Create(settings, new ObjectResolverServiceProvider(resolver)));
#if GROVEGAMES_DEVELOPERTOOLS
            builder.AddBehaviourTreesPage();
#endif
            return builder;
        }
    }
}
