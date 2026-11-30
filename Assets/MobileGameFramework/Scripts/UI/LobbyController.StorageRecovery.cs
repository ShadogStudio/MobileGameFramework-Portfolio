using System;
using System.IO;
using System.Threading.Tasks;
namespace MobileGameFramework.UI
{
    public sealed partial class LobbyController
    {
        bool storageBlocked, storageRecoveryShown;
        bool RecoverOrPrompt()
        {
            try { Progress.Recover(LocalProgress.UtcNow); return true; }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            storageBlocked = true;
            storageRecoveryShown = false;
            ShowStorageRecovery();
            return false;
        }
        void ShowStorageRecovery()
        {
            if (storageRecoveryShown || popups.IsBusy || entering) return;
            var window = popups.Open("기기 저장 실패", "저장 공간과 파일 접근 상태를 확인한 뒤 다시 시도해 주세요. 진행도는 유지되며 플레이는 시작하지 않았습니다.");
            storageRecoveryShown = true;
            popups.BindConfirm(window, token => {
                try
                {
                    Progress.Recover(LocalProgress.UtcNow);
                    storageBlocked = false;
                    storageRecoveryShown = false;
                    Refresh();
                    return Task.FromResult<string>(null);
                }
                catch (IOException) { return Task.FromResult("아직 저장할 수 없습니다. 저장 공간과 파일 접근 상태를 확인하고 다시 시도해 주세요."); }
                catch (UnauthorizedAccessException) { return Task.FromResult("파일에 접근할 수 없습니다. 접근 상태를 확인하고 다시 시도해 주세요."); }
            }, "재시도");
        }
    }
}
