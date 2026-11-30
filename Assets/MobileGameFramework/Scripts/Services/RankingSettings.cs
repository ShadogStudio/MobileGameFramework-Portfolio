using System;
using System.Linq;
using MobileGameFramework.UI;
using UnityEngine;

namespace MobileGameFramework.Services
{
    [Serializable]
    public sealed class OnlineRanking
    {
        public string localRankingId = "default";
        public string eosLeaderboardId = "";
        [Range(1, 10)] public int displayedRows = 10;
    }
    [CreateAssetMenu(menuName = "Mobile Game Framework/Ranking Settings")]
    public sealed class RankingSettings : ScriptableObject
    {
        public bool enableOnlineRanking;
        public LobbyCatalog catalog;
        [Min(30)] public float refreshSeconds = 60;
        [Range(5, 60)] public float timeoutSeconds = 30;
        public OnlineRanking[] rankings = { new OnlineRanking() };
        public string ValidateSettings() {
            if (catalog == null) return "LobbyCatalog가 필요합니다.";
            if (rankings == null || rankings.Length == 0) return "랭킹 연결을 추가해 주세요.";
            if (rankings.Any(r => r == null || string.IsNullOrWhiteSpace(r.localRankingId) || string.IsNullOrWhiteSpace(r.eosLeaderboardId)))
                return "로컬 랭킹 ID와 EOS Leaderboard ID를 입력해 주세요.";
            if (rankings.GroupBy(r => r.localRankingId).Any(g => g.Count() > 1)) return "로컬 랭킹 ID가 중복되었습니다.";
            if (rankings.Any(r => !catalog.rankings.Any(c => c.id == r.localRankingId))) return "로컬 랭킹 ID가 LobbyCatalog와 일치하지 않습니다.";
            return null;
        }
    }
}
