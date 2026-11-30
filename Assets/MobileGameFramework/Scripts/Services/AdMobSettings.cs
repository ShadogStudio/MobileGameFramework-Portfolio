using UnityEngine;

namespace MobileGameFramework.Services
{
    [CreateAssetMenu(menuName = "Mobile Game Framework/AdMob 미디에이션")]
    public sealed class AdMobSettings : ScriptableObject
    {
        public bool enableAds = true;
        [Tooltip("Google 테스트 광고 단위 사용. 실제 미디에이션 테스트에는 본인 광고 단위와 테스트 기기 등록이 필요합니다.")]
        public bool useTestAds = true;
        public string androidAppId, iosAppId;
        public string androidRewardedId, iosRewardedId;
        public string[] testDeviceIds = new string[0];
        [Tooltip("Editor/Development Build에서만 테스트 하트 상품을 임시로 추가합니다.")]
        public bool includeDevelopmentProduct = true;
        public bool underAgeOfConsent;
        [Range(30, 180)] public int loadTimeoutSeconds = 45;
        public const string TestAndroidAppId = "ca-app-pub-3940256099942544~3347511713";
        public const string TestIosAppId = "ca-app-pub-3940256099942544~1458002511";
        public string GetAppId(bool ios) => useTestAds
            ? (ios ? TestIosAppId : TestAndroidAppId) : (ios ? iosAppId : androidAppId);
        public string GetRewardedId(bool ios) => useTestAds
            ? (ios ? "ca-app-pub-3940256099942544/1712485313" : "ca-app-pub-3940256099942544/5224354917")
            : (ios ? iosRewardedId : androidRewardedId);
        public string RewardedId => GetRewardedId(Application.platform == RuntimePlatform.IPhonePlayer);
    }
}
