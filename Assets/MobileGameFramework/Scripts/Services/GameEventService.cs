using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Threading;
using MobileGameFramework.UI;
using UnityEngine;
namespace MobileGameFramework.Services
{
    public sealed class GameEventService : MonoBehaviour
    {
        public static GameEventService Instance { get; private set; }
        public string Status { get; private set; }
        EventSettings settings; EventConfigStore store; LobbyController lobby;
        FirebaseEventSource remote;
        CancellationTokenSource lifetime = new CancellationTokenSource();
        bool syncing;
        readonly Dictionary<string, LobbyEvent> views = new Dictionary<string, LobbyEvent>();
        float nextTick;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap() {
            if (MobileGameFramework.UI.EditorPlayIsolation.Enabled) return;
            var config = Resources.Load<EventSettings>("EventSettings");
            if (Instance == null && config != null && config.enableEvents) new GameObject("GameEventService").AddComponent<GameEventService>();
        }
        void Awake() {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this; DontDestroyOnLoad(gameObject);
            settings = Resources.Load<EventSettings>("EventSettings");
            try {
                store = new EventConfigStore(settings, Path.Combine(Application.persistentDataPath, "events-firebase-v1.json"));
                store.Load(); Status = store.Source;
                remote = new FirebaseEventSource(Application.persistentDataPath);
            } catch (Exception) { Status = "이벤트 설정을 읽지 못했습니다."; store = null; }
        }
        void Update() {
            if (Time.unscaledTime < nextTick || store == null) return;
            nextTick = Time.unscaledTime + 1;
            if (!Application.isEditor && !syncing && remote.Due(LocalProgress.UtcNow)) _ = Sync(false);
            var current = FindFirstObjectByType<LobbyController>();
            if (current == null || current.Progress == null) return;
            if (current != lobby) { lobby = current; Build(); }
            Refresh();
        }
        void OnApplicationFocus(bool focus) { if (focus) nextTick = 0; }
        void OnApplicationPause(bool paused) { if (!paused) nextTick = 0; }
        public void ManualRefresh() { if (!Application.isEditor && !syncing && remote.Due(LocalProgress.UtcNow)) _ = Sync(true); }
        async Task Sync(bool manual) {
            if (syncing || remote == null) return;
            syncing = true;
            try {
                string json = await remote.Fetch(LocalProgress.UtcNow);
                if (lifetime.IsCancellationRequested || json == null) return;
                string previous = JsonUtility.ToJson(store.Document);
                store.UseRemote(json);
                Status = "Firebase 이벤트 · revision " + store.Document.revision;
                if (lobby != null && previous != JsonUtility.ToJson(store.Document)) { Build(); Refresh(); }
            } catch (Exception) { Status = "Firebase 조회/검증 실패 또는 제한 · 마지막 정상 설정 유지 (30분 후 재시도)"; }
            finally { syncing = false; }
        }
        // Explicit editor-only preview; never invoked by the normal player transport.
        public void ApplyDocument(string json) {
            if (!Application.isEditor) throw new InvalidOperationException("에디터 미리보기 전용");
            if (store == null) throw new InvalidOperationException("기본 설정 오류");
            store.UseRemote(json); Status = "에디터 미리보기 · " + store.Document.revision;
            if (lobby != null) { Build(); Refresh(); }
        }
        void Build() {
            views.Clear();
            foreach (var e in store.Document.events.Where(e => e.enabled).OrderBy(e => e.sortOrder)) {
                var view = new LobbyEvent {
                    id = e.eventId + ":" + e.occurrenceId, title = GameEvents.Safe(e.title), description = GameEvents.Safe(e.description), preview = false,
                    icon = settings.icons.FirstOrDefault(i => i.id == e.iconKey)?.sprite,
                    buttonPrefab = settings.buttonPrefab, popupPrefab = settings.popupPrefab,
                    period = DateTimeOffset.FromUnixTimeSeconds(GameEvents.Utc(e.startAtUtc)).ToOffset(TimeSpan.FromHours(9)).ToString("yyyy-MM-dd HH:mm") + " ~ " +
                        DateTimeOffset.FromUnixTimeSeconds(GameEvents.Utc(e.endAtUtc)).ToOffset(TimeSpan.FromHours(9)).ToString("yyyy-MM-dd HH:mm") + " (한국 시간)"
                };
                views.Add(e.eventId + ":" + e.occurrenceId, view);
            }
            lobby.SetRuntimeEvents(views.Values.ToArray());
        }
        void Refresh() {
            foreach (var e in store.Document.events.Where(e => e.enabled)) {
                if (!views.TryGetValue(e.eventId + ":" + e.occurrenceId, out var view)) continue;
                var record = GameEvents.Record(e, lobby.Progress.Data);
                var state = GameEvents.State(e, lobby.Progress.Data, LocalProgress.UtcNow);
                view.claimedDays = record?.claimedDays ?? 0;
                view.eventImage = settings.FindImage(e.imageId);
                view.dayImages = e.type == "attendance_7day" ? e.days.OrderBy(d => d.day).Select(d => settings.FindImage(d.imageId)).ToArray() : null;
                view.dayRewards = e.type == "attendance_7day" ? e.days.OrderBy(d => d.day).Select(d => GameEvents.Safe(GameEvents.RewardText(d.rewards, settings))).ToArray() : null;
                view.description = GameEvents.Safe(e.description) + (e.type == "attendance_7day" ? "\n하루 1회 · 미접속 시 유지 · " + (record?.claimedDays ?? 0) + "/7일 수령" :
                    e.type == "stage_milestone" ? "\n목표 스테이지 " + e.targetStage + " / 현재 " + lobby.Progress.Data.stage : "\n이벤트 회차당 한 번 수령");
                if (e.type == "attendance_7day") view.rewards = string.Join("\n", e.days.OrderBy(d => d.day).Select(d =>
                    (d.day <= (record?.claimedDays ?? 0) ? "[완료] " : "") + d.day + "일차: " + GameEvents.Safe(GameEvents.RewardText(d.rewards, settings))));
                else view.rewards = GameEvents.Safe(GameEvents.RewardText(e.rewards, settings));
                if (e.unmapped) view.description += "\n현재 이용할 수 없는 보상이 포함되어 있습니다.";
                var snapshot = e;
                lobby.BindEventAction(view.id, state, token => {
                    token.ThrowIfCancellationRequested();
                    if (!store.Document.events.Contains(snapshot)) return Task.FromResult("이벤트 설정이 바뀌었습니다. 창을 다시 열어 주세요.");
                    try { string error = GameEvents.Claim(snapshot, lobby.Progress, lobby.hearts, LocalProgress.UtcNow); Refresh(); return Task.FromResult(error); }
                    catch (Exception) { Refresh(); return Task.FromResult("보상을 저장하지 못했습니다. 기존 진행도는 보존됩니다."); }
                });
            }
        }
        void OnDestroy() { lifetime.Cancel(); lifetime.Dispose(); if (Instance == this) Instance = null; }
    }
}

