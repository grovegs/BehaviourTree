using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build.Profile;
using UnityEngine;

namespace GroveGames.BehaviourTree.Unity.Editor
{
    internal static class BehaviourTreeSettingsAsset
    {
        public const string AssetPath = "Assets/Settings/GroveGames/BehaviourTreeSettings.asset";

        public static UnityBehaviourTreeSettings GetOrCreate()
        {
            if (!EditorBuildSettings.TryGetConfigObject(UnityBehaviourTreeSettings.ConfigName, out UnityBehaviourTreeSettings settings) || settings == null)
            {
                settings = LoadOrCreate();
                EditorBuildSettings.AddConfigObject(UnityBehaviourTreeSettings.ConfigName, settings, true);
            }

            Preload(settings);
            return settings;
        }

        public static UnityBehaviourTreeSettings? GetOverride(BuildProfile profile)
        {
            return profile.GetComponent<UnityBehaviourTreeSettings>();
        }

        public static UnityBehaviourTreeSettings AddOverride(BuildProfile profile)
        {
            var settings = profile.CreateComponent<UnityBehaviourTreeSettings>();
            EditorUtility.CopySerialized(GetOrCreate(), settings);
            settings.name = nameof(UnityBehaviourTreeSettings);
            EditorUtility.SetDirty(settings);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssetIfDirty(profile);
            return settings;
        }

        public static void RemoveOverride(BuildProfile profile)
        {
            profile.RemoveComponent<UnityBehaviourTreeSettings>();
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssetIfDirty(profile);
        }

        private static UnityBehaviourTreeSettings LoadOrCreate()
        {
            CreateFolder();

            var settings = AssetDatabase.LoadAssetAtPath<UnityBehaviourTreeSettings>(AssetPath);

            if (settings != null)
            {
                return settings;
            }

            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<UnityBehaviourTreeSettings>(), AssetPath);
            AssetDatabase.SaveAssets();
            return AssetDatabase.LoadAssetAtPath<UnityBehaviourTreeSettings>(AssetPath);
        }

        public static void Preload(UnityBehaviourTreeSettings settings)
        {
            var preloaded = PlayerSettings.GetPreloadedAssets();
            var assets = new List<Object>(preloaded.Length + 1);
            var isPreloaded = false;

            for (var i = 0; i < preloaded.Length; i++)
            {
                var asset = preloaded[i];

                if (asset is UnityBehaviourTreeSettings && asset != settings)
                {
                    continue;
                }

                isPreloaded |= asset == settings;
                assets.Add(asset);
            }

            if (!isPreloaded)
            {
                assets.Add(settings);
            }

            if (isPreloaded && assets.Count == preloaded.Length)
            {
                return;
            }

            PlayerSettings.SetPreloadedAssets(assets.ToArray());
        }

        private static void CreateFolder()
        {
            var current = "Assets";

            foreach (var part in AssetPath.Substring("Assets/".Length).Split('/'))
            {
                if (part.EndsWith(".asset", System.StringComparison.Ordinal))
                {
                    return;
                }

                var next = current + "/" + part;

                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, part);
                }

                current = next;
            }
        }
    }
}
