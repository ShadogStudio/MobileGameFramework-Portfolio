using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using MobileGameFramework.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MobileGameFramework.Services
{
    public sealed class AdMobService : MonoBehaviour
    {
        public static AdMobService Instance { get; private set; }
        public string Status { get; private set; } = "광고 준비 중";
        public string AdapterStatus { get; private set; } = "초기화 전";
        public bool Ready => initialized && !showing && ad != null && ad.CanShowAd();
        public bool PrivacyRequired => settings != null && !settings.useTestAds &&
            ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;
        AdMobSettings settings;
        LobbyController lobby;
        LobbyCatalog testCatalog;
        RewardedAd ad, activeAd;
        readonly ConcurrentQueue<Action> callbacks = new ConcurrentQueue<Action>();
        readonly Dictionary<string, AdRewardTransaction> pendingRewards = new Dictionary<string, AdRewardTransaction>();
        bool initializing, initialized, loading, showing, disposed;
        int loadRevision, initRevision;
        float loadedAt, loadDeadline, initDeadline, nextBind;
        CancellationToken activeToken;
        TaskCompletionSource<string> completion;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatic() { Instance = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (MobileGameFramework.UI.EditorPlayIsolation.Enabled) return;
            var config = Resources.Load<AdMobSettings>("AdMobSettings");
            if (Instance != null || config == null || !config.enableAds) return;
            new GameObject("AdMobService").AddComponent<AdMobService>();
        }

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void OnEnable()
        {
            if (!Application.isPlaying || (Instance != null && Instance != this)) return;
            Instance = this;
            settings = Resources.Load<AdMobSettings>("AdMobSettings");
            if (settings != null && settings.enableAds) InitializeAds();
        }

        void Dispatch(Action action) { if (!disposed) callbacks.Enqueue(action); }
        void Update()
        {
            while (callbacks.TryDequeue(out var action)) action();
            if (initializing && Time.realtimeSinceStartup > initDeadline)
            { initializing = false; initRevision++; SetStatus("광고 초기화 시간 초과 · 설정에서 재시도"); }
            if (Time.unscaledTime >= nextBind)
            {
                nextBind = Time.unscaledTime + .5f;
                var current = FindFirstObjectByType<LobbyController>();
                if (current != null && current.Progress != null && current != lobby) BindLobby(current);
            }
            if (loading && Time.realtimeSinceStartup > loadDeadline)
            { loadRevision++; loading = false; SetStatus("광고 로딩 시간 초과 · 설정에서 재시도"); }
            if (!showing && ad != null && Time.realtimeSinceStartup - loadedAt > 3300) LoadAd();
            if (completion != null && activeToken.IsCancellationRequested)
            {
                completion.TrySetCanceled();
                completion = null;
                // Native fullscreen ads cannot be closed by cancellation. Keep the show lock until closed.
            }
        }

        public void InitializeAds()
        {
            if (initializing || showing || disposed) return;
            if (initialized) { LoadAd(); return; }
            if (!settings.useTestAds && string.IsNullOrWhiteSpace(settings.RewardedId))
            { SetStatus("AdMob 광고 단위 ID 미설정"); return; }
            initializing = true;
            int revision = ++initRevision;
            initDeadline = Time.realtimeSinceStartup + 90;
            SetStatus("광고 동의 상태 확인 중");
            MobileAds.SetRequestConfiguration(new RequestConfiguration { TestDeviceIds = new List<string>(settings.testDeviceIds ?? Array.Empty<string>()) });
            // Official Google demo units do not need an AdMob account or a published UMP message.
            // Real ad units ALWAYS take the consent path below, including registered test devices.
            if (settings.useTestAds) { InitializeSdk(revision); return; }
            ConsentInformation.Update(new ConsentRequestParameters { TagForUnderAgeOfConsent = settings.underAgeOfConsent }, error => Dispatch(() => {
                if (revision != initRevision) return;
                if (error != null) { FinishConsent(error.Message, revision); return; }
                ConsentForm.LoadAndShowConsentFormIfRequired(formError => Dispatch(() => FinishConsent(formError?.Message, revision)));
            }));
        }

        void FinishConsent(string error, int revision)
        {
            if (revision != initRevision) return;
            if (!ConsentInformation.CanRequestAds())
            { initializing = false; SetStatus(error == null ? "광고 요청 동의 상태 확인 필요" : "광고 동의 확인 실패 · 설정에서 재시도"); return; }
            InitializeSdk(revision);
        }

        void InitializeSdk(int revision)
        {
            SetStatus("광고 네트워크 초기화 중");
            MobileAds.Initialize(result => Dispatch(() => {
                if (revision != initRevision) return;
                initializing = false;
                if (result == null) { SetStatus("광고 초기화 실패 · 설정에서 재시도"); return; }
                initialized = true;
                AdapterStatus = string.Join("\n", result.getAdapterStatusMap().Select(pair => pair.Key + ": " + pair.Value.InitializationState));
                LoadAd();
            }));
        }

        public void LoadAd()
        {
            if (!initialized || loading || showing || disposed) return;
            if (!settings.useTestAds && !ConsentInformation.CanRequestAds()) { SetStatus("광고 동의 상태 확인 필요"); return; }
            ad?.Destroy(); ad = null;
            loading = true; int revision = ++loadRevision;
            loadDeadline = Time.realtimeSinceStartup + settings.loadTimeoutSeconds;
            SetStatus("광고 불러오는 중");
            RewardedAd.Load(settings.RewardedId, new AdRequest(), (loaded, error) => {
                if (disposed) { loaded?.Destroy(); return; }
                Dispatch(() => {
                    if (revision != loadRevision) { loaded?.Destroy(); return; }
                    loading = false;
                    if (error != null || loaded == null)
                    { loaded?.Destroy(); SetStatus("광고를 불러오지 못했습니다 · 설정에서 재시도"); return; }
                    ad = loaded; loadedAt = Time.realtimeSinceStartup;
                    SetStatus(settings.useTestAds ? "테스트 광고 준비됨" : "광고 준비됨");
                });
            });
        }

        void BindLobby(LobbyController current)
        {
            if (testCatalog != null) Destroy(testCatalog);
            lobby = current;
            if (settings.includeDevelopmentProduct && settings.useTestAds && (Application.isEditor || Debug.isDebugBuild) &&
                !lobby.catalog.products.Any(p => p.id == "admob-test-heart") && lobby.catalog.cardPrefabs.Length > 0)
            {
                testCatalog = Instantiate(lobby.catalog);
                testCatalog.products = testCatalog.products.Concat(new[] { new ShopProduct {
                    id = "admob-test-heart", title = "테스트 광고 · 하트", description = "테스트 광고를 완료하면 하트 1개를 받습니다.",
                    section = "admob-test", method = PurchaseMethod.RewardedAd, rewardHearts = 1,
                    badge = "TEST", prefab = lobby.catalog.cardPrefabs[0]
                } }).ToArray();
                lobby.catalog = testCatalog;
            }
            foreach (var product in lobby.catalog.products.Where(p => p.method == PurchaseMethod.RewardedAd && !p.preview))
            {
                var owner = lobby;
                lobby.BindPurchaseAction(product.id, settings.useTestAds ? "테스트 광고 보기" : "광고 보기", token => Purchase(owner, product, token));
            }
            lobby.BindAdSettings(() => PrivacyRequired, ShowPrivacyOptions, ShowDiagnostics);
            RefreshAvailability();
        }

        Task<string> Purchase(LobbyController owner, ShopProduct product, CancellationToken token)
        {
            if (token.IsCancellationRequested) return Task.FromCanceled<string>(token);
            string key = owner.Progress.Data.playerId + ":" + product.id;
            if (pendingRewards.TryGetValue(key, out var pending))
            {
                string result = pending.Commit();
                if (result == null) pendingRewards.Remove(key);
                RefreshAvailability();
                return Task.FromResult(result);
            }
            if (!Ready) { if (!showing) LoadAd(); return Task.FromResult("광고가 아직 준비되지 않았습니다. 잠시 후 다시 시도해 주세요."); }
            var transaction = new AdRewardTransaction(owner.Progress, owner.hearts, product);
            var displayed = ad; ad = null; activeAd = displayed;
            string playerId = owner.Progress.Data.playerId;
            showing = true; activeToken = token;
            var source = new TaskCompletionSource<string>(); completion = source;
            bool earned = false, finished = false;
            string rewardError = null;
            SetStatus("광고 시청 중");
            Action finish = () => {
                if (finished) return;
                finished = true; showing = false;
                displayed.Destroy();
                activeAd = null;
                if (completion == source) completion = null;
                source.TrySetResult(earned ? rewardError : "광고를 끝까지 시청하지 않아 보상이 지급되지 않았습니다.");
                LoadAd();
            };
            displayed.OnAdFullScreenContentClosed += () => Dispatch(() => StartCoroutine(FinishAfterCallbacks(finish)));
            displayed.OnAdFullScreenContentFailed += error => Dispatch(() => {
                rewardError = "광고를 표시하지 못했습니다. 다시 시도해 주세요.";
                if (!earned) source.TrySetResult(rewardError);
                finish();
            });
            try
            {
                displayed.Show(reward => Dispatch(() => {
                    if (earned || finished || token.IsCancellationRequested || disposed || owner == null || owner.Progress.Data.playerId != playerId) return;
                    earned = true;
                    rewardError = transaction.Commit();
                    if (rewardError != null) pendingRewards[key] = transaction;
                }));
            }
            catch (Exception) { source.TrySetResult("광고를 표시하지 못했습니다."); finish(); }
            return source.Task;
        }

        IEnumerator FinishAfterCallbacks(Action finish)
        { yield return new WaitForSecondsRealtime(.5f); finish(); }

        void SetStatus(string value) { Status = value; RefreshAvailability(); }
        void RefreshAvailability()
        {
            if (lobby == null || lobby.Progress == null) return;
            foreach (var p in lobby.catalog.products.Where(p => p.method == PurchaseMethod.RewardedAd && !p.preview))
                lobby.SetPurchaseAvailability(p.id, !showing && (Ready || pendingRewards.ContainsKey(lobby.Progress.Data.playerId + ":" + p.id)) ? null : Status);
        }

        public void ShowPrivacyOptions()
        {
            if (showing || !PrivacyRequired) return;
            loadRevision++; loading = false; ad?.Destroy(); ad = null;
            SetStatus("광고 개인정보 선택 중");
            ConsentForm.ShowPrivacyOptionsForm(error => Dispatch(() => {
                if (ConsentInformation.CanRequestAds()) LoadAd();
                else SetStatus("광고 요청 동의 상태 확인 필요");
            }));
        }

        public void ShowDiagnostics()
        {
            if (lobby == null || showing) return;
            var window = lobby.popups.Open("광고 연결 상태", Status + "\n" + (settings.useTestAds ? "Google 테스트 광고 · 실제 미디에이션 검증 전" : "실제 광고 단위 · 테스트 기기 등록 확인") + "\n" + AdapterStatus);
            lobby.popups.BindConfirm(window, token => { InitializeAds(); return Task.FromResult<string>(null); }, "다시 준비");
            lobby.AddAdInspectorAction(window, OpenAdInspector);
        }

        public void OpenAdInspector()
        {
            if (!initialized || showing || !(Application.isEditor || Debug.isDebugBuild)) return;
            MobileAds.OpenAdInspector(error => Dispatch(() => { if (error != null) SetStatus("Ad Inspector: " + error.GetMessage()); }));
        }

        void OnDestroy()
        {
            if (Instance != this) return;
            disposed = true; loadRevision++;
            completion?.TrySetCanceled(); ad?.Destroy(); activeAd?.Destroy();
            if (testCatalog != null) Destroy(testCatalog);
            Instance = null;
        }
    }
}
