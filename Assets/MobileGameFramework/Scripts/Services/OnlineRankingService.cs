using System;
using System.Threading;
using System.Threading.Tasks;
using MobileGameFramework.UI;
using UnityEngine;

namespace MobileGameFramework.Services
{
    public sealed class OnlineRankingService : MonoBehaviour
    {
        RankingSettings settings;
        LobbyController lobby;
        FirebaseAccountService account;
        string uid;
        CancellationTokenSource request;
        float nextBind, nextRefresh;
        bool busy;
        int generation;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap() {
            if (MobileGameFramework.UI.EditorPlayIsolation.Enabled) return;
            if (Resources.Load<RankingSettings>("RankingSettings") == null || FindFirstObjectByType<OnlineRankingService>() != null) return;
            var go = new GameObject("OnlineRankingService");
            DontDestroyOnLoad(go); go.AddComponent<OnlineRankingService>();
        }
        void Awake() => settings = Resources.Load<RankingSettings>("RankingSettings");
        void Update() {
            if (Time.unscaledTime < nextBind) return;
            nextBind = Time.unscaledTime + .5f;
            var current = FindFirstObjectByType<LobbyController>();
            var auth = FirebaseAccountService.Instance;
            var owner = auth?.User?.UserId;
            if (current != lobby || auth != account || uid != owner) {
                generation++; request?.Cancel(); busy = false;
                lobby = current; account = auth; uid = owner; nextRefresh = 0;
            }
            if (lobby != null && lobby.Progress != null && !busy && Time.unscaledTime >= nextRefresh) Refresh();
        }
        public void Refresh() {
            if (busy || lobby == null || lobby.Progress == null) return;
            nextRefresh = Time.unscaledTime + Mathf.Max(30, settings.refreshSeconds);
            _ = Load();
        }
        void Publish(OnlineRanking binding, RankingPresentation state) {
            state.refresh = Refresh;
            lobby.SetRankingPresentation(binding.localRankingId, state);
        }
        async Task Load() {
            int version = ++generation;
            var target = lobby;
            string owner = uid;
            var bindings = settings.rankings ?? Array.Empty<OnlineRanking>();
            string invalid = settings.ValidateSettings();
            if (!settings.enableOnlineRanking || invalid != null || owner == null) {
                foreach (var binding in bindings) if (binding != null && !string.IsNullOrEmpty(binding.localRankingId))
                    Publish(binding, new RankingPresentation {
                        status = owner == null && settings.enableOnlineRanking && invalid == null ? RankingStatus.RequiresAccount : RankingStatus.Unconfigured,
                        message = !settings.enableOnlineRanking ? "온라인 랭킹 연결 준비 중입니다." : invalid ?? "로그인 후 온라인 랭킹을 확인할 수 있습니다."
                    });
                return;
            }
            busy = true;
            foreach (var binding in bindings) Publish(binding, new RankingPresentation { status = RankingStatus.Loading });
            try {
                foreach (var binding in bindings) {
                    request?.Dispose();
                    var active = request = new CancellationTokenSource(TimeSpan.FromSeconds(Mathf.Clamp(settings.timeoutSeconds, 5, 60)));
                    try {
                        var cloud = account.GetComponent<EosCloudSaveService>();
                        var player = await cloud.GetPlayerAsync(account, owner, active.Token);
                        var state = await EosRankingQuery.ReadAsync(binding.eosLeaderboardId, player, binding.displayedRows, active.Token);
                        if (version != generation || target != lobby || account?.User?.UserId != owner) return;
                        active.Token.ThrowIfCancellationRequested();
                        Publish(binding, state);
                    }
                    catch (Exception) {
                        if (version != generation || target != lobby || account?.User?.UserId != owner) return;
                        Publish(binding, new RankingPresentation { status = RankingStatus.Failed,
                            message = "연결 상태와 EOS 랭킹 ID·조회 권한을 확인한 뒤 새로고침해 주세요." });
                    }
                }
            }
            finally { if (version == generation) { busy = false; request?.Dispose(); request = null; } }
        }
        void OnDestroy() { generation++; request?.Cancel(); request?.Dispose(); }
    }
}
