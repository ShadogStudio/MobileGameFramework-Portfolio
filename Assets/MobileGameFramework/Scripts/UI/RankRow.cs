using TMPro;
using UnityEngine;
namespace MobileGameFramework.UI
{
    public sealed class RankRow : MonoBehaviour
    {
        public TMP_Text rank, nickname, score;
        public void Bind(RankingEntry entry, bool own)
        {
            rank.text = entry == null ? "—" : "#" + entry.rank;
            nickname.text = entry == null ? "내 기록" : entry.nickname + (own ? " (나)" : "");
            score.text = entry == null ? "기록 없음" : entry.score.ToString("N0");
        }
    }
}
