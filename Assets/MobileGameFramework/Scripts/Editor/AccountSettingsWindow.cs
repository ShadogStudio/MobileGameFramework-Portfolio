using MobileGameFramework.Services;
using UnityEditor;
using UnityEngine;

namespace MobileGameFramework.Editor
{
    public sealed class AccountSettingsWindow : EditorWindow
    {
        UnityEditor.Editor accountEditor, googleEditor;
        Vector2 scroll;
        [MenuItem("Tools/Mobile Game Framework/로그인 설정 (Firebase)")]
        [MenuItem("Tools/Mobile Game Framework/계정 관리 설정")]
        public static void Open() => GetWindow<AccountSettingsWindow>("로그인 설정");
        void OnGUI()
        {
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.HelpBox("Android · iOS 공통 Firebase 로그인. Apple은 개발자 계정과 Firebase 제공자 설정 완료 후 활성화하세요. 계정 로그인과 EOS 진행도 저장은 별도 상태입니다.", MessageType.Info);
            var config = Resources.Load<AccountSettings>("AccountSettings");
            if (config != null) {
                UnityEditor.Editor.CreateCachedEditor(config, null, ref accountEditor);
                accountEditor.OnInspectorGUI();
                EditorGUILayout.HelpBox("실제 계정 삭제 기본 비활성. 준비/실행/상태 조회/재시도 v1 계약 및 EOS 쓰기 차단을 구현한 서버가 필요합니다. 삭제 증표는 별도 OS 보안 저장소에 보관합니다. 계정 전환은 이전 서버 저장 성공 후 로컬 진행도를 교체하며, 기기 설정과 결제 원장은 유지합니다.", MessageType.Info);
                if (config.enableAccountDeletion && !config.HasDeletionEndpoint)
                    EditorGUILayout.HelpBox("올바른 HTTPS 삭제 서버 주소가 없어 실제 삭제가 차단됩니다.", MessageType.Warning);
            }
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Google OAuth ID", EditorStyles.boldLabel);
            var google = Resources.Load<GoogleSignInNativeSettingsSO>("GoogleSignInNativeSettings");
            if (google != null) {
                UnityEditor.Editor.CreateCachedEditor(google, null, ref googleEditor);
                googleEditor.OnInspectorGUI();
            }
            EditorGUILayout.HelpBox("Apple의 .p8 개인 키나 Firebase 서비스 계정 키는 앱에 넣지 않습니다. Apple 제공자 설정은 Firebase Console에서 관리합니다.", MessageType.Info);
            EditorGUILayout.EndScrollView();
        }
        void OnDisable() {
            if (accountEditor != null) DestroyImmediate(accountEditor);
            if (googleEditor != null) DestroyImmediate(googleEditor);
            AssetDatabase.SaveAssets();
        }
    }
}
