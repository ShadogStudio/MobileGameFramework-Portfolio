using System;
using System.Threading;
using System.Threading.Tasks;
using Firebase.Auth;
using MobileGameFramework.UI;
using UnityEngine;

namespace MobileGameFramework.Services
{
    public sealed class EosCloudSaveService : MonoBehaviour
    {
        readonly EosPlayerStorage storage = new EosPlayerStorage();
        public Task<Epic.OnlineServices.ProductUserId> GetPlayerAsync(FirebaseAccountService owner, string userId, CancellationToken token)
            => storage.GetPlayerAsync(owner, userId, token);
        FirebaseAccountService account;
        LobbyController lobby;
        LocalProgress progress;
        CancellationTokenSource session;
        string uid;
        CloudSaveEnvelope remote;
        AccountPresentation presentation;
        bool selected;
        float nextBind;

        void Start()
        {
            account = GetComponent<FirebaseAccountService>();
            account.SessionChanged += OnSessionChanged;
        }
        void Update()
        {
            if (account == null || Time.unscaledTime < nextBind) return;
            nextBind = Time.unscaledTime + .5f;
            var current = FindFirstObjectByType<LobbyController>();
            if (current == null || current.Progress == null || current == lobby) return;
            lobby = current;
            OnSessionChanged(account.User);
        }
        void OnSessionChanged(FirebaseUser user)
        {
            session?.Cancel(); session?.Dispose(); session = null;
            progress?.DisableServerSave();
            selected = false; remote = null; uid = user?.UserId;
            if (user != null && lobby != null) _ = Load();
        }
        async Task<string> Load()
        {
            if (account.DeletionBlocks(account.User?.UserId) || account.DeletionBlocks(lobby?.Progress?.Data.cloudOwner)) return "삭제 작업 상태 확인이 필요합니다.";
            if (account.User == null || lobby == null) return "로그인이 필요합니다.";
            session?.Cancel(); session?.Dispose();
            var active = session = new CancellationTokenSource(TimeSpan.FromSeconds(45));
            string owner = uid = account.User.UserId;
            progress = lobby.Progress;
            if (progress.IsDifferentAccount(owner)) progress.LockAccountTransition();
            progress.DisableServerSave(); selected = false;
            presentation = new AccountPresentation {
                connected = true, accountLabel = account.AccountLabel,
                providers = account.LoginMethods(),
                authentication = AuthenticationStatus.Connected, saveStatus = SaveStatus.Pending,
                authenticationMessage = "서버의 저장 데이터를 확인하고 있습니다."
            };
            Publish();
            lobby.BindAccountAction("retry", _ => Load());
            try
            {
                await storage.ConnectAsync(account, owner, active.Token);
                string json = await storage.ReadAsync(owner, active.Token);
                Guard(active, owner);
                remote = json == null ? null : CloudSaveEnvelope.Read(json, owner);
                active.CancelAfter(Timeout.Infinite);
                if (progress.IsDifferentAccount(owner))
                    return await Select(true, active, owner, active.Token);
                progress.CancelAccountSwitch();
                presentation.saveStatus = SaveStatus.Conflict;
                presentation.authenticationMessage = "사용할 진행도를 선택해 주세요. 선택 전에는 서버에 덮어쓰지 않습니다.";
                presentation.captureDataChoice = () => new AccountDataChoice(owner, account.AccountLabel, progress, remote?.progress, remote?.savedUtc ?? 0);
                lobby.BindAccountAction("use-device", token => Select(false, active, owner, token));
                lobby.BindAccountAction("use-server", token => Select(true, active, owner, token));
                Publish();
                return null;
            }
            catch (Exception)
            {
                if (session != active || account.User?.UserId != owner) return "계정이 변경되었습니다.";
                presentation.saveStatus = SaveStatus.Failed;
                presentation.authenticationMessage = "서버 저장을 확인하지 못했습니다. 기기 데이터는 보관됩니다. 저장 재시도로 다시 확인해 주세요.";
                Publish();
                return presentation.authenticationMessage;
            }
        }
        void Guard(CancellationTokenSource active, string owner)
        {
            if (account.DeletionBlocks(owner)) throw new OperationCanceledException();
            if (active != session || account.User?.UserId != owner)
                throw new OperationCanceledException();
            active.Token.ThrowIfCancellationRequested();
        }
        async Task<string> Select(bool useServer, CancellationTokenSource active, string owner, CancellationToken token)
        {
            try
            {
                Guard(active, owner); token.ThrowIfCancellationRequested();
                if (lobby == null || lobby.Progress != progress) throw new OperationCanceledException();
                if (selected) return "이미 선택한 진행도를 저장하고 있습니다.";
                if (useServer) {
                    string json = remote?.progress ?? JsonUtility.ToJson(new PlayerProgress { hearts = lobby.hearts.maximum, cloudOwner = owner });
                    if (progress.IsDifferentAccount(owner)) progress.CompleteAccountSwitch(json, owner);
                    else progress.ApplySnapshot(json, owner);
                }
                else {
                    if (progress.IsDifferentAccount(owner)) return "다른 계정의 기기 진행도는 이전할 수 없습니다.";
                    progress.Commit(data => data.cloudOwner = owner);
                }
                selected = true;
                presentation.saveStatus = SaveStatus.Pending;
                presentation.authenticationMessage = "선택한 진행도를 저장합니다.";
                Publish();
                return await lobby.EnableProgressAutosave(async (json, saveToken) => {
                    Guard(active, owner);
                    var snapshot = LocalProgress.ValidateSnapshot(json);
                    if (snapshot.cloudOwner != owner) return "저장 데이터의 계정이 변경되었습니다.";
                    using (var linked = CancellationTokenSource.CreateLinkedTokenSource(saveToken, active.Token)) {
                        linked.CancelAfter(TimeSpan.FromSeconds(40));
                        var envelope = new CloudSaveEnvelope { uid = owner, progress = json, savedUtc = LocalProgress.UtcNow };
                        await storage.WriteAsync(account, owner, JsonUtility.ToJson(envelope), linked.Token);
                        Guard(active, owner);
                        return null;
                    }
                }, 45);
            }
            catch (OperationCanceledException) { return "저장이 취소되었거나 계정이 변경되었습니다."; }
            catch (Exception) {
                presentation.saveStatus = SaveStatus.Failed;
                presentation.authenticationMessage = "전환을 완료하지 못했습니다. 이전 계정의 저장 완료 여부와 기기 저장 상태를 확인해 주세요. 저장 재시도로 다시 확인할 수 있습니다.";
                Publish();
                return presentation.authenticationMessage;
            }
        }
        void Publish() { if (lobby != null && presentation != null) { account.ApplyDeletionPresentation(presentation); lobby.SetAccountPresentation(presentation); } }
        public void RefreshPresentation() => Publish();
        void OnDestroy()
        {
            if (account != null) account.SessionChanged -= OnSessionChanged;
            session?.Cancel(); session?.Dispose();
            progress?.DisableServerSave();
        }
    }
}
