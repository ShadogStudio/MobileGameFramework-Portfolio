using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Threading;
using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MobileGameFramework.UI
{
    public sealed partial class LobbyController : MonoBehaviour
    {
        public PopupHost popups;
        public HeartRules hearts;
        public LobbyCatalog catalog;
        public PopupWindow profilePrefab, settingsPrefab;
        public Button profile, settings, heartButton, coinButton, start;
        public TMP_Text heartText, coinText, stageText;
        public Transform shopContent, rankingContent, eventContent;
        public AudioMixer mixer;
        public string musicParameter = "MusicVolume", effectsParameter = "EffectsVolume";
        public LocalProgress Progress { get; private set; }
        PopupWindow heartWindow;
        bool entering, failed;
        float nextTick;
        int lastOpenFrame = -1;
        AccountPresentation account;
        int accountRevision;
        readonly Dictionary<string, Func<CancellationToken, Task<string>>> accountActions = new Dictionary<string, Func<CancellationToken, Task<string>>>();
        readonly Dictionary<string, Func<CancellationToken, Task<string>>> eventActions = new Dictionary<string, Func<CancellationToken, Task<string>>>();
        readonly Dictionary<string, EventStatus> eventStates = new Dictionary<string, EventStatus>();
        readonly Dictionary<string, RankingPresentation> rankingStates = new Dictionary<string, RankingPresentation>();
        readonly Dictionary<string, Func<CancellationToken, Task<string>>> purchaseActions = new Dictionary<string, Func<CancellationToken, Task<string>>>();
        readonly Dictionary<string, string> storePrices = new Dictionary<string, string>();
        public void SetRankingPresentation(string id, RankingPresentation state)
        { rankingStates[id] = state; if (Progress != null) BuildRankings(); }
        public void BindPurchaseAction(string id, string verifiedPrice, Func<CancellationToken, Task<string>> handler)
        {
            if (handler == null) { purchaseActions.Remove(id); storePrices.Remove(id); }
            else { purchaseActions[id] = handler; storePrices[id] = verifiedPrice; }
            if (Progress != null) BuildShop();
        }

        public void SetAccountPresentation(AccountPresentation state)
        {
            accountRevision++;
            account = state;
            if (state == null || !state.connected || state.saveStatus == SaveStatus.Conflict) Progress?.DisableServerSave();
            foreach (var window in popups.Windows.ToArray())
            {
                var profileRows = window.GetComponent<ProfileRows>();
                if (profileRows != null) RefreshProfileAccount(profileRows);
                var settingsRows = window.GetComponent<SettingsRows>();
                if (settingsRows != null && settingsRows.account != null) settingsRows.account.gameObject.SetActive(account != null && settingsRows.allowAccount);
                if (window.title.text == "계정 관리") RenderAccount(window);
            }
        }
        public void BindAccountAction(string action, Func<CancellationToken, Task<string>> handler)
        { accountRevision++; if (handler == null) accountActions.Remove(action); else accountActions[action] = handler; }
        public void BindEventAction(string id, EventStatus state, Func<CancellationToken, Task<string>> handler)
        {
            eventStates[id] = state;
            if (handler == null) eventActions.Remove(id); else eventActions[id] = handler;
            RefreshEvents();
        }
        string AccountSummary()
        {
            if (account == null) return "기기 저장 · 게스트";
            string[] names = { "기기 저장", "서버 저장 중", "서버 저장 완료", "기기 저장 · 서버 저장 대기", "기기 저장 · 서버 저장 실패 · 재시도 필요", "저장 데이터 선택 필요" };
            string[] auth = { "", "로그인 중", "로그인 성공", "로그인 취소", "로그인 실패" };
            return (account.connected ? "연결됨 · " + account.accountLabel : "게스트") + "\n" + auth[(int)account.authentication] + " " + account.authenticationMessage + "\n" + names[(int)account.saveStatus] + "\n" + account.lastSync + (account.connected && account.saveStatus == SaveStatus.Saved ? "\n계정 연결 및 진행도 저장 완료" : "");
        }
        public void OpenAccount()
        {
            if (account == null || !CanOpen(true)) return;
            var w = popups.Open("계정 관리", AccountSummary());
            w.onResume = () => RenderAccount(w);
            RenderAccount(w);
        }
        public bool IsDeletionStatusVisible => popups != null && popups.Windows.Any(w => w != null && w.title.text == "계정 관리") && account?.deletionOperation == true;
        void RenderAccount(PopupWindow w)
        {
            w.SetMessage(AccountSummary());
            foreach (Transform child in w.content) if (child.name == "ActionRow") { child.gameObject.SetActive(false); Destroy(child.gameObject); }
            if (account == null) return;
            if (account.deletionOperation) {
                w.SetMessage(AccountSummary() + "\n" + account.deletionMessage);
                AccountActionRow(w, "deletion-status", "삭제 처리 상태 조회");
                if (account.deletionCanRetry) AccountActionRow(w, "deletion-retry", "동일 삭제 작업 재시도");
                if (account.deletionCanStartGuest) AccountActionRow(w, "deletion-start-guest", "새 진행도로 시작");
            }
            if (!account.connected && SupportedLoginMethods().Any())
                ActionButton(w, "계정 연결", () => OpenLoginMethods());
            if (account.saveStatus == SaveStatus.Pending || account.saveStatus == SaveStatus.Failed) AccountActionRow(w, "retry", "저장 재시도");
            if (account.saveStatus == SaveStatus.Conflict)
            {
                try {
                    var choice = account.captureDataChoice?.Invoke();
                    w.SetMessage(choice == null ? "진행도 비교 정보를 불러오지 못했습니다. 계정 상태를 다시 확인해 주세요." : choice.Overview);
                    if (choice != null) {
                        if (choice.CanUseDevice) AccountActionRow(w, "use-device", choice.DeviceButton);
                        AccountActionRow(w, "use-server", choice.ServerButton);
                    }
                } catch { w.SetMessage("진행도 비교 정보를 읽지 못했습니다. 기존 저장은 변경하지 않았습니다."); }
            }
            if (account.connected)
            {
                AccountActionRow(w, "logout", "로그아웃");
                ActionButton(w, "계정 전환", () => OpenLoginMethods(true));
                AccountActionRow(w, "reauthenticate", "본인 재확인");
                if (account.canSafelyUnlink) AccountActionRow(w, "unlink", "연결 해제");
                AccountActionRow(w, "delete", "계정 삭제");
            }
        }
        void OpenLoginMethods(bool switching = false)
        {
            if (account == null || !CanOpen(true)) return;
            var w = popups.Open(switching ? "계정 전환" : "로그인 방법", "서버 저장 완료 후 대상 계정으로 연결합니다.");
            w.onResume = () => RenderLoginMethods(w, switching);
            RenderLoginMethods(w, switching);
        }
        void RenderLoginMethods(PopupWindow w, bool switching = false)
        {
            w.SetMessage(AccountSummary());
            foreach (Transform child in w.content) if (child.name == "ActionRow") { child.gameObject.SetActive(false); Destroy(child.gameObject); }
            if (account != null && account.connected && !switching) { ActionButton(w, "계정 관리", OpenAccount); return; }
            foreach (var method in SupportedLoginMethods())
            {
                var button = AccountActionRow(w, (switching ? "switch:" : "connect:") + method.id, method.label);
                if (button != null && method.logo != null)
                {
                    var icon = new GameObject("ProviderLogo", typeof(RectTransform), typeof(Image));
                    icon.transform.SetParent(button.transform, false);
                    var rect = (RectTransform)icon.transform; rect.anchorMin = rect.anchorMax = new Vector2(0, .5f); rect.pivot = new Vector2(0, .5f); rect.anchoredPosition = new Vector2(16, 0); rect.sizeDelta = new Vector2(52, 52);
                    var image = icon.GetComponent<Image>(); image.sprite = method.logo; image.preserveAspect = true; image.raycastTarget = false;
                    button.GetComponentInChildren<TMP_Text>().rectTransform.offsetMin = new Vector2(80, 8);
                }
            }
        }
        IEnumerable<LoginMethodPresentation> SupportedLoginMethods()
        {
            if (account == null) return Enumerable.Empty<LoginMethodPresentation>();
            var methods = account.providers.Length > 0 ? account.providers : account.loginMethods.Select(m => new LoginMethodPresentation { id = m, label = m });
            return methods.Where(m => m != null && accountActions.ContainsKey("connect:" + m.id));
        }
        Button AccountActionRow(PopupWindow w, string action, string label)
        {
            if (!accountActions.TryGetValue(action, out var handler)) return null;
            int revision = accountRevision;
            return ActionButton(w, label, () => {
                if (!CanOpen(true)) return;
                bool selectingData = action == "use-device" || action == "use-server";
                string reviewedGuest = action == "deletion-start-guest" ? JsonUtility.ToJson(Progress.Data) : null;
                AccountDataChoice reviewed = null;
                if (selectingData) {
                    try { reviewed = account?.captureDataChoice?.Invoke(); } catch { }
                    if (reviewed == null || (action == "use-device" && !reviewed.CanUseDevice)) {
                        popups.Open("진행도 확인 필요", "선택 정보를 다시 불러와 주세요. 기존 저장은 변경하지 않았습니다."); return;
                    }
                }
                string explanation = action == "delete" ? "계정과 서버 저장 데이터 삭제를 요청합니다. 완료 후 되돌릴 수 없습니다. 기기 진행도·설정·결제 원장은 보존됩니다. 창을 닫아도 접수된 서버 작업은 취소되지 않으며 계정 관리에서 상태를 조회할 수 있습니다." :
                    action.StartsWith("switch:", StringComparison.Ordinal) ? "현재 진행도를 서버에 저장한 뒤 계정을 선택합니다. 저장 실패 시 전환을 보류합니다. 다른 계정 연결이 완료되면 이전 계정의 로컬 진행도를 지우고 대상 계정의 서버 진행도를 사용합니다. 기기 설정과 결제 중복 방지 원장은 유지합니다." :
                    action == "logout" ? "로그아웃하면 서버 자동 저장을 중지합니다. 아직 서버에 저장되지 않은 변경은 이 기기에 남습니다." :
                    action == "reauthenticate" ? "현재 로그인한 계정과 같은 계정으로 본인 여부를 다시 확인합니다. 진행도는 변경하지 않습니다." : label + " 작업을 진행할까요?";
                if (reviewed != null) explanation = reviewed.Confirmation(action == "use-server");
                if (reviewedGuest != null) explanation = "삭제 완료된 계정의 활성 진행도를 새 게스트 진행도로 바꿉니다.\n현재 스테이지 " + Progress.Data.stage + " · 코인 " + Progress.Data.coins + " · 하트 " + Progress.Data.hearts +
                    "\n아이템 " + Progress.Data.inventory.Count + "종 · 이벤트 기록 " + Progress.Data.eventClaims.Count + "회차\n이 데이터는 별도 복구본으로 보관되며 새 계정으로 합산하거나 자동 이전하지 않습니다. 기기 설정·결제 중복 방지 원장·삭제 완료 기록은 유지합니다.";
                var confirm = popups.Open(label, explanation);
                popups.BindConfirm(confirm, token => {
                    if (revision != accountRevision || !AccountActionAvailable(action) ||
                        !accountActions.TryGetValue(action, out var current) || current != handler)
                        return Task.FromResult("계정 상태가 변경되었습니다. 이전 창으로 돌아가 현재 상태를 확인한 뒤 다시 시도해 주세요.");
                    if (reviewed != null && !reviewed.Matches(Progress))
                        return Task.FromResult("확인 중 기기 진행도가 변경되었습니다. 이전 창에서 최신 내용과 교체 결과를 다시 확인해 주세요. 저장은 변경하지 않았습니다.");
                    if (reviewedGuest != null && reviewedGuest != JsonUtility.ToJson(Progress.Data))
                        return Task.FromResult("확인 중 진행도가 변경되었습니다. 다시 확인해 주세요.");
                    return current(token);
                }, label: reviewed?.ConfirmLabel(action == "use-server") ?? "확인", timeoutSeconds: selectingData ? 60 : action == "delete" || action.StartsWith("deletion-", StringComparison.Ordinal) || action.StartsWith("switch:", StringComparison.Ordinal) || action.StartsWith("connect:", StringComparison.Ordinal) ? 180 : 20);
            });
        }
        bool AccountActionAvailable(string action)
        {
            if (account == null) return false;
            if (action == "deletion-status") return account.deletionOperation;
            if (action == "deletion-retry") return account.deletionCanRetry;
            if (action == "deletion-start-guest") return account.deletionCanStartGuest;
            if (action.StartsWith("connect:", StringComparison.Ordinal))
                return !account.connected && SupportedLoginMethods().Any(m => "connect:" + m.id == action);
            if (action.StartsWith("switch:", StringComparison.Ordinal))
                return account.connected && SupportedLoginMethods().Any(m => "switch:" + m.id == action);
            if (action == "use-device" || action == "use-server") return account.saveStatus == SaveStatus.Conflict;
            if (action == "retry") return account.saveStatus == SaveStatus.Pending || account.saveStatus == SaveStatus.Failed;
            if (action == "unlink") return account.connected && account.canSafelyUnlink;
            return account.connected;
        }

        void Start()
        {
            try
            {
                var error = catalog.Validate();
                if (error != null) throw new InvalidOperationException(error);
                Progress = StageSession.TakeReturnedProgress() ?? new LocalProgress(hearts, EditorPlayIsolation.ProgressPath ?? Path.Combine(Application.persistentDataPath, "framework-progress-v1.json"));
                Progress.Changed += Refresh;
                profile.onClick.AddListener(OpenProfile);
                settings.onClick.AddListener(OpenSettings);
                heartButton.onClick.AddListener(OpenHearts);
                coinButton.onClick.AddListener(OpenCoins);
                start.onClick.AddListener(StartStage);
                BuildShop(); BuildRankings(); BuildEvents(); ApplyAudio(); Refresh();
            }
            catch (Exception e) { failed = true; start.interactable = false; popups.Open("초기화 오류", e.Message); }
        }
        void OnDestroy() { if (Progress != null) { Progress.Changed -= Refresh; Progress.ServerSaveChanged -= OnServerSaveChanged; } }
        void Update()
        {
            if (failed || Progress == null) return;
            if (storageBlocked) { ShowStorageRecovery(); return; }
            if (Time.unscaledTime < nextTick) return;
            nextTick = Time.unscaledTime + 1;
            if (RecoverOrPrompt()) Refresh();
        }
        bool CanOpen(bool allowTransition = false)
        {
            if (!allowTransition && Progress != null && Progress.AccountTransitionLocked) return false;
            if (entering || popups.IsBusy || lastOpenFrame == Time.frameCount) return false;
            lastOpenFrame = Time.frameCount; return true;
        }
        public void Refresh()
        {
            heartButton.gameObject.SetActive(hearts.enabledHearts);
            heartText.text = Progress.HeartLabel(LocalProgress.UtcNow);
            coinText.text = Progress.Data.coins.ToString("N0");
            stageText.text = "스테이지 " + Progress.Data.stage;
            foreach (var window in popups.Windows)
            {
                var rows = window.GetComponent<ProfileRows>();
                if (rows != null) RefreshProfileAccount(rows);
            }
            if (heartWindow != null) heartWindow.SetMessage(HeartMessage());
            RefreshInventory();
            RefreshCommerce();
            RefreshEvents();
        }
        string HeartMessage() => "현재 " + Progress.HeartLabel(LocalProgress.UtcNow) + "\n시작 비용: " + hearts.startCost + "개\n" + (hearts.recover ? "시간이 지나면 자동으로 회복됩니다." : "시간 회복을 사용하지 않습니다.") + "\n충전 후 시작 버튼을 눌러 주세요.";
        public void OpenHearts()
        {
            if (!CanOpen()) return;
            heartWindow = popups.Open("하트 충전", HeartMessage());
            if (storageBlocked) ActionButton(heartWindow, "기기 저장 재시도", () => { storageRecoveryShown = false; ShowStorageRecovery(); });
            foreach (var product in catalog.products.Where(p => p.available && p.rewardHearts > 0 && (p.method == PurchaseMethod.Free || p.method == PurchaseMethod.Coins || purchaseActions.ContainsKey(p.id))))
                ProductActionRow(heartWindow, product);
        }
        public void OpenProfile()
        {
            if (!CanOpen(true)) return;
            var window = popups.Open("프로필", "", profilePrefab);
            var rows = window.GetComponent<ProfileRows>();
            rows.nickname.text = Progress.Data.nickname;
            rows.playerId.text = Progress.Data.playerId;
            rows.stage.text = "현재 스테이지 " + Progress.Data.stage;
            rows.storage.text = "기기 저장 · 게스트\n앱 삭제·기기 변경 시 진행도가 사라질 수 있습니다.";
            RefreshProfileAccount(rows);
            if (rows.account != null && rows.allowAccount) rows.account.onClick.AddListener(() => { if (account != null && (account.connected || account.deletionOperation)) OpenAccount(); else OpenLoginMethods(); });
            window.onResume = () => RefreshProfileAccount(rows);
            rows.copy.onClick.AddListener(() => GUIUtility.systemCopyBuffer = Progress.Data.playerId);
            ActionButton(window, "보유 아이템", OpenInventory);
        }
        public void OpenSettings()
        {
            if (!CanOpen()) return;
            var window = popups.Open("설정", "", settingsPrefab);
            var rows = window.GetComponent<SettingsRows>();
            rows.music.SetValueWithoutNotify(Progress.Data.music);
            rows.effects.SetValueWithoutNotify(Progress.Data.effects);
            rows.vibration.SetIsOnWithoutNotify(Progress.Data.vibration);
            if (rows.music.gameObject.activeInHierarchy) rows.music.onValueChanged.AddListener(v => SaveSetting(window, d => d.music = v));
            if (rows.effects.gameObject.activeInHierarchy) rows.effects.onValueChanged.AddListener(v => SaveSetting(window, d => d.effects = v));
            if (rows.vibration.gameObject.activeInHierarchy) rows.vibration.onValueChanged.AddListener(v => SaveSetting(window, d => d.vibration = v));
            rows.version.text = "버전 " + Application.version;
            if (rows.account != null)
            {
                rows.account.gameObject.SetActive(account != null && rows.allowAccount);
                if (rows.allowAccount) rows.account.onClick.AddListener(OpenAccount);
            }
            Link(rows.help, catalog.helpUrl); Link(rows.contact, catalog.contactUrl);
            Link(rows.terms, catalog.termsUrl); Link(rows.privacy, catalog.privacyUrl);
            AddAdSettings(window);
        }
        void SaveSetting(PopupWindow window, Action<PlayerProgress> action)
        {
            try { Progress.Commit(action); ApplyAudio(); }
            catch
            {
                var rows = window.GetComponent<SettingsRows>();
                rows.music.SetValueWithoutNotify(Progress.Data.music); rows.effects.SetValueWithoutNotify(Progress.Data.effects); rows.vibration.SetIsOnWithoutNotify(Progress.Data.vibration);
                window.SetMessage("설정을 저장하지 못했습니다. 다시 시도해 주세요.");
            }
        }
        void ApplyAudio()
        {
            foreach (var source in FindObjectsByType<SettingsAudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None)) source.Apply(Progress.Data);
            if (mixer == null) return;
            mixer.SetFloat(musicParameter, Progress.Data.music <= 0 ? -80 : Mathf.Log10(Progress.Data.music) * 20);
            mixer.SetFloat(effectsParameter, Progress.Data.effects <= 0 ? -80 : Mathf.Log10(Progress.Data.effects) * 20);
        }
        public void Vibrate() { if (Progress != null && Progress.Data.vibration) Handheld.Vibrate(); }
        static void Link(Button button, string url)
        {
            bool valid = Uri.TryCreate(url, UriKind.Absolute, out var uri) && (uri.Scheme == "https" || uri.Scheme == "mailto");
            bool visible = valid && button.gameObject.activeSelf;
            button.gameObject.SetActive(visible);
            if (visible) button.onClick.AddListener(() => Application.OpenURL(url));
        }
        public void StartStage()
        {
            if (failed || entering || !CanOpen()) return;
            if (storageBlocked) { storageRecoveryShown = false; ShowStorageRecovery(); return; }
            if (!RecoverOrPrompt()) return;
            if (Progress.CheckStart() != null) { lastOpenFrame = -1; OpenHearts(); return; }
            int index = Progress.Data.stage - 1;
            if (index >= catalog.stageScenes.Length || string.IsNullOrWhiteSpace(catalog.stageScenes[index]))
            { popups.Open("플레이 준비 중", "새로운 스테이지를 준비하고 있어요. 하트는 차감되지 않았습니다."); return; }
            string scene = catalog.stageScenes[index];
            if (Path.GetFileNameWithoutExtension(scene) == gameObject.scene.name || !Application.CanStreamedLevelBeLoaded(scene))
            { popups.Open("진입 실패", "플레이를 불러올 수 없습니다. 잠시 후 다시 시도해 주세요. 하트는 차감되지 않았습니다."); return; }
            StartCoroutine(EnterStage(scene));
        }
        IEnumerator EnterStage(string scene)
        {
            entering = true; start.interactable = false;
            var loading = popups.Open("불러오는 중", "플레이를 준비하고 있습니다.");
            popups.NavigationLocked = true;
            loading.close.interactable = loading.cancel.interactable = popups.backdrop.interactable = false;
            AsyncOperation operation = null;
            string error = null;
            // Additive loading briefly keeps both scenes alive. Let the incoming
            // scene own input; restore this scene's EventSystem if entry fails.
            var previousInput = UnityEngine.EventSystems.EventSystem.current;
            bool suspendedInput = previousInput != null && previousInput.gameObject.scene == gameObject.scene && previousInput.enabled;
            if (suspendedInput) previousInput.enabled = false;
            try { operation = SceneManager.LoadSceneAsync(scene, LoadSceneMode.Additive); }
            catch (Exception e) { error = e.Message; }
            if (operation != null) yield return operation;
            var target = SceneManager.GetSceneByName(Path.GetFileNameWithoutExtension(scene));
            if (operation == null || !target.IsValid() || !target.isLoaded) error = error ?? "씬을 불러오지 못했습니다.";
            if (error == null)
            {
                try { Progress.ConsumeStart(); }
                catch { error = "진행도를 저장하지 못했습니다. 하트는 차감되지 않았습니다."; }
            }
            if (error != null)
            {
                if (target.IsValid() && target.isLoaded) yield return SceneManager.UnloadSceneAsync(target);
                if (suspendedInput && previousInput != null) previousInput.enabled = true;
                loading.SetMessage(error);
                loading.close.interactable = loading.cancel.interactable = popups.backdrop.interactable = true;
                popups.NavigationLocked = false; entering = false; start.interactable = true; yield break;
            }
            var session = new GameObject("StageSession").AddComponent<StageSession>();
            session.Initialize(Progress);
            SceneManager.SetActiveScene(target);
            SceneManager.UnloadSceneAsync(gameObject.scene);
        }
        public string TryPurchase(ShopProduct product)
        {
            string unavailable = PurchaseUnavailable(product);
            if (unavailable != null) return unavailable;
            if (!product.available) return "판매하지 않는 상품입니다.";
            if (product.method == PurchaseMethod.RewardedAd || product.method == PurchaseMethod.InAppPurchase) return "광고·결제 서비스가 연결되지 않았습니다.";
            var record = Progress.Data.purchases.Find(p => p.id == product.id);
            if (product.purchaseLimit > 0 && record != null && record.count >= product.purchaseLimit) return "구매 횟수를 모두 사용했습니다.";
            if (record != null && LocalProgress.UtcNow - record.lastUtc < product.cooldownSeconds) return "다음 구매까지 기다려 주세요.";
            int cost = product.method == PurchaseMethod.Coins ? product.coinCost : 0;
            if (Progress.Data.coins < cost) return "코인이 부족합니다.";
            string error = Progress.CheckReward(product.rewardHearts, Math.Max(0, product.rewardCoins - cost));
            if (error != null) return error;
            Progress.Commit(d => {
                d.coins = checked(d.coins - cost + product.rewardCoins);
                d.hearts = checked(d.hearts + product.rewardHearts);
                foreach (var item in product.items)
                {
                    var owned = d.inventory.Find(i => i.id == item.id);
                    if (owned == null) d.inventory.Add(new ItemAmount { id = item.id, quantity = item.quantity });
                    else owned.quantity = checked(owned.quantity + item.quantity);
                }
                if (d.hearts >= hearts.maximum) d.nextRecoveryUtc = 0;
                var purchase = d.purchases.Find(p => p.id == product.id);
                if (purchase == null) { purchase = new PurchaseRecord { id = product.id }; d.purchases.Add(purchase); }
                purchase.count = checked(purchase.count + 1); purchase.lastUtc = LocalProgress.UtcNow;
            });
            return null;
        }
        void OpenPurchase(ShopProduct product)
        {
            if (!CanOpen()) return;
            var window = popups.Open(product.title, product.description + "\n" + Rewards(product) + "\n" + Price(product) + "\n" + PurchaseUnavailable(product));
            if (product.preview) return;
            string confirmedProduct = JsonUtility.ToJson(product);
            string confirmedPrice = Price(product);
            if (product.method == PurchaseMethod.Coins && Progress.Data.coins < product.coinCost)
                ActionButton(window, "코인 획득 방법", OpenCoins);
            popups.BindConfirm(window, token => {
                if (confirmedProduct != JsonUtility.ToJson(product) || confirmedPrice != Price(product))
                    return Task.FromResult("상품 정보나 가격이 변경되었습니다. 창을 닫고 변경된 내용을 다시 확인해 주세요.");
                string error = PurchaseUnavailable(product);
                if (error != null) return Task.FromResult(error);
                if (purchaseActions.TryGetValue(product.id, out var handler)) return handler(token);
                return Task.FromResult(TryPurchase(product));
            }, product.method == PurchaseMethod.RewardedAd ? "광고 보기" : "구매",
                timeoutSeconds: product.method == PurchaseMethod.RewardedAd ? 180 : 20);
        }
        string Price(ShopProduct p) => storePrices.TryGetValue(p.id, out var actual) ? actual : p.method == PurchaseMethod.Free ? "무료" : p.method == PurchaseMethod.Coins ? p.coinCost + " 코인" : p.method == PurchaseMethod.RewardedAd ? "광고 · 미연결" : "스토어 · 미연결";
        static string Rewards(ShopProduct p) => string.Join(" / ", new[] { p.rewardHearts > 0 ? "하트 " + p.rewardHearts : null, p.rewardCoins > 0 ? "코인 " + p.rewardCoins : null }.Where(x => x != null).Concat(p.items.Select(i => i.id + " " + i.quantity)));
        static void Clear(Transform parent) { foreach (Transform child in parent) { child.gameObject.SetActive(false); Destroy(child.gameObject); } }
        public void BuildShop()
        {
            Clear(shopContent);
            productViews.Clear();
            foreach (var section in catalog.products.Where(p => p.available).GroupBy(p => p.section).OrderBy(g => {
                int index = Array.FindIndex(catalog.sections, s => s.id == g.Key); return index < 0 ? int.MaxValue : index;
            }))
            {
                var config = catalog.sections.FirstOrDefault(s => s.id == section.Key);
                if (!string.IsNullOrEmpty(section.Key)) TextRow(shopContent, config != null ? config.title : section.Key);
                var area = new GameObject("Section_" + section.Key, typeof(RectTransform), typeof(ShopSectionLayout));
                area.transform.SetParent(shopContent, false);
                var layout = area.GetComponent<ShopSectionLayout>();
                layout.portraitColumns = config != null ? config.portraitColumns : 1;
                layout.landscapeColumns = config != null ? config.landscapeColumns : 1;
                layout.spacing = config != null ? config.spacing : 16;
                foreach (var p in section)
                {
                    var card = Instantiate(p.prefab, area.transform);
                    card.columnSpan = p.columnSpan; card.newRow = p.newRow;
                    card.title.text = p.title; card.rewards.text = Rewards(p); card.price.text = Price(p);
                    if (p.icon != null) card.icon.sprite = p.icon;
                    if (p.backgroundSprite != null) card.background.sprite = p.backgroundSprite;
                    card.background.color = p.background;
                    if (card.badge != null) { card.badge.text = p.badge; card.badge.gameObject.SetActive(!string.IsNullOrEmpty(p.badge)); }
                    productViews.Add(card, p);
                    card.buy.onClick.AddListener(() => OpenPurchase(p));
                }
            }
            if (!catalog.products.Any(p => p.available)) TextRow(shopContent, "등록된 상품이 없습니다.");
            RefreshCommerce();
        }
        public void BuildRankings()
        {
            Clear(rankingContent);
            foreach (var list in catalog.rankings)
            {
                rankingStates.TryGetValue(list.id, out var live);
                var region = new GameObject("Ranking_" + list.id, typeof(RectTransform), typeof(VerticalLayoutGroup));
                region.transform.SetParent(rankingContent, false);
                var group = region.GetComponent<VerticalLayoutGroup>(); group.spacing = 12; group.childControlWidth = group.childControlHeight = true; group.childForceExpandWidth = true; group.childForceExpandHeight = false;
                var target = region.transform;
                bool preview = live == null && list.preview;
                TextRow(target, list.title + (preview ? " · 미리보기" : ""));
                if (live?.refresh != null) {
                    var button = Instantiate(popups.defaultWindow.cancel, target);
                    button.name = "RefreshRanking";
                    button.gameObject.SetActive(true);
                    button.onClick = new Button.ButtonClickedEvent();
                    button.GetComponentInChildren<TMP_Text>().text = "새로고침";
                    button.onClick.AddListener(() => live.refresh());
                    button.interactable = live.status != RankingStatus.Loading;
                }
                if (live != null && live.status != RankingStatus.Ready)
                {
                    string[] states = { "불러오는 중", "", "기록 없음", "아직 참가하지 않았습니다.", "갱신 실패 · 다시 시도해 주세요.", "계정 연결이 필요합니다.", "랭킹 연결 준비 중" };
                    TextRow(target, states[(int)live.status] + "\n" + live.message);
                    if (live.status == RankingStatus.NoRecord) Instantiate(list.playerPrefab, target).Bind(null, true);
                    continue;
                }
                var entries = (live != null ? live.entries : preview ? list.entries : null) ?? Array.Empty<RankingEntry>();
                var ownRecord = live != null ? live.ownRecord : preview ? list.ownRecord : null;
                string playerId = preview ? list.previewPlayerId : live?.localPlayerId ?? Progress.Data.playerId;
                bool knownPlayer = !string.IsNullOrWhiteSpace(playerId);
                if (ownRecord != null && (!knownPlayer || ownRecord.playerId != playerId || ownRecord.rank < 1)) ownRecord = null;
                bool ownVisible = false;
                var seenPlayers = new HashSet<string>();
                var visibleEntries = entries.Where(e => e != null && e.rank >= 1 && e.rank <= 10 &&
                    (string.IsNullOrWhiteSpace(e.playerId) || seenPlayers.Add(e.playerId))).Take(10).ToArray();
                foreach (var entry in visibleEntries)
                {
                    bool own = knownPlayer && entry.playerId == playerId;
                    ownVisible |= own;
                    var style = list.styles.FirstOrDefault(s => s.rank == entry.rank && s.prefab != null);
                    // Own-player identity takes precedence until a game supplies another styling policy.
                    var prefab = own ? list.playerPrefab : style != null ? style.prefab : list.otherPrefab;
                    Instantiate(prefab, target).Bind(entry, own);
                }
                if (visibleEntries.Length == 0) TextRow(target, "기록 없음");
                if (!ownVisible) Instantiate(list.playerPrefab, target).Bind(ownRecord, true);
                if (live != null && !string.IsNullOrEmpty(live.message)) TextRow(target, live.message);
            }
            if (catalog.rankings.Length == 0) TextRow(rankingContent, "연결된 랭킹이 없습니다.");
        }
        public void BuildEvents()
        {
            Clear(eventContent);
            eventViews.Clear();
            var events = runtimeEvents ?? catalog.events;
            // Hide only the view; GameEventService continues polling independently.
            eventContent.gameObject.SetActive(events.Length > 0);
            if (events.Length == 0) return;
            foreach (var data in events)
            {
                var view = Instantiate(data.buttonPrefab, eventContent);
                view.SetText(data.title);
                if (data.icon != null) view.SetIcon(data.icon);
                eventViews[view] = data;
                view.Button.onClick.AddListener(() => OpenEvent(data));
            }
            RefreshEvents();
        }
        static string EventLabel(EventStatus status) => new[] { "진행 전", "진행 중", "수령 가능", "수령 완료", "종료" }[(int)status];
        void TextRow(Transform parent, string text)
        {
            var row = Instantiate(popups.defaultWindow.message, parent);
            row.text = text; row.color = Color.white; row.gameObject.SetActive(true);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 76;
        }
        Button ActionButton(PopupWindow window, string label, UnityEngine.Events.UnityAction action)
        {
            var button = Instantiate(window.cancel, window.content);
            button.name = "ActionRow"; button.onClick = new Button.ButtonClickedEvent();
            button.GetComponentInChildren<TMP_Text>().text = label;
            button.onClick.AddListener(action);
            return button;
        }
    }
}

