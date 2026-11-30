using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Firebase;
using Firebase.Auth;
using MobileGameFramework.UI;
using UnityEngine;

namespace MobileGameFramework.Services
{
    // Authentication never enables autosave: EOS must first read/resolve the remote save.
    public sealed class FirebaseAccountService : MonoBehaviour
    {
        public static FirebaseAccountService Instance { get; private set; }
        public FirebaseUser User => auth?.CurrentUser;
        public event Action<FirebaseUser> SessionChanged;
        FirebaseAuth auth;
        AccountSettings settings;
        LobbyController lobby;
        Task initialization;
        TaskCompletionSource<string> googleResult;
        bool busy, disposed;
        volatile bool authStateDirty;
        string publishedUid;
        float nextBind;
        string message = "Google 또는 Apple 계정으로 로그인할 수 있습니다.";
        AuthenticationStatus status;
        AccountDeletionWorkflow deletion;
        LocalProgress deletionLockedProgress;
        bool applicationPaused;
        bool deletionRecoveryPending;
        public bool DeletionBlocks(string owner) => deletion == null || deletion.Blocks(owner);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatic() => Instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (MobileGameFramework.UI.EditorPlayIsolation.Enabled) return;
            var config = Resources.Load<AccountSettings>("AccountSettings");
            if (Instance == null && config != null)
                new GameObject("FirebaseAccountService").AddComponent<FirebaseAccountService>();
        }

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            settings = Resources.Load<AccountSettings>("AccountSettings");
            deletion = new AccountDeletionWorkflow(new DeletionSecureStore(), new AccountDeletionClient());
            deletionRecoveryPending = deletion.HasOperation;
            deletion.Changed += DeletionChanged;
            GoogleSignInManager.OnSignInSuccess += GoogleSuccess;
            GoogleSignInManager.OnSignInError += GoogleError;
            gameObject.AddComponent<EosCloudSaveService>();
        }

        async void Start()
        {
            // Firebase owns persistence; never store a second copy of its tokens.
            if (!settings.enableLogin || Application.isEditor || (Application.platform != RuntimePlatform.Android && Application.platform != RuntimePlatform.IPhonePlayer)) return;
            busy = true;
            status = AuthenticationStatus.SigningIn;
            message = "이전 로그인 상태를 확인하고 있습니다.";
            try {
                if (deletion.StorageFault) { message = deletion.Message; return; }
                await EnsureInitialized();
                if (deletion.Blocks(User?.UserId)) auth.SignOut();
                if (disposed) return;
                status = User == null ? AuthenticationStatus.Idle : AuthenticationStatus.Connected;
                message = User == null ? "Google 또는 Apple 계정으로 로그인할 수 있습니다." : "이전 로그인 계정을 복원했습니다. 서버 진행도를 확인합니다.";
            }
            catch (Exception) {
                if (disposed) return;
                status = AuthenticationStatus.Failed;
                message = "로그인 상태를 확인하지 못했습니다. 기기 진행도를 유지하며 다시 로그인할 수 있습니다.";
            }
            finally {
                busy = false;
                if (!disposed) { Present(); PublishSession(); }
            }
        }

        void AuthStateChanged(object sender, EventArgs args) => authStateDirty = true;

        void PublishSession()
        {
            authStateDirty = false;
            string current = User?.UserId;
            if (publishedUid == current) return;
            publishedUid = current;
            SessionChanged?.Invoke(DeletionBlocks(current) ? null : User);
        }

        void Update()
        {
            if (!applicationPaused && !Application.isEditor && (deletionRecoveryPending || (lobby != null && lobby.IsDeletionStatusVisible)) && deletion.ShouldPoll && settings.enableAccountDeletion) {
                deletionRecoveryPending = false;
                _ = deletion.Query();
            }
            // SDK callbacks may arrive off the Unity thread. Reconcile here.
            if (authStateDirty && !busy && !disposed) {
                if (publishedUid != User?.UserId) {
                    status = User == null ? AuthenticationStatus.Idle : AuthenticationStatus.Connected;
                    message = User == null ? "로그인이 해제되었습니다. 기기 진행도는 유지됩니다." : "로그인 계정을 확인했습니다. 서버 진행도를 확인합니다.";
                    Present();
                }
                PublishSession();
            }
            if (Time.unscaledTime < nextBind) return;
            nextBind = Time.unscaledTime + .5f;
            var current = FindFirstObjectByType<LobbyController>();
            if (current == null || current.Progress == null || current == lobby) return;
            lobby = current;
            lobby.BindAccountAction("connect:google", token => SignIn("google", token));
            lobby.BindAccountAction("connect:apple", token => SignIn("apple", token));
            lobby.BindAccountAction("logout", SignOut);
            lobby.BindAccountAction("switch:google", token => SignIn("google", token));
            lobby.BindAccountAction("switch:apple", token => SignIn("apple", token));
            lobby.BindAccountAction("reauthenticate", Reauthenticate);
            lobby.BindAccountAction("delete", DeleteAccount);
            lobby.BindAccountAction("deletion-status", _ => QueryDeletion());
            lobby.BindAccountAction("deletion-retry", _ => RetryDeletion());
            lobby.BindAccountAction("deletion-start-guest", StartGuestAfterDeletion);
            DeletionChanged();
            Present();
        }

        void OnApplicationPause(bool paused) { applicationPaused = paused; if (!paused) deletionRecoveryPending = true; }
        Task<string> QueryDeletion() => settings.enableAccountDeletion ? deletion.Query() : Task.FromResult("실제 삭제 서버 연결은 비활성 상태입니다.");
        Task<string> RetryDeletion() => settings.enableAccountDeletion ? deletion.Retry() : Task.FromResult("실제 삭제 서버 연결은 비활성 상태입니다.");
        Task<string> StartGuestAfterDeletion(CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            var progress = lobby?.Progress;
            if (User != null || progress == null || !deletion.CanStartGuest(progress.Data.cloudOwner))
                return Task.FromResult("해당 계정의 삭제 완료를 확인한 뒤 다시 시도해 주세요.");
            try {
                progress.StartGuestAfterDeletion(progress.Data.cloudOwner, JsonUtility.ToJson(progress.Data));
                deletionLockedProgress = null;
                message = "새 기기 진행도를 시작했습니다. 이전 계정 데이터는 별도 보관되며 자동으로 이전하지 않습니다.";
                Present();
                return Task.FromResult<string>(null);
            } catch (Exception) { return Task.FromResult("새 진행도 저장을 완료하지 못했습니다. 기존 자료는 보존됩니다. 다시 확인한 뒤 시도해 주세요."); }
        }
        void DeletionChanged()
        {
            if (disposed) return;
            var progress = lobby?.Progress;
            if (progress != null && (deletion.Blocks(progress.Data.cloudOwner) || deletion.Blocks(User?.UserId))) {
                progress.DisableServerSave(); progress.LockAccountTransition(); deletionLockedProgress = progress;
            } else if (deletionLockedProgress != null) {
                deletionLockedProgress.CancelAccountSwitch(); deletionLockedProgress = null;
            }
            Present();
        }

        public LoginMethodPresentation[] LoginMethods()
        {
            var providers = new List<LoginMethodPresentation>();
            bool mobile = settings.enableLogin && !Application.isEditor && (Application.platform == RuntimePlatform.Android || Application.platform == RuntimePlatform.IPhonePlayer);
            if (mobile && settings.googleEnabled)
                providers.Add(new LoginMethodPresentation { id = "google", label = "Google로 로그인" });
            if (mobile && settings.CanUseApple(Application.platform))
                providers.Add(new LoginMethodPresentation { id = "apple", label = "Apple로 로그인" });
            return providers.ToArray();
        }
        void Present()
        {
            if (disposed || lobby == null) return;
            lobby.SetAccountPresentation(new AccountPresentation {
                connected = User != null, accountLabel = AccountLabel,
                providers = LoginMethods(), authentication = status,
                authenticationMessage = Application.isEditor ? "Google·Apple 로그인은 모바일 기기에서 테스트해 주세요." : message,
                saveStatus = SaveStatus.DeviceOnly, canSafelyUnlink = false
                , deletionMessage = deletion?.Message, deletionOperation = deletion?.HasOperation == true || deletion?.StorageFault == true,
                deletionCanQuery = deletion?.CanQuery == true, deletionCanRetry = deletion?.RetryAvailable == true,
                deletionCanStartGuest = User == null && deletion?.CanStartGuest(lobby.Progress.Data.cloudOwner) == true
            });
        }
        public void ApplyDeletionPresentation(AccountPresentation state)
        {
            state.deletionMessage = deletion?.Message;
            state.deletionOperation = deletion?.HasOperation == true || deletion?.StorageFault == true;
            state.deletionCanQuery = deletion?.CanQuery == true;
            state.deletionCanRetry = deletion?.RetryAvailable == true;
            state.deletionCanStartGuest = User == null && deletion?.CanStartGuest(lobby?.Progress?.Data.cloudOwner) == true;
        }

        async Task Initialize()
        {
            var dependencies = await FirebaseApp.CheckAndFixDependenciesAsync();
            if (disposed) throw new OperationCanceledException();
            if (dependencies != DependencyStatus.Available) throw new InvalidOperationException("Firebase 의존성 초기화 실패");
            auth = FirebaseAuth.DefaultInstance;
            auth.StateChanged += AuthStateChanged;
        }

        public string AccountLabel {
            get {
                var name = string.IsNullOrWhiteSpace(User?.DisplayName) ? "연결된 계정" : User.DisplayName.Replace("<", "＜").Replace(">", "＞");
                var methods = User?.ProviderData.Select(p => p.ProviderId == "google.com" ? "Google" : p.ProviderId == "apple.com" ? "Apple" : "외부 계정").Distinct();
                return name + (methods == null ? "" : " · " + string.Join(", ", methods));
            }
        }

        async Task<string> Reauthenticate(CancellationToken token)
        {
            if (busy) return "진행 중인 계정 작업을 먼저 완료해 주세요.";
            if (Application.isEditor) return "본인 재확인은 모바일 기기에서 진행해 주세요.";
            var user = User;
            if (user == null) return "먼저 로그인해 주세요.";
            busy = true;
            try {
                token.ThrowIfCancellationRequested();
                if (user.ProviderData.Any(p => p.ProviderId == "google.com")) {
                    if (GoogleSignInManager.Instance == null) {
                        new GameObject("GoogleSignInManager").AddComponent<GoogleSignInManager>();
                        await Task.Yield();
                    }
                    googleResult = new TaskCompletionSource<string>();
                    GoogleSignInManager.Instance.StartSignIn();
                    // Keep the operation busy until the native picker closes, preventing callback mixups.
                    string idToken = await googleResult.Task;
                    token.ThrowIfCancellationRequested();
                    using (var credential = GoogleAuthProvider.GetCredential(idToken, null))
                        await user.ReauthenticateAsync(credential);
                }
                else if (user.ProviderData.Any(p => p.ProviderId == "apple.com") && Application.platform == RuntimePlatform.IPhonePlayer) {
                    var result = await AppleNativeSignIn.SignIn();
                    token.ThrowIfCancellationRequested();
                    using (var credential = OAuthProvider.GetCredential("apple.com", result.idToken, result.rawNonce, null))
                        await user.ReauthenticateAsync(credential);
                }
                else return "현재 제공자의 재확인은 지원하지 않습니다. 로그아웃 후 같은 계정으로 다시 로그인해 주세요.";
                token.ThrowIfCancellationRequested();
                if (disposed || User?.UserId != user.UserId) return "계정이 변경되었습니다.";
                return null;
            }
            catch (OperationCanceledException) { return "본인 재확인이 취소되었습니다. 기존 로그인은 유지됩니다."; }
            catch (Exception) { return "본인 재확인에 실패했습니다. 현재 로그인한 계정과 같은 계정을 선택해 주세요."; }
            finally { googleResult = null; busy = false; }
        }

        async Task<string> DeleteAccount(CancellationToken token)
        {
            if (deletion.StorageFault) return deletion.Message;
            if (!settings.enableAccountDeletion || !settings.HasDeletionEndpoint)
                return "실제 삭제 서버 연결은 비활성 상태입니다. 계정과 저장 데이터는 변경되지 않았습니다.";
            string owner = User?.UserId;
            if (owner == null) return "먼저 로그인해 주세요.";
            string error = await Reauthenticate(token);
            if (error != null) return error;
            token.ThrowIfCancellationRequested();
            if (User?.UserId != owner || busy) return "계정 상태가 변경되었습니다. 다시 시도해 주세요.";
            busy = true;
            try {
                string bearer = await GetIdTokenAsync(true);
                token.ThrowIfCancellationRequested();
                if (User?.UserId != owner) return "계정이 변경되었습니다.";
                string prepared = await deletion.Prepare(owner, bearer, settings.deletionEndpoint, token);
                if (prepared != null) return prepared;
                token.ThrowIfCancellationRequested();
                if (User?.UserId != owner) return "계정이 변경되었습니다.";
                return await deletion.Confirm(owner, bearer, token, () => {
                    lobby?.Progress.DisableServerSave(); lobby?.Progress.LockAccountTransition();
                    auth.SignOut(); PublishSession(); DeletionChanged();
                });
            }
            catch (Exception) { return "삭제 완료를 확인하지 못했습니다. 다시 로그인하기 전에 서버 처리 상태를 확인해 주세요."; }
            finally { busy = false; }
        }

        async Task EnsureInitialized()
        {
            if (initialization == null || initialization.IsFaulted || initialization.IsCanceled) initialization = Initialize();
            await initialization;
        }

        async Task<string> SignIn(string provider, CancellationToken token)
        {
            if (!settings.enableLogin) return "계정 로그인이 비활성 상태입니다.";
            if (busy) return "이전 로그인 창을 먼저 완료하거나 닫아 주세요.";
            if (deletion.StorageFault || deletion.Blocks(lobby?.Progress?.Data.cloudOwner)) return "삭제 작업 상태를 먼저 확인해 주세요. 보존된 진행도를 다른 계정에 이전하지 않습니다.";
            if (Application.isEditor) return "모바일 기기에서 로그인을 테스트해 주세요.";
            if (provider == "apple" && !settings.CanUseApple(Application.platform)) return "Apple 로그인 설정이 아직 완료되지 않았습니다.";
            if (provider == "google" && !settings.googleEnabled) return "Google 로그인이 꺼져 있습니다.";
            string previousUid = User?.UserId;
            LocalProgress switchingProgress = lobby?.Progress;
            bool preparedSwitch = false;
            busy = true;
            status = AuthenticationStatus.SigningIn;
            message = "계정을 확인하고 있습니다.";
            Present();
            try
            {
                token.ThrowIfCancellationRequested();
                await EnsureInitialized();
                token.ThrowIfCancellationRequested();
                // Keep the current Firebase session until the replacement sign-in succeeds.
                if (previousUid != null) {
                    if (switchingProgress == null) return "진행도 저장을 준비한 뒤 다시 시도해 주세요.";
                    string saveError = await switchingProgress.PrepareAccountSwitch(previousUid, token);
                    if (saveError != null) { message = saveError; return saveError; }
                    preparedSwitch = true;
                }
                if (provider == "google")
                {
                    if (GoogleSignInManager.Instance == null)
                    {
                        new GameObject("GoogleSignInManager").AddComponent<GoogleSignInManager>();
                        await Task.Yield(); // Let the native manager's Start initialize the bridge.
                    }
                    googleResult = new TaskCompletionSource<string>();
                    GoogleSignInManager.Instance.StartSignIn();
                    string idToken = await googleResult.Task;
                    token.ThrowIfCancellationRequested();
                    using (var credential = GoogleAuthProvider.GetCredential(idToken, null))
                        await auth.SignInWithCredentialAsync(credential);
                }
                else if (Application.platform == RuntimePlatform.IPhonePlayer)
                {
                    var result = await AppleNativeSignIn.SignIn();
                    token.ThrowIfCancellationRequested();
                    using (var credential = OAuthProvider.GetCredential("apple.com", result.idToken, result.rawNonce, null))
                        await auth.SignInWithCredentialAsync(credential);
                }
                else
                {
                    var data = new FederatedOAuthProviderData { ProviderId = "apple.com", Scopes = new List<string> { "email", "name" } };
                    var apple = new FederatedOAuthProvider();
                    apple.SetProviderData(data);
                    await auth.SignInWithProviderAsync(apple);
                }
                if (disposed) throw new OperationCanceledException();
                if (deletion.Blocks(User?.UserId)) { auth.SignOut(); return "삭제 중이거나 삭제 완료된 계정입니다. 기존 작업 상태를 조회해 주세요."; }
                status = AuthenticationStatus.Connected;
                message = "로그인 완료 · 진행도는 아직 이 기기에 저장됩니다.";
                return null;
            }
            catch (OperationCanceledException)
            {
                status = AuthenticationStatus.Cancelled;
                message = "로그인이 취소되었습니다.";
                return message;
            }
            catch (Exception)
            {
                status = AuthenticationStatus.Failed;
                message = "로그인하지 못했습니다. 네트워크와 로그인 설정을 확인한 뒤 다시 시도해 주세요.";
                return message; // Never put native error payloads or tokens into logs/UI.
            }
            finally {
                if (preparedSwitch && User?.UserId == previousUid) switchingProgress.CancelAccountSwitch();
                if (previousUid != null && User?.UserId == previousUid) status = AuthenticationStatus.Connected;
                googleResult = null; busy = false;
                if (!disposed) {
                    Present(); PublishSession();
                    if (previousUid != null && User?.UserId == previousUid)
                        GetComponent<EosCloudSaveService>()?.RefreshPresentation();
                }
            }
        }

        public async Task<string> GetIdTokenAsync(bool forceRefresh = false)
        {
            await EnsureInitialized();
            var user = User ?? throw new InvalidOperationException("로그인이 필요합니다.");
            string token = await user.TokenAsync(forceRefresh);
            if (disposed || User?.UserId != user.UserId) throw new OperationCanceledException();
            return token;
        }

        Task<string> SignOut(CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            if (busy) return Task.FromResult("진행 중인 로그인 창을 먼저 닫아 주세요.");
            lobby?.Progress.DisableServerSave();
            auth?.SignOut();
            status = AuthenticationStatus.Idle;
            message = "로그아웃했습니다. 기기 진행도는 유지됩니다.";
            Present();
            PublishSession();
            return Task.FromResult<string>(null);
        }

        void GoogleSuccess(string value) => googleResult?.TrySetResult(value);
        void GoogleError(string error)
        {
            if (error != null && error.IndexOf("cancel", StringComparison.OrdinalIgnoreCase) >= 0)
                googleResult?.TrySetCanceled();
            else googleResult?.TrySetException(new InvalidOperationException("Google 로그인 실패"));
        }
        void OnDestroy()
        {
            if (Instance != this) return;
            disposed = true;
            if (deletion != null) deletion.Changed -= DeletionChanged;
            if (auth != null) auth.StateChanged -= AuthStateChanged;
            GoogleSignInManager.OnSignInSuccess -= GoogleSuccess;
            GoogleSignInManager.OnSignInError -= GoogleError;
            googleResult?.TrySetCanceled();
            Instance = null;
        }
    }
}
