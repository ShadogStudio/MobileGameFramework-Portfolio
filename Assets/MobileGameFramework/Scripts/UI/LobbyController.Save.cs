using System;
using System.Threading;
using System.Threading.Tasks;
namespace MobileGameFramework.UI
{
    public sealed partial class LobbyController
    {
        bool observingServerSave;
        public Task<string> EnableProgressAutosave(Func<string, CancellationToken, Task<string>> save, int timeoutSeconds = 20)
        {
            if (account == null || !account.connected || account.saveStatus == SaveStatus.Conflict)
                return Task.FromResult("계정 확인과 저장 데이터 선택을 먼저 완료해 주세요.");
            if (!observingServerSave) { Progress.ServerSaveChanged += OnServerSaveChanged; observingServerSave = true; }
            BindAccountAction("retry", token => Progress.RetryServerSave());
            return Progress.EnableServerSave(save, timeoutSeconds);
        }
        void OnServerSaveChanged(SaveStatus status, string error)
        {
            if (account == null) return;
            account.saveStatus = status;
            if (status == SaveStatus.Saved) account.lastSync = DateTimeOffset.FromUnixTimeSeconds(Progress.Data.lastServerSaveUtc).ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");
            SetAccountPresentation(account);
        }
    }
}
