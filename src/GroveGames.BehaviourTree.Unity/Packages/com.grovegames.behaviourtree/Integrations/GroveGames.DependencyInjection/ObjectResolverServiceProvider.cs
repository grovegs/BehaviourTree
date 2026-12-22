using System;
using GroveGames.DependencyInjection;

namespace GroveGames.BehaviourTree.Unity
{
    internal sealed class ObjectResolverServiceProvider : IServiceProvider
    {
        private readonly IObjectResolver _resolver;

        public ObjectResolverServiceProvider(IObjectResolver resolver)
        {
            _resolver = resolver;
        }

        public object? GetService(Type serviceType)
        {
            return _resolver.TryResolve(serviceType, out var service) ? service : null;
        }
    }
}
