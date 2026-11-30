using TMPro;
using System.Linq;
using UnityEngine;
using MobileGameFramework.Services;
namespace MobileGameFramework.UI
{
    public sealed partial class LobbyController
    {
        PopupWindow inventoryWindow;
        public void OpenInventory()
        {
            if (!CanOpen()) return;
            inventoryWindow = popups.Open("보유 아이템");
            var frame = (RectTransform)inventoryWindow.transform;
            frame.anchorMin = new Vector2(.08f, .12f); frame.anchorMax = new Vector2(.92f, .88f);
            frame.offsetMin = frame.offsetMax = Vector2.zero;
            inventoryWindow.message.richText = false;
            inventoryWindow.onResume = RefreshInventory;
            RefreshInventory();
        }
        void RefreshInventory()
        {
            if (inventoryWindow == null || Progress == null) return;
            var items = Progress.Data.inventory.Where(i => i.quantity > 0).OrderBy(i => i.id, System.StringComparer.Ordinal).ToArray();
            var definitions = Resources.Load<EventSettings>("EventSettings")?.items;
            string summary = "보유 아이템 · " + items.Length + "종\n이벤트와 상점에서 받은 아이템을 확인하세요.";
            inventoryWindow.SetMessage(items.Length == 0 ? "아직 보유한 아이템이 없습니다.\n이벤트나 상점에서 받은 아이템이 여기에 표시됩니다." : summary + "\n\n" + string.Join("\n\n", items.Select(i => {
                var matches = definitions?.Where(d => d != null && d.id == i.id).ToArray();
                string title = matches?.Length == 1 && !string.IsNullOrWhiteSpace(matches[0].title) ? matches[0].title : "미등록 아이템";
                return title + "  × " + i.quantity.ToString("N0") + (title == "미등록 아이템" ? "\nID: " + i.id : "");
            })));
        }
        void RefreshProfileAccount(ProfileRows rows)
        {
            rows.nickname.text = Progress.Data.nickname;
            rows.playerId.text = Progress.Data.playerId;
            rows.stage.text = "현재 스테이지 " + Progress.Data.stage;
            rows.storage.text = account == null ? "기기 저장 · 게스트\n앱 삭제·기기 변경 시 진행도가 사라질 수 있습니다." : AccountSummary();
            if (account == null && Progress.Data.pendingServerSave) rows.storage.text += "\n서버 저장 대기 · 계정 확인 후 재시도 필요";
            if (rows.account == null) return;
            rows.account.gameObject.SetActive(rows.allowAccount && account != null && (account.deletionOperation || account.connected || SupportedLoginMethods().Any()));
            rows.account.GetComponentInChildren<TMP_Text>().text = account != null && account.deletionOperation ? "계정 삭제 상태" : account != null && account.connected ? "계정 관리" : "계정 연결";
        }
    }
}
