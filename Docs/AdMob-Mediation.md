# AdMob 미디에이션 연결

2026-11-28. 광고 관리 중심은 Google AdMob이며 Android와 iOS를 대상으로 합니다.

## 설치 구성

- Google Mobile Ads Unity 11.7.0: `Vendor/com.google.ads.mobile-11.7.0.tgz`, Unity Package Manager로 설치.
- Unity External Dependency Manager 2.1.1: SDK 의존성으로 설치.
- Google의 Unity Ads 미디에이션 플러그인 3.22.0: `Assets/GoogleMobileAds/Mediation/UnityAds`.
- Unity Ads Android SDK 4.21.0 / Android 어댑터 4.21.0.0 및 iOS 어댑터 4.21.0.0 의존성 선언 포함.
- 코드·설정 체크포인트: `Backups/20261128-admob/Current`. 이번 두 변경을 되돌린 기존 `LobbyController.cs`는 `BeforeIntegration`에 별도 보관했습니다. 초기 전체 백업을 두었던 `Temp/restore/20261128-admob`은 Unity 재시작 시 정리됐으므로 복구 경로로 사용하지 않습니다. 기존 프로젝트는 Git 저장소가 아닙니다.

## 실행과 편집

Unity 메뉴 **Tools > Mobile Game Framework > 광고 설정 (AdMob)**에서 광고 사용, 테스트 모드, Android/iOS 실제 앱 ID와 보상형 광고 단위 ID를 한곳에서 편집합니다. 변경은 자동 저장되며 다음 실행/빌드에 적용됩니다. `Assets/MobileGameFramework/Resources/AdMobSettings.asset`의 Inspector도 같은 화면을 제공합니다. Play Mode에서는 설정 변경을 막습니다.

테스트 모드를 켜면 입력한 실제 ID를 보존하면서 앱 ID와 보상형 광고 단위 ID 모두 Google 공식 테스트 ID만 사용합니다. 체크를 끄면 저장한 실제 ID로 돌아갑니다. SDK의 `Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset` 앱 ID는 설정 변경 시와 빌드 직전에 자동 동기화하므로 이 파일의 앱 ID를 따로 편집하지 않습니다. 추가 설정에서 테스트 기기, 개발용 상품, 동의 연령, 로딩 제한 시간을 설정합니다.

현재 두 플랫폼 모두 Google 공식 샘플 앱 ID와 테스트 광고 단위를 사용하므로 계정 없이 테스트할 수 있습니다. 첫 씬 로드 시 `AdMobService`가 생성되어 씬 전환 후에도 유지됩니다. 공식 샘플 광고 모드에서는 UMP 콘솔 메시지 없이 SDK 초기화와 광고 로드를 진행합니다. 실제 광고 단위 모드에서는 매 실행 UMP 동의 상태 확인 → 필요한 동의 화면 → `CanRequestAds()` 확인 → SDK와 어댑터 초기화 완료 → 광고 로드 순서입니다. 등록된 테스트 기기여도 실제 광고 단위를 사용하면 동의 경로를 거칩니다. 실패/시간 초과 후에는 설정의 개발용 광고 연결 상태에서 다시 준비할 수 있습니다.

설정 팝업에는 필요한 경우 광고 개인정보 선택 항목을 표시합니다. 개발 중에는 광고 상태, 어댑터 상태와 Ad Inspector 진입도 제공합니다. 실제 미디에이션 진단은 테스트 기기로 등록한 모바일 기기에서 본인 광고 단위로 진행합니다.

`LobbyCatalog`의 `RewardedAd` 상품에 기존 `BindPurchaseAction`을 연결합니다. 광고 완료 콜백이 있을 때만 상품에 정의한 하트·코인·아이템 및 이용 기록을 하나의 로컬 트랜잭션으로 저장합니다. 광고의 임의 숫자 보상을 그대로 신뢰하지 않습니다. 취소·중복 콜백·다른 플레이어로 변경된 요청은 지급하지 않습니다. 저장 실패한 완료 보상은 같은 실행 세션에서 보관하며 해당 상품을 다시 실행하면 새 광고 없이 저장을 재시도합니다. 앱 종료/강제 종료를 넘는 보상 복구와 광고 서버 검증(SSV)은 아직 구현하지 않았습니다.

개발용 테스트 상품은 `includeDevelopmentProduct`와 테스트 광고 모드가 켜진 Editor/Development Build에서만 런타임 카탈로그 복사본에 추가합니다. 표시명은 ‘테스트 광고 · 하트’, 보상은 하트 1개입니다. 원본 LobbyCatalog에는 상품을 저장하지 않습니다. 개발 기기에서 완료하면 그 기기의 로컬 진행도에 반영됩니다.

테스트 모드인 일반 배포 빌드는 차단합니다. Development Build를 사용하거나 실제 앱 ID와 광고 단위 ID로 변경해야 합니다. `AdMobBuildValidation`은 플랫폼에 맞는 ID가 설정됐는지 확인합니다.

## Android 빌드 설정

Unity 6000.3.20f1에서 Google Mobile Ads 11.7.0의 빌드 전처리 `ResolveSync(true)`가 대기하며 취소도 완료되지 않는 현상을 확인했습니다. 사용자 승인으로 해당 에디터를 재시작했습니다. EDM의 편집 중 자동 해석과 메뉴의 Resolve는 정상 작동했고, 이를 통해 생성한 `mainTemplate.gradle`, `settingsTemplate.gradle`, `gradleTemplate.properties`를 사용합니다.

