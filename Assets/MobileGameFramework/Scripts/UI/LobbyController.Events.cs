using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
namespace MobileGameFramework.UI
{
    public sealed partial class LobbyController
    {
        LobbyEvent[] runtimeEvents;
        public void SetRuntimeEvents(LobbyEvent[] events) {
            runtimeEvents = events; eventActions.Clear(); eventStates.Clear(); BuildEvents();
        }
        readonly Dictionary<EventIconView, LobbyEvent> eventViews = new Dictionary<EventIconView, LobbyEvent>();
        readonly Dictionary<PopupWindow, LobbyEvent> eventWindows = new Dictionary<PopupWindow, LobbyEvent>();
        readonly Dictionary<PopupWindow, string> eventMessages = new Dictionary<PopupWindow, string>();
        EventStatus EventState(LobbyEvent data) => eventStates.TryGetValue(data.id, out var state) ? state : data.status;
        void OpenEvent(LobbyEvent data)
        {
            if (!CanOpen()) return;
            var window = popups.Open(data.title, data.preview ? "개발용 미리보기 · 실제 보상 지급 없음" : "", data.popupPrefab);
            eventWindows[window] = data;
            eventMessages[window] = window.message.text;
            if (!data.preview) window.gameObject.AddComponent<EventRewardCards>().Initialize(window, data);
            window.onResume = RefreshEvents;
            popups.BindConfirm(window, token => {
                if (runtimeEvents != null && !runtimeEvents.Contains(data)) return Task.FromResult("이벤트 설정이 바뀌었습니다. 창을 다시 열어 주세요.");
                var state = EventState(data);
                if (data.preview || !eventActions.TryGetValue(data.id, out var handler)) return Task.FromResult("이벤트가 연결되지 않았습니다.");
                if (state != EventStatus.Active && state != EventStatus.Claimable) return Task.FromResult("현재 참여하거나 수령할 수 없습니다.");
                return handler(token);
            });
            RefreshEvents();
        }
        void RefreshEvents()
        {
            foreach (var pair in eventViews.ToArray())
            {
                if (pair.Key == null) { eventViews.Remove(pair.Key); continue; }
                if (pair.Key.claimIndicator != null) pair.Key.claimIndicator.SetActive(!pair.Value.preview && eventActions.ContainsKey(pair.Value.id) && EventState(pair.Value) == EventStatus.Claimable);
            }
            foreach (var pair in eventWindows.ToArray())
            {
                var window = pair.Key; var data = pair.Value;
                if (window == null) { eventWindows.Remove(window); eventMessages.Remove(window); continue; }
                if (popups.IsBusy) continue;
                bool connected = !data.preview && eventActions.ContainsKey(data.id) && (runtimeEvents == null || runtimeEvents.Contains(data));
                var state = EventState(data);
                string stateLabel = data.preview ? "미리보기 · " + EventLabel(state) : connected ? EventLabel(state) : "이벤트 연결 필요";
                var rows = window.GetComponent<EventPopupRows>();
                var cards = window.GetComponent<EventRewardCards>();
                if (cards != null) cards.Bind(data, state, connected);
                else if (rows != null) rows.Bind(data, stateLabel);
                else
                {
                    string summary = (data.preview ? "개발용 미리보기 · 실제 보상 지급 없음\n" : "") +
                        (data.showStatus ? stateLabel + "\n" : "") + data.description +
                        (data.showPeriod ? "\n" + data.period : "") + (data.showRewards ? "\n" + data.rewards : "");
                    // Refresh generated content, but keep an operation's failure message visible.
                    if (eventMessages.TryGetValue(window, out var previous) && window.message.text == previous)
                    { window.SetMessage(summary); eventMessages[window] = summary; }
                }
                bool runtime = runtimeEvents != null && runtimeEvents.Contains(data);
                window.SetConfirmLabel(connected && state == EventStatus.Claimable ? "보상 받기" : runtime && state == EventStatus.Active ? (data.dayRewards != null ? "다음 출석을 기다려 주세요" : "보상 조건을 달성해 주세요") : connected && state == EventStatus.Active ? "참여" : stateLabel);
                window.confirm.interactable = connected && (state == EventStatus.Claimable || (!runtime && state == EventStatus.Active));
            }
        }
    }
}
