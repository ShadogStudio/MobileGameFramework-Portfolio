using UnityEngine;

namespace MobileGameFramework.Services
{
    [CreateAssetMenu(menuName = "Mobile Game Framework/Account Settings")]
    public sealed class AccountSettings : ScriptableObject
    {
        public bool enableLogin = true;
        public bool googleEnabled = true;
        [Tooltip("Firebase Apple 제공자와 Apple Developer 설정을 모두 완료한 뒤 켜세요.")]
        public bool appleConfigured;
        [Tooltip("Android Apple 웹 로그인용 Service ID까지 설정한 뒤 켜세요.")]
        public bool appleAndroidConfigured;
        [Tooltip("Firebase와 EOS 데이터를 함께 정리하는 서버가 준비된 경우에만 활성화합니다.")]
        public bool enableAccountDeletion;
        [Tooltip("v1 준비 API 전체 주소 (예: https://example.com/v1/account-deletions). 기존 단일 삭제 POST 서버와 호환되지 않습니다.")]
        public string deletionEndpoint = "";
        public bool HasDeletionEndpoint => System.Uri.TryCreate(deletionEndpoint, System.UriKind.Absolute, out var uri)
            && uri.Scheme == "https" && string.IsNullOrEmpty(uri.UserInfo) && string.IsNullOrEmpty(uri.Fragment) && string.IsNullOrEmpty(uri.Query);

        public bool CanUseApple(RuntimePlatform platform) => appleConfigured &&
            (platform == RuntimePlatform.IPhonePlayer ||
             (platform == RuntimePlatform.Android && appleAndroidConfigured));
    }
}
