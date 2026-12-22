using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace GroveGames.BehaviourTree.Unity
{
    [NoAutoStaticsCleanup]
    public sealed class UnityBehaviourTreeSettings : ScriptableObject, IBehaviourTreeSettings
    {
        public const string ConfigName = "com.grovegames.behaviourtree.settings";

        private static UnityBehaviourTreeSettings? s_instance;

        [SerializeField] private bool _isTracingEnabled;

        public bool IsTracingEnabled => _isTracingEnabled;

        public static UnityBehaviourTreeSettings GetOrCreate()
        {
#if UNITY_EDITOR
            var profileSettings = UnityEditor.Build.Profile.BuildProfile.GetActiveComponent<UnityBehaviourTreeSettings>();

            if (profileSettings != null)
            {
                return profileSettings;
            }

            if (UnityEditor.EditorBuildSettings.TryGetConfigObject(ConfigName, out UnityBehaviourTreeSettings settings) && settings != null)
            {
                return settings;
            }
#else
            if (s_instance == null)
            {
                var preloaded = Resources.FindObjectsOfTypeAll<UnityBehaviourTreeSettings>();
                s_instance = preloaded.Length > 0 ? preloaded[0] : null;
            }
#endif
            if (s_instance == null)
            {
                s_instance = CreateInstance<UnityBehaviourTreeSettings>();
                s_instance.hideFlags = HideFlags.DontSave;
            }

            return s_instance;
        }
    }
}
