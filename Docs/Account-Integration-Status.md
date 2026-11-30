# 최신 계정 전환 상태 — 2026-11-29

이하 초기 로그인/저장 기록보다 이 절과 Account-Management.md의 최신 정책을 우선한다. 계정 전환은 이전 EOS 저장 성공 후 새 계정 인증과 대상 저장 검증을 거쳐 로컬 진행도/순환 백업을 교체한다. 실패 시 보류, 합산/타 계정 진행도 이전 금지, 기기 설정 및 독립 결제 원장 유지. 격리39개 통과, 기존 저장7파일 동일. 실제 모바일 인증/EOS 왕복/SDK 캐시 삭제는 실행하지 않았다. 계정 삭제는 필수 기능이며 UI/API 기반만 있고 서버는 여전히 미구현이다.

# Firebase 로그인 / EOS 저장 작업 상태

2026-11-28. 사용자 선택: Android와 iOS, Google 및 Apple 로그인, Firebase Authentication + EOS Player Data Storage.

## 서버 설정 완료

- Firebase 프로젝트: `YOUR_PROJECT_SETTING` (Mobile Game Framework).
- Android 앱: `1:YOUR_PROJECT_SETTING:android:ffeb3b83c53c2ce28870df`.
- iOS 앱: `1:YOUR_PROJECT_SETTING:ios:a1e3141a25f753108870df`.
- 두 앱은 현재 테스트 식별자 `YOUR_PROJECT_SETTING`로 등록. 출시 식별자를 바꾸면 플랫폼 앱 등록 및 설정 파일도 다시 맞춰야 함.
- `firebase.json` Google 로그인 설정 배포 성공. 현재 PC의 Android debug keystore SHA-1 등록 및 google-services.json 갱신 완료. 배포용/Play App Signing 인증서는 출시 전 별도 등록 필요.
- 설정 파일: `Assets/google-services.json`, `Assets/GoogleService-Info.plist`.
- EOS 조직: Shadog Studio / 제품: Mobile Game Framework.
- EOS 제품 ID: `YOUR_PROJECT_SETTING`.
- EOS Live 샌드박스: `YOUR_SERVICE_ID`.
- OpenID 제공자 `Firebase Mobile Framework` 저장 및 Live 연결 완료. 발급자와 audience는 해당 Firebase 프로젝트로 제한, Google 공개 JWKS로 서명 검증, 사용자 식별/표시 claim은 `sub`.
- 클라이언트 `Mobile Game Client`: `YOUR_PROJECT_SETTING`.
- 클라이언트 정책 `Mobile Player Save`: User required, Player Data Storage의 `access`만 허용. 삭제/복사/타 사용자 데이터 접근 권한 없음. 사용자 승인 후 생성 완료.

## Unity 설치 상태

- Firebase Core 및 Authentication 14.2.0 설치 및 컴파일 완료.
- Core는 `Vendor/FirebaseApp-14.2.0/package`의 로컬 패키지. 원본 tgz 보존. package.json의 EDM 의존성만 기존 `com.unity.external-dependency-manager:2.1.1`로 변경하여 Google EDM 중복 설치를 방지함. SDK 소스 변경 없음.
- EOS Unity 플러그인 6.3.0 설치 완료. Live Deployment `YOUR_PROJECT_SETTING`와 승인된 게임 클라이언트로 플랫폼 설정 저장 완료. 클라이언트 키/암호화 키의 앱 포함은 사용자 명시적 승인 후 적용. 키를 이 문서에 기록하지 않음.
- `Assets/StreamingAssets/EOS`에 SDK 설정 저장. 암호화 키는 재실행 시 보존하며 `Backups/20261128-auth/EOS`에 백업. 키를 재생성하면 기존 클라우드 파일을 읽을 수 없으므로 보존해야 함. 일회성 키 전달 파일은 삭제함.
- Google 공식 Native Sign-In 플러그인 가져오기 및 Android/iOS OAuth ID 구성 완료. 토큰 로그 제거, 누락된 취소 콜백과 네이티브 오류 전달 수정, AndroidManifest XML 선언 위치 오류 수정.
- Android 의존성 해석 완료. Firebase generated AAR을 먼저 동기 가져오기 후 해석하여 gpsr 라벨 실패 해결. 기존 AdMob 의존성 보존. Unity 6.3의 AGP 9 내장 Kotlin 사용.
- Google Android 모듈만 AGP 내장 Kotlin 활성화. EOS가 빌드마다 설치하는 오래된 Gradle 파일은 `AccountAndroidBuild` 후처리에서 호스트 도구 버전/namespace로 변환하여 jcenter/AGP 3.6 충돌 방지.
- iOS 최소 버전 15.0, GoogleSignIn 10.1.0 Swift Package 선언 및 로그인 redirect 전달 준비. 현재 Windows에서는 iOS 빌드 미검증.
- 백업: `Backups/20261128-auth` (설치 전 manifest/lock, 기존 Android 템플릿).

## 구현된 흐름

