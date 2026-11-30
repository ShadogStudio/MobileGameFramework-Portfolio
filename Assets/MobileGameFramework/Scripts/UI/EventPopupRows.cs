using TMPro;
using UnityEngine;
namespace MobileGameFramework.UI
{
    public sealed class EventPopupRows : MonoBehaviour
    {
        public TMP_Text period, description, rewards, status;
        bool allowPeriod, allowRewards, allowStatus;
        void Awake()
        {
            allowPeriod = period.gameObject.activeSelf;
            allowRewards = rewards.gameObject.activeSelf;
            allowStatus = status.gameObject.activeSelf;
        }
        public void Bind(LobbyEvent data, string state)
        {
            period.text = "기간: " + data.period;
            description.text = data.description;
            rewards.text = "보상: " + data.rewards;
            var layout = rewards.GetComponent<UnityEngine.UI.LayoutElement>();
            if (layout != null) layout.preferredHeight = System.Math.Max(80, rewards.GetPreferredValues(rewards.text, System.Math.Max(180, rewards.rectTransform.rect.width), float.PositiveInfinity).y + 16);
            status.text = state;
            period.gameObject.SetActive(allowPeriod && data.showPeriod && !string.IsNullOrWhiteSpace(data.period));
            rewards.gameObject.SetActive(allowRewards && data.showRewards && !string.IsNullOrWhiteSpace(data.rewards));
            status.gameObject.SetActive(allowStatus && data.showStatus);
        }
    }
}