Google 설정의 `enableGradleBuildPreProcessor`와 EDM의 `Resolve Automatically On Build`를 꺼 빌드 중 동기 해석을 반복하지 않게 했습니다. 편집 중 자동 해석은 유지합니다. 광고 SDK/어댑터 버전을 바꾼 뒤에는 빌드 전에 Assets > External Dependency Manager > Android Resolver > Resolve를 실행하고 생성된 의존성을 확인해야 합니다. 설정 적용 도구는 `AgentScripts/InstallAdMob.cs`의 `PrepareAndroidBuild`입니다. 타사 SDK 소스는 수정하지 않았습니다.

Android 최소 API는 현재 Unity의 지원 하한에 맞춘 25입니다. 현재 앱 식별자는 기존 프로젝트의 `YOUR_PROJECT_SETTING`이며 테스트용으로 유지합니다. 실제 출시 시 고유 식별자로 변경해야 합니다.

## 실제 계정 연결에 남은 설정

1. AdMob에 Android 앱과 iOS 앱을 각각 등록하고 각 앱에 보상형 광고 단위를 만듭니다. 광고 설정창에 플랫폼별 앱 ID(`~` 포함)와 광고 단위 ID(`/` 포함)를 입력하고 실제 광고 요청 시 테스트 모드를 끕니다.
2. AdMob에서 플랫폼별 보상형 미디에이션 그룹을 만들고 해당 광고 단위를 연결합니다.
3. Unity Ads를 광고 소스로 사용할 경우 Unity Ads에서 앱을 등록하고 미디에이션 파트너를 Google AdMob으로 지정합니다. 플랫폼별 Game ID / Placement ID와 필요한 계정 연결을 AdMob 그룹에 설정합니다. 어댑터 설치만으로 광고 소스가 활성화되지는 않습니다.
4. AdMob Privacy & messaging에 앱의 대상 이용자·지역에 맞는 메시지 및 광고 파트너를 설정합니다. `underAgeOfConsent`는 실제 게임의 이용자 정책에 맞춰 지정합니다. Unity Ads의 TCF 연동 및 추가 지역별 신호도 실제 운영 설정으로 검증해야 합니다.
5. 실제 광고 단위 테스트 시 `useTestAds=false`, `testDeviceIds` 등록, 각 미디에이션 네트워크 테스트 모드 설정 후 Ad Inspector의 단일 광고 소스 테스트를 사용합니다. Google 샘플 광고 단위 성공은 Unity Ads 입찰 성공을 의미하지 않습니다.
6. 출시 전 app-ads.txt, 실제 스토어 앱 정보, iOS SKAdNetwork와 필요한 ATT/메시지 설정을 마무리합니다. iOS 네이티브 의존성 해석·서명·빌드·실기기 검증은 Mac/Xcode에서 별도로 진행해야 합니다.

실제 계정 생성, 콘솔 그룹/광고 단위 생성, 광고 수익·실제 노출은 아직 수행하지 않았습니다. 인증·클라우드 저장·인앱결제 SDK는 이번 광고 연결과 별도입니다.

## 검증 도구

- 보상 로직 13개 검사 통과: 별도 저장 파일 사용.
- SDK 모의 광고 조기 종료 시 무지급, 시청 완료 시 하트 1개 및 이용 기록 1회 저장, 다음 광고 재로딩 확인.
- 기존 VerifyFramework 21개 회귀 검사 통과.
- Android Gradle 의존성 해석 및 Development APK 빌드 성공. 실기기와 iOS 네이티브 검증은 아직 수행하지 않았습니다.

`AgentScripts/VerifyAdMob.cs`는 별도 저장 파일에서 보상 복수 지급, 중복 방지, 한도/대기, 미리보기 차단, 오버플로, 저장 실패/재시도, 변경 알림 재진입을 검사합니다. `StartSdkTest`와 `CloseSdkTest`는 Play Mode의 SDK 모의 광고로 표시/종료 콜백을 검사하는 도구이며 실제 광고 검증을 대체하지 않습니다.

## 최종 빌드 상태

2026-11-28 Android 빌드가 `Succeeded`로 완료됐습니다. 파일은 `Builds/Android/LocalReference-AdMob-Test.apk`이며 68,064,785바이트(약 65 MiB)입니다. APK 내부 manifest에서 공식 테스트 앱 ID를 확인했습니다. ARM64, 최소 API 25, 대상 API 36입니다.

에디터는 다시 열린 상태이며 Play Mode는 정지, 컴파일 오류와 Console 오류는 0개입니다. 빌드 경고는 2개입니다: Player용 Pipeline 설정이 없어 앱 안의 자동화 연결이 비활성화된다는 안내, iOS xcframework가 Android에서 지원되지 않는다는 SDK 플러그인 안내입니다. Android 빌드는 정상 완료됐습니다.

Unity에서 Play 후 상점 또는 하트 충전의 ‘테스트 광고 · 하트’ → ‘광고 보기’로 모의 광고를 확인할 수 있습니다. Android에서는 APK 설치 후 같은 경로로 Google 테스트 광고를 요청합니다. 연결된 Android 기기가 없어 실제 기기 광고 노출은 확인하지 못했습니다. iOS는 설정과 의존성 준비까지 완료했으며 Mac/Xcode 빌드는 별도입니다.

## 공식 문서

- [SDK 설치](https://developers.google.com/admob/unity/quick-start)
- [미디에이션 설정](https://developers.google.com/admob/unity/mediation)
- [보상형 광고](https://developers.google.com/admob/unity/rewarded)
- [UMP](https://developers.google.com/admob/unity/privacy)
- [Unity Ads 어댑터](https://developers.google.com/admob/unity/mediation/unity)
