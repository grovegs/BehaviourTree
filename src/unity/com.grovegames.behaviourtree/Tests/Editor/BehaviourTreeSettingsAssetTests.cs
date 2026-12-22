using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build.Profile;
using UnityEngine;

namespace GroveGames.BehaviourTree.Unity.Editor.Tests
{
    public sealed class BehaviourTreeSettingsAssetTests
    {
        private BuildProfile _profile = null!;

        [SetUp]
        public void SetUp()
        {
            _profile = BuildProfile.CreateBuildProfile(BuildProfile.GetInstalledPlatformModules()[0].platformGuid, "BehaviourTreeSettingsAssetTests", null);
        }

        [TearDown]
        public void TearDown()
        {
            AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(_profile));
            BehaviourTreeSettingsAsset.GetOrCreate();
        }

        [Test]
        public void GetOrCreate_SettingsAsset_IsReturnedAtRuntime()
        {
            var asset = BehaviourTreeSettingsAsset.GetOrCreate();

            var settings = UnityBehaviourTreeSettings.GetOrCreate();

            Assert.AreSame(asset, settings);
        }

        [Test]
        public void GetOrCreate_SettingsAsset_IsPreloaded()
        {
            var asset = BehaviourTreeSettingsAsset.GetOrCreate();

            var preloaded = PlayerSettings.GetPreloadedAssets();

            Assert.Contains(asset, preloaded);
        }

        [Test]
        public void IsTracingEnabled_NewSettings_IsFalse()
        {
            var settings = ScriptableObject.CreateInstance<UnityBehaviourTreeSettings>();

            Assert.IsFalse(settings.IsTracingEnabled);

            Object.DestroyImmediate(settings);
        }

        [Test]
        public void GetOverride_NewProfile_ReturnsNull()
        {
            Assert.IsTrue(BehaviourTreeSettingsAsset.GetOverride(_profile) == null);
        }

        [Test]
        public void AddOverride_Profile_StoresACopyOfTheSettingsInTheProfile()
        {
            var settings = BehaviourTreeSettingsAsset.GetOrCreate();

            var profileSettings = BehaviourTreeSettingsAsset.AddOverride(_profile);

            Assert.AreNotSame(settings, profileSettings);
            Assert.AreSame(profileSettings, BehaviourTreeSettingsAsset.GetOverride(_profile));
            Assert.AreEqual(settings.IsTracingEnabled, profileSettings.IsTracingEnabled);
            Assert.AreEqual(AssetDatabase.GetAssetPath(_profile), AssetDatabase.GetAssetPath(profileSettings));
        }

        [Test]
        public void RemoveOverride_ProfileWithOverride_LeavesNone()
        {
            BehaviourTreeSettingsAsset.AddOverride(_profile);

            BehaviourTreeSettingsAsset.RemoveOverride(_profile);

            Assert.IsTrue(BehaviourTreeSettingsAsset.GetOverride(_profile) == null);
        }

        [Test]
        public void Preload_Override_ReplacesTheSettingsUntilGetOrCreate()
        {
            var settings = BehaviourTreeSettingsAsset.GetOrCreate();
            var profileSettings = BehaviourTreeSettingsAsset.AddOverride(_profile);

            BehaviourTreeSettingsAsset.Preload(profileSettings);
            var duringBuild = FindPreloaded();
            BehaviourTreeSettingsAsset.GetOrCreate();
            var afterBuild = FindPreloaded();

            Assert.AreSame(profileSettings, duringBuild);
            Assert.AreSame(settings, afterBuild);
        }

        private static UnityBehaviourTreeSettings? FindPreloaded()
        {
            UnityBehaviourTreeSettings? found = null;
            var count = 0;

            foreach (var asset in PlayerSettings.GetPreloadedAssets())
            {
                if (asset is UnityBehaviourTreeSettings settings)
                {
                    found = settings;
                    count++;
                }
            }

            Assert.AreEqual(1, count);
            return found;
        }
    }
}
