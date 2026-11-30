using System;
using MobileGameFramework.UI;
using UnityEngine;

namespace MobileGameFramework.Services
{
    public enum IapValidationMode { ServerOnly = 0, LocalOnly = 1, ServerWithLocalFallback = 2 }
    [CreateAssetMenu(menuName = "Mobile Game Framework/IAP Settings")]
    public sealed class IapSettings : ScriptableObject
    {
        [Tooltip("스토어 상품 등록과 선택한 검증 방식 준비 후 활성화. 에디터에서는 실제 결제하지 않습니다.")]
        public bool enablePurchases;
        public LobbyCatalog catalog;
        [Tooltip("Firebase ID 토큰과 영수증을 검증하는 본인 서버의 HTTPS 주소")]
        public string validationEndpoint;
        public IapValidationMode validationMode = IapValidationMode.ServerOnly;
        [Tooltip("서버 장애 시 로컬 검증을 통과한 구매를 먼저 지급합니다. 서버 재검증 전까지 스토어 확정은 보류합니다.")]
        public bool grantDuringServerOutage;
        [Tooltip("Google Play Console의 Base64 라이선스 공개 키. 서비스 계정 비밀 키가 아닙니다.")]
        [TextArea(3, 5)] public string googlePlayPublicKey;
        public bool UsesServer => validationMode != IapValidationMode.LocalOnly;
        public bool UsesLocal => validationMode != IapValidationMode.ServerOnly;
        public string ValidationError(RuntimePlatform platform) {
            if (!Enum.IsDefined(typeof(IapValidationMode), validationMode)) return "검증 방식 설정 오류";
            if (UsesServer && !HasValidationEndpoint) return "검증 서버 HTTPS 주소를 설정하세요.";
            if (UsesLocal && platform == RuntimePlatform.Android) {
                try { if (Convert.FromBase64String(googlePlayPublicKey ?? "").Length < 128) return "Google Play 공개 키를 설정하세요."; }
                catch (FormatException) { return "Google Play 공개 키 형식을 확인하세요."; }
            }
            return null;
        }
        public bool HasValidationEndpoint => Uri.TryCreate(validationEndpoint, UriKind.Absolute, out var uri) && uri.Scheme == "https" && string.IsNullOrEmpty(uri.UserInfo);
        public static string StoreId(ShopProduct p, RuntimePlatform platform) {
            string id = platform == RuntimePlatform.Android ? p.androidStoreProductId : p.iosStoreProductId;
            return string.IsNullOrWhiteSpace(id) ? p.storeProductId : id;
        }
    }
}
