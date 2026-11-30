using UnityEngine;
namespace MobileGameFramework.UI
{
    [CreateAssetMenu(menuName = "Mobile Game Framework/하트 규칙")]
    public sealed class HeartRules : ScriptableObject
    {
        [InspectorName("하트 사용")] public bool enabledHearts = true;
        [InspectorName("시작 비용 (개)"), Min(0)] public int startCost = 1;
        [InspectorName("자연 회복 최대 (개)"), Min(1)] public int maximum = 5;
        [InspectorName("시간 회복 사용")] public bool recover = true;
        [InspectorName("회복 간격 (분)"), Min(1)] public int intervalMinutes = 30;
        [InspectorName("회복량 (개)"), Min(1)] public int recoveryAmount = 1;
        [InspectorName("보상 초과 보유 허용")] public bool allowOverflow = true;
        public string Validate() => maximum < 1 || intervalMinutes < 1 || recoveryAmount < 1 || startCost < 0 ? "하트 규칙의 수량과 시간을 확인하세요." : null;
    }
}
