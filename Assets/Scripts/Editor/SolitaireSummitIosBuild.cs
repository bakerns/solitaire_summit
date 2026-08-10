using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;

#if UNITY_IOS
using UnityEditor.iOS.Xcode;
#endif

namespace SolitaireSummit.Editor
{
    public static class SolitaireSummitIosBuild
    {
        private const string DefaultBuildPath = "/Users/nicholasbaker/Unity-SolitaireSummit-Builds";
        private const string DefaultBundleIdentifier = "com.nicholasbaker.solitaire_summit";
        private const string DefaultTeamId = "AT55TS42Y8";

        public static void BuildIosForDevice()
        {
            var buildPath = Environment.GetEnvironmentVariable("SOLITAIRE_SUMMIT_IOS_BUILD_PATH");
            if (string.IsNullOrWhiteSpace(buildPath))
            {
                buildPath = DefaultBuildPath;
            }

            var bundleIdentifier = Environment.GetEnvironmentVariable("SOLITAIRE_SUMMIT_IOS_BUNDLE_ID");
            if (string.IsNullOrWhiteSpace(bundleIdentifier))
            {
                bundleIdentifier = DefaultBundleIdentifier;
            }

            var teamId = Environment.GetEnvironmentVariable("SOLITAIRE_SUMMIT_IOS_TEAM_ID");
            if (string.IsNullOrWhiteSpace(teamId))
            {
                teamId = DefaultTeamId;
            }

            Directory.CreateDirectory(buildPath);
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.iOS, BuildTarget.iOS);
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.iOS, bundleIdentifier);
            PlayerSettings.productName = "SolitaireSummit";

            var scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();

            if (scenes.Length == 0)
            {
                throw new InvalidOperationException("No enabled scenes found in EditorBuildSettings.");
            }

            var developmentBuild = IsTruthy(Environment.GetEnvironmentVariable("SOLITAIRE_SUMMIT_IOS_DEVELOPMENT_BUILD"));
            var options = developmentBuild
                ? BuildOptions.Development | BuildOptions.AllowDebugging
                : BuildOptions.None;
            var report = BuildPipeline.BuildPlayer(scenes, buildPath, BuildTarget.iOS, options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException("iOS export failed: " + report.summary.result);
            }

            ApplyXcodeSigning(buildPath, bundleIdentifier, teamId);
        }

        private static bool IsTruthy(string value)
        {
            return value == "1" ||
                   string.Equals(value, "true", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(value, "yes", StringComparison.OrdinalIgnoreCase);
        }

        private static void ApplyXcodeSigning(string buildPath, string bundleIdentifier, string teamId)
        {
#if UNITY_IOS
            var projectPath = PBXProject.GetPBXProjectPath(buildPath);
            if (!File.Exists(projectPath))
            {
                throw new FileNotFoundException("Could not find exported Xcode project.", projectPath);
            }

            var project = new PBXProject();
            project.ReadFromFile(projectPath);

            var mainTarget = project.GetUnityMainTargetGuid();
            var frameworkTarget = project.GetUnityFrameworkTargetGuid();
            ApplyAutomaticSigning(project, mainTarget, bundleIdentifier, teamId);
            ApplyAutomaticSigning(project, frameworkTarget, "com.unity3d.framework", teamId);

            project.WriteToFile(projectPath);
#endif
        }

#if UNITY_IOS
        private static void ApplyAutomaticSigning(PBXProject project, string targetGuid, string bundleIdentifier, string teamId)
        {
            if (string.IsNullOrWhiteSpace(targetGuid))
            {
                return;
            }

            project.SetBuildProperty(targetGuid, "CODE_SIGN_STYLE", "Automatic");
            project.SetBuildProperty(targetGuid, "DEVELOPMENT_TEAM", teamId);
            project.SetBuildProperty(targetGuid, "PRODUCT_BUNDLE_IDENTIFIER", bundleIdentifier);
        }
#endif
    }
}
