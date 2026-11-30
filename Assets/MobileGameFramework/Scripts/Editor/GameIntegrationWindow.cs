using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using MobileGameFramework.UI;

namespace MobileGameFramework.Editor
{
    public sealed class GameIntegrationWindow : EditorWindow
    {
        LobbyCatalog catalog;
        SceneAsset nextScene;
        string status;
        Vector2 scroll;
        [MenuItem("Tools/Mobile Game Framework/게임 씬 연결")]
        public static void Open() => GetWindow<GameIntegrationWindow>("게임 씬 연결");
        void OnGUI()
        {
            EditorGUILayout.HelpBox("새 게임의 씬을 순서대로 연결하세요. 각 씬에 GameStageBridge를 추가하고 게임의 클리어/나가기 버튼에 연결합니다. 게임 규칙이나 서버 설정은 이 창에서 만들지 않습니다.", MessageType.Info);
            catalog = (LobbyCatalog)EditorGUILayout.ObjectField("사용할 로비 카탈로그", catalog, typeof(LobbyCatalog), false);
            if (catalog == null) return;
            var scenes = catalog.stageScenes ?? Array.Empty<string>();
            using (var view = new EditorGUILayout.ScrollViewScope(scroll)) {
                scroll = view.scrollPosition;
                for (int i = 0; i < scenes.Length; i++) using (new EditorGUILayout.HorizontalScope()) {
                    EditorGUILayout.LabelField((i + 1) + ". " + scenes[i]);
                    if (GUILayout.Button("제거", GUILayout.Width(50))) { Save(scenes.Where((_, n) => n != i).ToArray()); GUIUtility.ExitGUI(); }
                }
            }
            nextScene = (SceneAsset)EditorGUILayout.ObjectField("추가할 게임 씬", nextScene, typeof(SceneAsset), false);
            using (new EditorGUI.DisabledScope(nextScene == null)) if (GUILayout.Button("마지막 스테이지로 추가")) {
                string path = AssetDatabase.GetAssetPath(nextScene);
                if (nextScene.name == "Lobby") status = "Lobby는 플레이 씬으로 추가하지 않습니다.";
                else if (scenes.Any(p => p != path && System.IO.Path.GetFileNameWithoutExtension(p) == nextScene.name)) status = "서로 다른 씬에 같은 이름을 사용하면 로드 대상을 구분할 수 없습니다. 씬 이름을 바꿔 주세요.";
                else { Save(scenes.Concat(new[] { path }).ToArray()); nextScene = null; status = "카탈로그에 추가했습니다. 빌드 목록도 등록하세요."; }
            }
            if (GUILayout.Button("연결된 씬을 빌드 목록에 등록")) {
                var missing = scenes.Where(p => AssetDatabase.LoadAssetAtPath<SceneAsset>(p) == null).ToArray();
                if (missing.Length > 0) status = "경로가 없는 기존 씬은 제거 후 SceneAsset으로 다시 추가해 주세요.";
                else {
                    var existing = EditorBuildSettings.scenes.ToList();
                    foreach (string path in scenes.Distinct()) {
                        var found = existing.FirstOrDefault(s => s.path == path);
                        if (found == null) existing.Add(new EditorBuildSettingsScene(path, true)); else found.enabled = true;
                    }
                    EditorBuildSettings.scenes = existing.ToArray(); status = "기존 빌드 목록을 보존하고 연결된 게임 씬을 활성화했습니다. Lobby 씬도 포함되어야 합니다.";
                }
            }
            if (!string.IsNullOrEmpty(status)) EditorGUILayout.HelpBox(status, MessageType.Info);
        }
        void Save(string[] scenes) { Undo.RecordObject(catalog, "Connect game scenes"); catalog.stageScenes = scenes; EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssetIfDirty(catalog); }
    }
}
