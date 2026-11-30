using MobileGameFramework.Services;
using UnityEditor;
using UnityEngine;

namespace MobileGameFramework.Editor
{
    public sealed class IapSettingsWindow : EditorWindow
    {
        UnityEditor.Editor settingsEditor;
        Vector2 scroll;
        [MenuItem("Tools/Mobile Game Framework/인앱 결제 설정 (Unity IAP)")]
        public static void Open() => GetWindow<IapSettingsWindow>("인앱 결제 설정");
        void OnGUI() {
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.HelpBox("Unity IAP · Google Play / App Store\n현재 지원 상품: 소모성 코인. 실제 가격은 스토어에서 가져옵니다. 실기기 테스트는 별도입니다.", MessageType.Info);
            var settings = Resources.Load<IapSettings>("IapSettings");
            if (settings != null) {
                var config = new SerializedObject(settings); config.Update();
                EditorGUILayout.PropertyField(config.FindProperty("enablePurchases"), new GUIContent("구매 사용"));
                EditorGUILayout.PropertyField(config.FindProperty("catalog"), new GUIContent("상품 카탈로그"));
                var mode = config.FindProperty("validationMode");
                mode.enumValueIndex = EditorGUILayout.Popup("구매 검증 방식", mode.enumValueIndex, new[] { "서버 전용", "로컬 전용", "서버 우선 · 장애 시 로컬 대체" });
                if (mode.enumValueIndex != 1) EditorGUILayout.PropertyField(config.FindProperty("validationEndpoint"), new GUIContent("검증 서버 HTTPS 주소"));
                if (mode.enumValueIndex != 0) {
                    EditorGUILayout.PropertyField(config.FindProperty("googlePlayPublicKey"), new GUIContent("Google Play 라이선스 공개 키"));
                    EditorGUILayout.HelpBox("Android: 공개 키로 영수증 서명 검증. iOS: StoreKit 2의 검증된 거래 사용. 에디터 Fake Store는 지급하지 않습니다.", MessageType.Info);
                }
                if (mode.enumValueIndex == 2) {
                    EditorGUILayout.PropertyField(config.FindProperty("grantDuringServerOutage"), new GUIContent("장애 시 로컬 검증 후 먼저 지급"));
                    EditorGUILayout.HelpBox("체크 해제: 서버 복구까지 지급 보류. 체크: 로컬 검증 후 먼저 지급하며 서버 재확인 전 스토어 확정은 보류합니다. 장기간 장애에서는 스토어 환불 가능성이 있습니다.", MessageType.Info);
                }
                config.ApplyModifiedProperties();
                EditorGUILayout.HelpBox("명시적 거부·잘못된 응답·계정/상품 불일치는 로컬 대체 대상이 아닙니다. 로그인·EOS 진행도 선택·저장 완료 조건은 모든 모드에 유지됩니다. 변경은 다음 실행부터 적용하세요.", MessageType.Info);
                string validationError = settings.ValidationError(EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android ? RuntimePlatform.Android : RuntimePlatform.IPhonePlayer);
                if (validationError != null) EditorGUILayout.HelpBox(validationError, MessageType.Warning);
                if (settings.catalog != null) {
                    var serialized = new SerializedObject(settings.catalog);
                    serialized.Update();
                    var products = serialized.FindProperty("products");
                    for (int i = 0; i < products.arraySize; i++) {
                        var item = products.GetArrayElementAtIndex(i);
                        if (item.FindPropertyRelative("method").enumValueIndex != 3) continue;
                        EditorGUILayout.Space();
                        EditorGUILayout.LabelField(item.FindPropertyRelative("id").stringValue + " · 소모성", EditorStyles.boldLabel);
                        foreach (string field in new[] { "id", "title", "description", "storeProductId", "androidStoreProductId", "iosStoreProductId", "rewardCoins" })
                            EditorGUILayout.PropertyField(item.FindPropertyRelative(field));
                    }
                    serialized.ApplyModifiedProperties();
                }
            }
            EditorGUILayout.EndScrollView();
        }
        void OnDisable() { if (settingsEditor != null) DestroyImmediate(settingsEditor); AssetDatabase.SaveAssets(); }
    }
}
