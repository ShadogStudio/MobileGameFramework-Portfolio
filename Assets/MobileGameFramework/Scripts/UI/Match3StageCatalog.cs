using System;
using UnityEngine;

namespace MobileGameFramework.UI
{
    [Serializable]
    public sealed class Match3StageSettings
    {
        [Min(1)] public int moves = 24;
        [Min(1)] public int targetScore = 1000;
        [Range(3, 6)] public int colors = 6;
        [Tooltip("-1: 매번 새 보드. 0 이상: 재현 가능한 시작 시드.")]
        public int seed = -1;

        public string Validate()
        {
            if (moves < 1 || moves > 999) return "이동 횟수는 1~999여야 합니다.";
            if (targetScore < 1 || targetScore > 1000000) return "목표 점수는 1~1,000,000이어야 합니다.";
            if (colors < 3 || colors > 6) return "조각 종류는 3~6이어야 합니다.";
            if (seed < -1) return "시드는 -1 또는 0 이상이어야 합니다.";
            return null;
        }

        public Match3StageSettings Copy() => (Match3StageSettings)MemberwiseClone();
    }

    [CreateAssetMenu(menuName = "Mobile Game Framework/Match3 Stage Catalog")]
    public sealed class Match3StageCatalog : ScriptableObject
    {
        public Match3StageSettings[] stages = Array.Empty<Match3StageSettings>();

        public Match3StageSettings GetStage(int stage)
        {
            if (stages == null || stage < 1 || stage > stages.Length)
                throw new InvalidOperationException("등록되지 않은 3매치 스테이지입니다: " + stage);
            var settings = stages[stage - 1];
            if (settings == null) throw new InvalidOperationException("스테이지 설정이 비어 있습니다.");
            string error = settings.Validate();
            if (error != null) throw new InvalidOperationException(error);
            // A running round owns a snapshot; Inspector edits cannot alter it midway.
            return settings.Copy();
        }
    }
}
