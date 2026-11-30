using MobileGameFramework.Services;
using UnityEditor;
using UnityEngine;

namespace MobileGameFramework.Editor
{
    public sealed class AdMobSettingsWindow : EditorWindow
    {
        UnityEditor.Editor inspector;
        Vector2 scroll;

        [MenuItem("Tools/Mobile Game Framework/광고 설정 (AdMob)")]
        public static void Open() => GetWindow<AdMobSettingsWindow>("광고 설정 (AdMob)");

        void OnGUI()
        {
            var settings = Resources.Load<AdMobSettings>("AdMobSettings");
            if (settings == null)
            {
                EditorGUILayout.HelpBox("Resources/AdMobSettings 설정 에셋이 필요합니다.", MessageType.Warning);
                return;
            }
            UnityEditor.Editor.CreateCachedEditor(settings, typeof(AdMobSettingsEditor), ref inspector);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            inspector.OnInspectorGUI();
            EditorGUILayout.EndScrollView();
        }

        void OnDisable() { if (inspector != null) DestroyImmediate(inspector); }
    }

    [CustomEditor(typeof(AdMobSettings))]
    public sealed class AdMobSettingsEditor : UnityEditor.Editor
    {
        bool advanced;
        public const string SdkPath = "Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset";

        public static void SyncSdk(AdMobSettings settings)
        {
            var sdk = AssetDatabase.LoadMainAssetAtPath(SdkPath);
            if (sdk == null) throw new System.InvalidOperationException("Google Mobile Ads 설정 에셋이 없습니다.");
            var data = new SerializedObject(sdk);
            data.FindProperty("adMobAndroidAppId").stringValue = settings.GetAppId(false) ?? "";
            data.FindProperty("adMobIOSAppId").stringValue = settings.GetAppId(true) ?? "";
            data.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssetIfDirty(sdk);
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUILayout.LabelField("Google AdMob · 미디에이션", EditorStyles.boldLabel);
            EditorGUILayout.Space();
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                EditorGUILayout.HelpBox("광고 설정은 Play Mode를 종료한 뒤 변경하세요.", MessageType.Info);
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            {
                Field("enableAds", "광고 사용");
                Field("useTestAds", "테스트 모드");
                bool test = serializedObject.FindProperty("useTestAds").boolValue;
                EditorGUILayout.HelpBox(test
                    ? "테스트 모드: Android·iOS 모두 Google 공식 테스트 앱/광고 ID만 사용합니다. 아래 실제 ID는 보관되며 광고 요청에는 사용하지 않습니다."
                    : "실제 광고 모드: 아래 플랫폼별 앱 ID와 보상형 광고 단위 ID를 사용합니다.", MessageType.Info);
                Platform("Android", "androidAppId", "androidRewardedId");
                Platform("iOS", "iosAppId", "iosRewardedId");
                EditorGUILayout.Space();
                advanced = EditorGUILayout.Foldout(advanced, "추가 설정", true);
                if (advanced)
                {
                    Field("includeDevelopmentProduct", "개발용 테스트 상품 표시");
                    Field("testDeviceIds", "테스트 기기 ID");
                    Field("underAgeOfConsent", "동의 연령 미만 대상");
                    Field("loadTimeoutSeconds", "광고 로딩 제한 시간 (초)");
                }
                if (serializedObject.ApplyModifiedProperties())
                {
                    AssetDatabase.SaveAssetIfDirty(target);
                    SyncSdk((AdMobSettings)target);
                }
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("입력한 설정은 자동 저장됩니다. 변경 사항은 다음 실행/빌드에 적용됩니다.", EditorStyles.wordWrappedLabel);
            }
        }

        void Platform(string label, string app, string rewarded)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField(label, EditorStyles.boldLabel);
            Field(app, "실제 앱 ID (~)");
            Field(rewarded, "실제 보상형 광고 ID (/)");
        }

        void Field(string name, string label) => EditorGUILayout.PropertyField(serializedObject.FindProperty(name), new GUIContent(label), true);
    }
}
