using System;

namespace MobileGameFramework.UI
{
    public sealed partial class LobbyController
    {
        Func<bool> adPrivacyRequired;
        Action showAdPrivacy, showAdDiagnostics;

        public void BindAdSettings(Func<bool> privacyRequired, Action privacy, Action diagnostics)
        { adPrivacyRequired = privacyRequired; showAdPrivacy = privacy; showAdDiagnostics = diagnostics; }

        public void AddAdInspectorAction(PopupWindow window, Action action)
        {
            if (UnityEngine.Application.isEditor || UnityEngine.Debug.isDebugBuild)
                ActionButton(window, "Ad Inspector 열기", () => action());
        }

        void AddAdSettings(PopupWindow window)
        {
            if (adPrivacyRequired != null && adPrivacyRequired() && showAdPrivacy != null)
                ActionButton(window, "광고 개인정보 선택", () => showAdPrivacy());
            if (showAdDiagnostics != null && (UnityEngine.Application.isEditor || UnityEngine.Debug.isDebugBuild))
                ActionButton(window, "광고 연결 상태 (개발용)", () => showAdDiagnostics());
        }
    }
}
