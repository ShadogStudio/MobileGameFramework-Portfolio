# v2 SDK 복원 / 설치

개발 기준 Unity **6000.3.20f1**. 새 checkout은 SDK를 포함하지 않은 소스 배포본이며 같은 PC의 별도 소스 복사본에서 SDK 복원·새 Library 컴파일·모의 구매를 확인했습니다. 새 PC의 다운로드 및 모바일 플레이어 빌드는 미검증입니다. 원본 개발 프로젝트에는 설치된 SDK가 유지돼 있습니다. 원본을 재설치/업그레이드할 필요는 없습니다.

## Unity 실행 전 준비

루트에 Vendor 폴더를 만들고 본인이 사용 권한을 가진 공식 배포 SDK의 아래 버전을 복원하세요. Packages/manifest.json은 원본 상대 경로를 유지합니다.

| 패키지 | 복원 위치 |
|---|---|
| Google Mobile Ads 11.7.0 | Vendor/com.google.ads.mobile-11.7.0.tgz |
| Firebase App 14.2.0 | Vendor/FirebaseApp-14.2.0/package/package.json (App tgz를 해제한 package 폴더) |
| Firebase Auth 14.2.0 | Vendor/com.google.firebase.auth-14.2.0.tgz |
| Firebase Remote Config 14.2.0 | Vendor/com.google.firebase.remote-config-14.2.0.tgz |
| PlayEveryWare EOS 6.3.0 | Vendor/com.playeveryware.eos-6.3.0.tgz |

- [Firebase Unity SDK 설치](https://firebase.google.com/docs/unity/setup)
- [Google Mobile Ads 설치](https://developers.google.com/admob/unity/quick-start)
- [EOS Unity 플러그인](https://github.com/PlayEveryWare/eos_plugin_for_unity): EOS SDK 사용 조건을 직접 확인하고 필요한 네이티브 바이너리를 설치하세요.
- Google의 **Mobile Google Sign-In for Unity** 플러그인: 개발 시 사용한 `siwg_unity_mobile_plugin.unitypackage`를 공식 배포본에서 확보하여 가져오세요. GoogleSignInNative 코드/설정 및 Android 라이브러리는 배포본에서 제외했습니다. 이 패키지의 버전 번호는 원본 자료에 기록되지 않아 파일명과 원본 SHA256을 SDK-Fingerprints.json에 기록했습니다. 구형 GoogleSignIn 플러그인으로 임의 교체하지 마세요.
- Google Mobile Ads Unity Ads 어댑터 **3.22.0**을 공식 배포본에서 설치하세요. 별도 GoogleMobileAds/Mediation 파일은 제외했습니다.
- External Dependency Manager로 Android/iOS 의존성을 다시 해석하세요. GeneratedLocalRepo*, FirebaseApp.androidlib, EOS 네이티브 파일 및 resolver의 로컬 상태는 저장소에 포함하지 않았습니다.
- Packages/packages-lock.json은 로컬 경로와 SDK 복원 후 새로 생성합니다. manifest에 기록된 Unity 패키지 버전을 유지하세요. Pipeline 0.8.0-exp.1은 개발 도구이며 사용 환경에서 설치 가능 여부를 확인하세요.

ConsolePro/RainbowFolders는 선택적 에디터 도구이고 소스 실행에 필수는 아닙니다. 별도 라이선스 없이 추가하지 마세요.

## 자신의 서비스 설정

1. Firebase의 Android google-services.json / iOS GoogleService-Info.plist를 직접 내려받아 설치합니다. 기본 경로는 .gitignore로 제외돼 있습니다.
2. GoogleSignInNativeSettings에 본인의 OAuth 설정을 입력합니다. 게임 로그인과 이벤트 운영자의 Desktop OAuth는 별도입니다.
3. EOS Product/Sandbox/Deployment/Client 설정을 본인 프로젝트 기준으로 생성합니다. 개인 EOS 설정은 커밋하지 않습니다.
4. AccountSettings, AdMobSettings, EventSettings는 배포본에서 OFF입니다. 실제 연결 구성을 마친 뒤 필요한 기능만 켜세요. IapSettings 실제 구매는 OFF를 유지합니다.
5. 이벤트 운영 설정과 DPAPI 자격 증명은 프로젝트 밖에 저장합니다. 자세한 흐름은 Event-Integration.md를 확인하세요. 자동 재게시하지 마세요.
6. 모의 결제는 Tools > Mobile Game Framework > 모의 결제 · 임시 저장소에서 실행합니다. Temp/MockIap만 사용하며 서버 연결이 필요 없습니다. 프로젝트 컴파일에 필요한 SDK는 위 순서대로 먼저 복원해야 합니다.

## 스냅샷의 한계

실제 운영 프로젝트 설정/원본 백업/개인 로컬 저장/UserSettings/AgentScripts/검증 raw JSON/과거 Docker 서버/Web 운영 자료는 업로드하지 않았습니다. Docs의 과거 작업 절에 나오는 제외 파일 경로는 작업 이력이며 checkout에 포함된다는 뜻이 아닙니다. SDK-Fingerprints.json은 원본 설치 파일의 식별용이며 새 다운로드나 라이선스 검증을 대신하지 않습니다.


## 배포본 폰트 이름
생성된 SDF atlas/material은 LRPortfolio 이름을 사용한다. 원본 Pretendard OTF와 GUID 참조는 유지하며, 생성 폰트에도 OFL이 적용된다. GENERATED-FONTS.md와 THIRD_PARTY_NOTICES.md를 확인한다. 원본 개발 프로젝트 폰트를 재설치하거나 재생성할 필요는 없다.
