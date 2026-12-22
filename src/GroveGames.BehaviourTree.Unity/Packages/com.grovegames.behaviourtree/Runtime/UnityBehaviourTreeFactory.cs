using System;
using UnityEngine;

namespace GroveGames.BehaviourTree.Unity
{
    public static class UnityBehaviourTreeFactory
    {
        private static BehaviourTreeTracer s_tracer = new();

        public static BehaviourTreeTracer Tracer => s_tracer;

        public static IBehaviourTreeFactory Create(IBehaviourTreeSettings settings, IServiceProvider? services = null)
        {
            if (settings == null)
            {
                Debug.LogError("Behaviour tree settings cannot be null. Using the project's settings.");
                settings = UnityBehaviourTreeSettings.GetOrCreate();
            }

            return new BehaviourTreeFactory(services, settings.IsTracingEnabled ? s_tracer : null);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ReplaceTracer()
        {
            s_tracer = new BehaviourTreeTracer();
        }
    }
}
