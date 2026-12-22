using UnityEditor.Build;
using UnityEditor.Build.Profile;
using UnityEditor.Build.Reporting;

namespace GroveGames.BehaviourTree.Unity.Editor
{
    internal sealed class BehaviourTreeSettingsBuildProcessor : IPreprocessBuildWithReport, IPostprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            BehaviourTreeSettingsAsset.GetOrCreate();
            var profileSettings = BuildProfile.GetActiveComponent<UnityBehaviourTreeSettings>();

            if (profileSettings != null)
            {
                BehaviourTreeSettingsAsset.Preload(profileSettings);
            }
        }

        public void OnPostprocessBuild(BuildReport report)
        {
            BehaviourTreeSettingsAsset.GetOrCreate();
        }
    }
}
