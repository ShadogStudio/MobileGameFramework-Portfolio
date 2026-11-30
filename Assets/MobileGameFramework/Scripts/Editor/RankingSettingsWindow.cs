using MobileGameFramework.Services;
using UnityEditor;
using UnityEngine;

namespace MobileGameFramework.Editor
{
    public sealed class RankingSettingsWindow : EditorWindow
    {
        UnityEditor.Editor inspector;
        Vector2 scroll;
        [MenuItem("Tools/Mobile Game Framework/온라인 랭킹 설정 (EOS)")]
        public static void Open() => GetWindow<RankingSettingsWindow>("온라인 랭킹 설정");
        void OnGUI() {
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.HelpBox("Android · iOS 공통 EOS 랭킹 조회 설정\nLocal Ranking Id: 로비 목록 ID / Eos Leaderboard Id: EOS에 생성한 랭킹 ID\nDisplayed Rows: 상위 표시 수 (1~10) / Refresh Seconds: 자동 갱신 간격\n점수 기준·등록은 아직 연결하지 않습니다. 정렬·시즌·집계 규칙은 EOS에서 설정합니다.", MessageType.Info);
            var settings = Resources.Load<RankingSettings>("RankingSettings");
            if (settings != null) {
                UnityEditor.Editor.CreateCachedEditor(settings, null, ref inspector);
                inspector.OnInspectorGUI();
                string error = settings.ValidateSettings();
                if (error != null) EditorGUILayout.HelpBox(error, MessageType.Warning);
                if (settings.catalog != null) {
                    var data = new SerializedObject(settings.catalog); data.Update();
                    var lists = data.FindProperty("rankings");
                    for (int i = 0; i < lists.arraySize; i++) {
                        var item = lists.GetArrayElementAtIndex(i);
                        EditorGUILayout.LabelField("로비 랭킹: " + item.FindPropertyRelative("id").stringValue);
                        EditorGUILayout.PropertyField(item.FindPropertyRelative("title"), new GUIContent("표시 제목"));
                    }
                    data.ApplyModifiedProperties();
                }
            }
            EditorGUILayout.EndScrollView();
        }
        void OnDisable() { if (inspector != null) DestroyImmediate(inspector); AssetDatabase.SaveAssets(); }
    }
}
