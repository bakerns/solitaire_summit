#if UNITY_IOS
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

namespace SolitaireSummit.Editor
{
    public static class SummitIosCapabilities
    {
        [PostProcessBuild(999)]
        public static void AddSignInWithApple(BuildTarget target, string pathToBuiltProject)
        {
            if (target != BuildTarget.iOS)
            {
                return;
            }

            var projectPath = PBXProject.GetPBXProjectPath(pathToBuiltProject);
            var project = new PBXProject();
            project.ReadFromFile(projectPath);
            var mainGuid = project.GetUnityMainTargetGuid();
            var capabilities = new ProjectCapabilityManager(
                projectPath,
                "SolitaireSummit.entitlements",
                "Unity-iPhone",
                mainGuid);
            capabilities.AddSignInWithApple();
            capabilities.WriteToFile();
        }
    }
}
#endif
