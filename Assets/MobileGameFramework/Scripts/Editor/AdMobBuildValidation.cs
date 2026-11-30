using System;
using MobileGameFramework.Services;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MobileGameFramework.Editor
{
    public sealed class AdMobBuildValidation : IPreprocessBuildWithReport
    {
        public int callbackOrder => -100;
        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.Android && report.summary.platform != BuildTarget.iOS) return;
            var config = Resources.Load<AdMobSettings>("AdMobSettings");
            if (config == null || !config.enableAds) return;
            // Always resolve the effective app IDs before the SDK's native manifest/plist processing.
            // Real account IDs stay in our settings when demo mode is selected.
            AdMobSettingsEditor.SyncSdk(config);
            bool development = (report.summary.options & BuildOptions.Development) != 0;
            if (config.useTestAds && !development)
                throw new BuildFailedException("AdMob 테스트 모드입니다. Development Build로 테스트하거나 실제 앱/광고 단위 ID를 설정하세요.");
            if (config.useTestAds) return;
            string id = report.summary.platform == BuildTarget.Android ? config.androidRewardedId : config.iosRewardedId;
            if (string.IsNullOrWhiteSpace(id) || !id.StartsWith("ca-app-pub-", StringComparison.Ordinal) || !id.Contains("/") || id.Contains("3940256099942544"))
                throw new BuildFailedException("선택 플랫폼의 실제 AdMob 보상형 광고 단위 ID가 필요합니다.");
            var sdk = AssetDatabase.LoadMainAssetAtPath("Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset");
            if (sdk == null) throw new BuildFailedException("Google Mobile Ads 설정이 없습니다.");
            var field = new SerializedObject(sdk).FindProperty(report.summary.platform == BuildTarget.Android ? "adMobAndroidAppId" : "adMobIOSAppId");
            if (field == null || string.IsNullOrWhiteSpace(field.stringValue) || !field.stringValue.Contains("~") || field.stringValue.Contains("3940256099942544"))
                throw new BuildFailedException("Google Mobile Ads 설정에 선택 플랫폼의 실제 AdMob 앱 ID가 필요합니다.");
        }
    }
}