- `Tools > Mobile Game Framework > 로그인 설정 (Firebase)`에서 로그인 사용, Google 사용, Apple 설정 완료 여부와 Google OAuth ID를 관리.
- FirebaseAccountService: 모바일 Google 로그인, iOS Apple 네이티브 로그인(nonced token), Android Apple OAuth, 로그아웃/다른 계정 선택, Firebase ID 토큰 제공. 에디터에서 가짜 계정 생성 안 함.
- Apple 설정 완료 체크는 기본 꺼짐. Apple Developer 계정이 없어도 양 플랫폼 소스 개발 가능. Apple Android 웹 로그인은 별도의 설정 완료 체크 필요. Apple .p8 키는 클라이언트에 저장하지 않음.
- Android/iOS 앱 식별자를 모두 Firebase 등록값 `YOUR_PROJECT_SETTING`에 맞춤.
- EosPlayerStorage: Firebase ID 토큰으로 EOS Connect 인증/첫 사용자 생성, 계정별 progress-v1.json 조회·다운로드·업로드. 업로드 전 토큰 갱신 인증, 전송 취소 및 용량 제한.
- EosCloudSaveService: 로그인 후 원격 저장 조회가 성공해야 기기/서버 진행도 선택 노출. 저장 없음도 명시적 선택 후 첫 업로드. 네트워크 오류는 저장 없음으로 취급하지 않음. 계정 전환 시 진행 중 작업 취소. 선택 뒤에만 기존 로컬 자동 저장 파이프라인 연결.
- CloudSaveEnvelope: Firebase UID, 버전, 소유자 및 필수 진행도 필드 검증. 서버 저장 적용 시 기기 설정 보존 및 기존 atomic backup 사용.

## 검증과 남은 작업

- Unity C# 컴파일 통과.
- 로그인 안전 검증 6개, 계정 UI stale confirmation 검증 6개 통과.
- 클라우드 파일 검증 10개, 기존 진행도 무결성 검증 17개 통과.
- EOS Windows 네이티브 초기화 및 SDK 서버 설정 조회 성공. 추가 세션 검증 4개 통과(네이티브 인터페이스, Lobby 부재 시 저장 세션 유지, 이전/취소 세션 거부). 총 43개 검사 통과. 모바일 인증/파일 왕복 성공을 의미하지는 않음.
- Android Development APK 최신 빌드 성공(세션 복원 포함): `Builds/Android/LocalReference-Firebase-Test.apk` (95,533,889 bytes, ARM64). Build report: Succeeded, 오류 0 / 경고 2, 170.686초. 앞선 빌드에서 Firebase Auth/Core 및 EOS 네이티브 라이브러리와 Android EOS 설정 포함을 확인.
- 빌드 시 EOS가 요구하는 core library desugaring을 launcher/unityLibrary에 적용. 이전 AdMob 전용 APK도 보존.
- 연결된 Android 기기가 없어 실제 Google 로그인 → EOS 업로드 → 재설치/다른 기기 다운로드는 아직 검증하지 못함.
- Apple Developer 계정 생성, Firebase Apple 제공자 설정 및 Mac/Xcode 실제 iOS 빌드·서명·기기 로그인 검증이 남음.
- 현재는 로그인마다 진행도 선택을 요청하는 보수적 동작. 여러 기기가 동시에 플레이할 때 원격 저장의 조건부 갱신/자동 병합은 구현하지 않음. 서버 저장은 마지막 완료된 업로드 기준.
- 앱 시작 시 Firebase가 보관한 로그인 세션을 복원하고 EOS 조회/진행도 선택으로 연결. 토큰을 별도 파일에 복제하지 않음. SDK 상태 변경은 Unity 메인 스레드에서 반영하고 같은 UID의 중복 알림은 저장 세션을 다시 시작하지 않음. 초기화 실패 시 기기 데이터 유지, 수동 로그인으로 재시도. 에디터에서는 모바일 자동 로그인을 실행하지 않음.
- 세션 수명주기 검사 5개 및 기존 로그인/계정 UI 검사 12개 통과. 실제 저장된 모바일 계정 복원은 사용자 요청에 따라 실기기 검증 대기.
- 계정 연결 병합, 계정 삭제 및 서버 권한 기반 경제 검증은 이번 기본 로그인/개인 저장 범위에 포함하지 않음. UI에 미구현 삭제/연결 해제 버튼을 바인딩하지 않음.

참고: [Firebase Google 로그인](https://firebase.google.com/docs/auth/unity/google-signin), [Firebase Apple 로그인](https://firebase.google.com/docs/auth/unity/apple), [EOS Player Data Storage](https://dev.epicgames.com/docs/epic-online-services/player-and-game-data/player-data-storage-interface/player-data-storage-overview).

Android 빌드 호환 설정: [AGP 내장 Kotlin 모듈별 적용](https://developer.android.com/build/migrate-to-built-in-kotlin#module-by-module-migration).

## Android 기기 검증 순서

1. USB 디버깅을 허용한 ARM64 휴대폰을 연결하고 `adb devices -l`에서 `device` 상태 확인.
2. `Builds/Android/LocalReference-Firebase-Test.apk`를 업데이트 설치. 기존 앱 데이터는 삭제하지 않음.
3. 프로필의 `계정 연결`에서 Google 로그인. 계정 선택/인증은 사용자가 진행.
4. 서버 조회가 끝나고 기기/서버 진행도 선택이 표시되는지 확인. 첫 테스트에서는 보관할 진행도를 확인한 뒤 `기기 진행도 사용`을 선택.
5. 서버 저장 완료를 확인하고, 정상 플레이로 코인/스테이지를 변경한 뒤 다시 저장 완료 확인.
6. 앱 종료 후 재실행하여 이전 계정이 자동 복원되는지 확인. 서버 진행도 요약에 변경 내용이 표시되는지 확인 후 `서버 진행도 사용`으로 복원 확인. 로그아웃 후 재실행하면 게스트로 남는지도 확인. 테스트 목적으로 앱 삭제나 데이터 초기화는 하지 않음.
7. 네트워크를 끊었을 때 저장 실패가 기기 데이터를 지우지 않는지, 재연결 후 재시도가 가능한지 확인.

사용자가 Resolve를 누른 뒤 점검: 열린 의존성 창 없음, 컴파일/콘솔 오류 0, Android 의존성 파일 변경 없음. PC에 연결된 Android 기기는 아직 없어 실제 테스트 대기.
