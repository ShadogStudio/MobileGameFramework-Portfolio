using UnityEditor;
using UnityEngine;
using MobileGameFramework.UI;
namespace MobileGameFramework.Editor
{
    [CustomEditor(typeof(HeartRules))]
    public sealed class HeartRulesEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            string error = ((HeartRules)target).Validate();
            if (error != null) EditorGUILayout.HelpBox(error, MessageType.Error);
        }
    }
    [CustomEditor(typeof(LobbyCatalog))]
    public sealed class LobbyCatalogEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            string error = ((LobbyCatalog)target).Validate();
            if (error != null) EditorGUILayout.HelpBox(error, MessageType.Error);
            EditorGUILayout.HelpBox("플레이어 저장은 설정 에셋에 기록하지 않습니다. 광고·결제 상품은 실제 서비스 연결 전까지 구매할 수 없습니다.", MessageType.Info);
        }
    }
}
