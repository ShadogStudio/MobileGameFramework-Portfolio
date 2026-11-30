#if UNITY_IOS
using System.IO;
using MobileGameFramework.Services;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;
using UnityEngine;

namespace MobileGameFramework.Editor
{
    public static class AccountIOSBuild
    {
        [PostProcessBuild(110)]
        public static void Configure(BuildTarget target, string path)
        {
            if (target != BuildTarget.iOS) return;
            var projectPath = PBXProject.GetPBXProjectPath(path);
            var project = new PBXProject();
            project.ReadFromFile(projectPath);
            project.AddFrameworkToProject(project.GetUnityFrameworkTargetGuid(), "AuthenticationServices.framework", false);
            project.AddFrameworkToProject(project.GetUnityFrameworkTargetGuid(), "Security.framework", false);
            project.WriteToFile(projectPath);
            var config = Resources.Load<AccountSettings>("AccountSettings");
            if (config == null || !config.appleConfigured) return;
            var targetGuid = project.GetUnityMainTargetGuid();
            string entitlements = project.GetBuildPropertyForAnyConfig(targetGuid, "CODE_SIGN_ENTITLEMENTS");
            if (string.IsNullOrEmpty(entitlements)) entitlements = "MobileGameFramework.entitlements";
            var capabilities = new ProjectCapabilityManager(projectPath, entitlements, null, targetGuid);
            capabilities.AddSignInWithApple();
            capabilities.WriteToFile();
        }
    }
}
#endif
