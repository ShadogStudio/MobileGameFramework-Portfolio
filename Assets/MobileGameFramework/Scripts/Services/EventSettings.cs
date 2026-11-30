using MobileGameFramework.UI;
using UnityEngine;
namespace MobileGameFramework.Services
{
    [System.Serializable] public sealed class EventIconBinding { public string id; public Sprite sprite; }
    [CreateAssetMenu(menuName = "Mobile Game Framework/Event Settings")]
    public sealed class EventSettings : ScriptableObject {
        public bool enableEvents = true;
        public const string RemoteConfigParameter = "mobile_game_events_v1";
        public TextAsset defaults;
        public EventIconView buttonPrefab;
        public PopupWindow popupPrefab;
        public EventItem[] items = { new EventItem { id = "potion", title = "포션" }, new EventItem { id = "ticket", title = "티켓" } };
        public string[] iconKeys = { "gift", "attendance", "stage", "calendar", "flag" };
        public EventIconBinding[] icons = System.Array.Empty<EventIconBinding>();
        [Tooltip("이벤트/날짜별 imageId와 빌드에 포함할 Sprite. 이미지 제거는 JSON의 imageId를 비웁니다.")]
        public EventIconBinding[] images = System.Array.Empty<EventIconBinding>();
        public Sprite FindImage(string id) {
            if (string.IsNullOrEmpty(id) || images == null) return null;
            Sprite result = null; int matches = 0;
            foreach (var binding in images) if (binding != null && binding.id == id) { result = binding.sprite; matches++; }
            return matches == 1 ? result : null;
        }
    }
}
