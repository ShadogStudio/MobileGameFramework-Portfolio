# Firebase Remote Config 이벤트 운영

2026-11-29. 이 구성은 이전 Docker 이벤트 운영 방침을 대체한다. 로그인/Firebase Auth, EOS, 광고, IAP의 서비스 구성은 변경하지 않는다. 결제 서버 인계는 별도다.

**현재 운영 상태:** 사용자가 기존 외부 Docker 이벤트 서버를 삭제했다. Unity는 해당 서버에 의존하지 않으며 복구·재배포가 필요 없다. 운영 창의 Firebase 등록/검증 경로와 게임 SDK 조회 경로를 아래 최신 검사로 다시 확인했다. 로컬 `Server/GameEvents`는 과거 소스 기록이며 실행 대상이 아니다.

## 구조와 편집 범위

- 운영자: Unity `Tools > Mobile Game Framework > 이벤트 설정` → Google Desktop OAuth → Firebase 프로젝트 ID 연결 → 게시본 로드 → 초안 편집 → 로컬/서버 검증 → 변경 내용 비교 → 명시적 게시.
- 게임: Firebase Remote Config SDK 14.2.0 → `mobile_game_events_v1` → 기존 GameEvents.Parse → 마지막 정상 캐시 → 기존 UI/수령 로직. 에디터를 종료해도 Firebase가 게시본을 제공한다.
- 이벤트 JSON(schemaVersion=1)을 JSON 타입 파라미터의 defaultValue.value에 문자열로 저장한다. 별도 catalog API/파라미터는 없다. 아이템·아이콘 등록은 EventSettings의 Unity 로컬 정의다.
- 운영자는 제목/설명/기간/활성/정렬/회차/목표 스테이지/날짜별 복수 보상을 편집한다. 새 이벤트는 세 템플릿 버튼으로 추가하고 기본 비활성 상태에서 편집한다. 배열 Size 또는 배열 컨텍스트 메뉴로 삭제할 수 있다.
- schemaVersion=1, Asia/Seoul 일 경계, 지급 알고리즘, 원자 저장, 지원 타입, 아이템 효과, 아이콘 에셋은 코드/Unity 자산 영역이다. 새 핵심 타입은 코드 추가가 필요하다.
- 기존 ID/회차는 유지할 것. 새 occurrenceId는 새 지급 회차다. revision/보상을 고쳐도 수령 기록을 초기화하지 않는다. 이전 내용을 복구하려면 revision을 증가시켜 새 게시를 한다.
- 기본 JSON은 `Assets/MobileGameFramework/Resources/EventsDefault.json`. 공유용 예제이며 개인 운영 데이터는 자동으로 가져오지 않는다.

## 받는 사람의 초기 설정 (실제 설정 변경은 사용자가 수행)

1. 자신의 Firebase 프로젝트를 준비한다. 기존 프로젝트 사용 시 게임용 google-services.json/GoogleService-Info.plist가 그 프로젝트를 가리키는지 확인한다. 이 작업에서 기존 게임 Firebase 설정은 바꾸지 않았다. 다른 프로젝트에 게시해도 현재 앱은 자동으로 그 프로젝트를 조회하지 않는다.
2. 같은 Google Cloud 프로젝트에서 Firebase Remote Config API(`firebaseremoteconfig.googleapis.com`)를 활성화한다. API 사용 설정이 꺼져 있으면 관리 요청이 실패할 수 있다. Cloud Functions, 중계 서버, 호스트 배포는 필요 없다.
3. Google Cloud Console > Google Auth Platform에서 Branding/Audience/Data Access를 설정한다. External + Testing이면 운영자를 테스트 사용자에 추가한다. Internal은 조직 정책에 맞는 경우 사용한다. 요청 scope는 `openid`, `email`, `https://www.googleapis.com/auth/cloud-platform`. 실제 Desktop 사용자 인증에서 firebase.remoteconfig는 invalid_scope로 거부되어 공식 REST API가 지원하는 cloud-platform을 사용한다. 이 범위는 Remote Config보다 넓으며 계정의 IAM 권한에 따라 다른 Cloud 리소스에도 접근할 수 있다. 운영 전용 계정에는 필요한 프로젝트의 Remote Config 권한만 부여하는 것을 권장한다. 테스트 모드에서 이 범위의 refresh token은 보통 7일 만료하므로 재로그인이 필요할 수 있다. 외부 배포/Production 전환 시 Google의 앱 검증 요구 여부를 확인한다.
4. Clients에서 **Desktop app** OAuth 클라이언트를 만든다. 게임의 Android/iOS 로그인 클라이언트와 별도다. 클라이언트 ID 및 제공된 desktop client secret을 운영 창에 입력한다. JSON을 내려받았다면 Assets나 Git에 복사하지 않는다. Desktop client secret은 배포 앱에서 기밀 유지가 가능한 서버 비밀 키가 아니며, 이 구현은 PKCE로 코드를 보호하고 PC 로컬에는 암호화해 보관한다.
5. 대상 프로젝트 IAM에서 운영자 Google 계정에 `Firebase Remote Config Admin (roles/cloudconfig.admin)` 또는 필요한 `cloudconfig.configs.get`/`cloudconfig.configs.update` 권한을 제공한다. 프로젝트 전체 Owner 권한을 줄 필요는 없다. 게임 Firebase Authentication 사용자 등록은 IAM 권한을 주지 않는다. 권한 추가는 관리자 승인이 필요한 외부 설정으로 이 작업에서 변경하지 않았다.
6. Unity 운영 창에서 자신의 OAuth 값과 **프로젝트 ID**를 입력하고 `연결 설정 저장 (이 PC만)` → `운영자 로그인`. 기본 브라우저에서 계정 선택/동의 후 Unity로 돌아온다. 임의 사용 가능한 포트의 `http://127.0.0.1:<port>/` loopback 콜백을 사용한다. 고정 웹 redirect URI/호스트/임베디드 웹뷰/OOB 복사 인증은 사용하지 않는다.
7. `프로젝트 연결 · 현재 게시본 불러오기`로 GET 성공을 확인한다. 기존 초안을 교체하므로 먼저 초안을 저장한다. 읽기 권한만 있을 수도 있으므로 수정 권한은 다음 validate_only 요청에서 검증한다.
8. 이벤트 편집 → `검증 · 변경 내용 확인` → 이전/새 이벤트 JSON과 대상 프로젝트·기반 버전 확인 → `Remote Config에 게시` → 최종 확인. 키 입력이나 초안 저장으로 게시되지 않는다.

## 인증 및 안전한 로컬 저장

- 관리자 코드는 Scripts/Editor 아래이며 플레이어 빌드에 포함되지 않는다. 게임 FirebaseAuth 세션/토큰을 사용하지 않는다.
- PKCE S256, 매 로그인 무작위 verifier/state, loopback IP 리스너, state 검증, 3분 로그인 제한, 취소/실패 처리를 구현했다. Access token 만료 전 갱신, API 401 시 1회 갱신 재시도, invalid_grant 등은 재로그인 안내.
- 현재 운영자 인증 저장 지원 OS는 **Windows Editor**. DPAPI CurrentUser로 암호화한 `%LOCALAPPDATA%/LocalReferenceEventOperator/operator.dpapi`에 access/refresh token과 연결 설정을 저장한다. Assets/Resources/PlayerPrefs/EditorPrefs/Git/빌드에 운영자 토큰을 저장하지 않는다. macOS/Linux에서는 인증 저장을 차단하며 평문 대체 저장은 없다. Android/iOS 런타임 지원과 운영 도구 OS 지원을 구분한다.
- 로그아웃은 이 PC의 토큰을 지운다. Google 계정의 앱 동의 자체를 철회하려면 Google 계정 > 서드 파티 연결에서 별도로 처리한다.
- 초안은 같은 프로젝트 밖 폴더의 `draft-<project>.json`에 명시적으로 저장한다. JSON 내보내기 파일에는 이벤트만 포함한다. 공유 기본값에는 사용자 OAuth/프로젝트 ID가 없다.
- 서버 응답의 토큰/원문 오류를 로그에 출력하지 않는다. 서비스 계정 키는 사용하지 않는다.

## 게시 안전성과 제한

GET 원본 템플릿을 deep clone하여 이벤트용 파라미터 하나만 수정한다. 그룹에 이미 있는 키는 그 위치를 유지한다. 다른 파라미터·그룹·조건은 보존하며 서버 관리 version 메타데이터만 요청에서 제외한다. 이벤트 키 자체에 conditionalValues가 있으면 전역 편집 도구가 이를 자동 제거하지 않고 중단한다.

`PUT ?validate_only=true` 후 사용자가 검토한 동일 템플릿/원본 ETag로 PUT한다. Accept-Encoding:gzip 및 If-Match를 사용한다. `If-Match:*`는 거부한다. 409/412 충돌은 재조회/재검토가 필요하며 자동 병합·강제 덮어쓰기 하지 않는다. 400 검증/버전 오류, 401 인증, 403 권한/API, 429 제한, 네트워크/5xx를 안내한다. 게시 결과 불명 시 자동 재게시하지 않는다. 창 닫기/로컬 취소가 이미 보낸 서버 게시를 취소하는 것은 아니다. 게시 시도 후에는 게시본을 새로 조회해야 다음 게시가 가능하다.

공식 제한(확인일 2026-11-29): 템플릿 종류별 파라미터 3,000개, 프로젝트 조건 2,000개, 키 256자, 전체 값 문자열 합계 1,000,000자. 이 프로젝트는 기존 이벤트 JSON 상한 **256KiB UTF-8**, 이벤트 100개, 제목 120자, 설명 2,000자, 보상 배열 20개를 유지한다. 전체 값 길이 로컬 검사와 Firebase 서버 검증을 함께 사용한다. 파라미터는 클라이언트가 읽을 수 있으므로 비밀 데이터를 넣지 않는다.

## 게임 조회/캐시/수령

- 앱 서비스가 UI와 독립적으로 조회한다. UI 열기/수령마다 통신하지 않는다. 정상 자동 조회와 수동 조회 모두 최소 30분. Firebase SDK MinimumFetchInterval=1,800,000ms 및 FetchAsync(30분), fetch timeout 15초.
- 요청 전 다음 조회 시각을 별도 파일에 기록해 재시작도 간격을 우회하지 않는다. 실패도 30분 뒤 재시도하며 SDK throttling 종료 시각이 더 늦으면 이를 따른다. 실시간 리스너/강제 fetch는 사용하지 않는다.
- `events-firebase-v1.json` 및 .bak에 검증된 JSON만 원자 기록. 손상/미지원 스키마/revision 역행/동일 revision 내용 변경/기존 ID 타입 변경은 정상 캐시를 덮어쓰지 않는다. SDK ActivateAsync는 SDK 값을 읽기 위한 단계이며 게임 적용은 별도 검증 후에만 한다.
- 최초 조회 실패는 내장 기본값. 정상 빈 events=[]는 캐시하고 재실행해도 기본 이벤트를 되살리지 않는다. 오래된 Docker 캐시/로컬 예제 캐시는 자동 이관하지 않는다.
- 이벤트가 없으면 연결 안내와 새로고침 포함 영역을 숨기되 서비스 조회는 계속한다. 새 이벤트가 오면 다시 표시한다.
- 7일 접속: KST 하루 한 단계, 비연속 허용, 미접속 유지, 날짜별 복수 보상, 7회 완료. 1회 선물/스테이지 달성은 회차당 한 번. 수령 식별자 eventId+occurrenceId 유지.
- 코인/하트/아이템/수령 기록은 기존 LocalProgress.Commit 하나로 저장. 미등록 아이템/아이콘은 임의 대체하지 않으며 해당 이벤트 수령을 차단한다. 운영 창에서는 이런 설정 게시를 검증 단계에서 거부한다.
- 시각은 기기 UTC+9이며 서버 권위 시각/다중 기기 중앙 수령 원장으로 바뀐 것은 아니다.
- Editor Play에서는 실제 외부 자동 조회를 하지 않는다. 격리 UI 검증/로컬 미리보기와 모바일 실제 fetch를 구분한다. 실제 Firebase 인증·게시·모바일 수신은 설정 준비 후 별도 검증한다.

## 비용과 쿼터

2026-09-01부터 적용된 공식 가격 기준: Spark는 프로젝트당 **하루 100,000 fetch 무료**. 최초 초과에 30일 유예가 있고 이후 초과 요청은 제한될 수 있다. Blaze는 무료 구간 이후 10,000,000건/일까지 $0.000006/건, 초과분 $0.000001/건이다. Spark 시작에는 결제 계정이 필요 없다. 이 작업에서는 결제 계정 연결/요금제 전환을 하지 않았다. 30분 연속 이용은 기기당 하루 최대 약 48회 시도이므로 이용자 수와 다른 fetch 사용량을 함께 관리한다.

공식 근거:
- [Google Desktop OAuth/PKCE/loopback](https://developers.google.com/identity/protocols/oauth2/native-app)
- [Remote Config REST·IAM·ETag·validate_only](https://firebase.google.com/docs/remote-config/automate-rc)
- [Unity Remote Config](https://firebase.google.com/docs/remote-config/unity/get-started)
- [SDK ConfigSettings](https://firebase.google.com/docs/reference/unity/struct/firebase/remote-config/config-settings)
- [제한](https://firebase.google.com/docs/remote-config/quotas-limits)
- [현재 가격](https://firebase.google.com/docs/remote-config/pricing)

## 검증과 복구

### Docker 제거 후 재확인 — 2026-11-29

- Unity 런타임/운영 창 및 현행 AgentScripts에 과거 eventsUrl/catalogUrl/EventEndpointCache/API 경로 참조가 남아 있지 않음을 검사했다. 폐기된 ConfigureEventAPI, VerifyEventAPI, VerifyLiveEvents는 아무 설정 변경/요청 없이 현행 검사 경로를 안내한다. 원본은 `Backups/20261129-event-standalone-audit`에 보관했다.
- `AgentScripts/VerifyStandaloneEvents.cs`: 실제 운영자 GET → 기존 템플릿에서 검증용 이벤트1개를 추가한 후보를 생성 → **validate_only=true** → 다시 GET하여 버전/ETag/전체 템플릿 동일 확인. 등록 후보4개가 서버 검증을 통과했지만 실제 게시 요청은0회다. 신규 이벤트를 실제 등록했다고 해석하지 않는다.
- 실제 Firebase SDK 조회가 Success/RemoteValue이며 관리자 GET의 이벤트 JSON과 정확히 일치했다. Temp 캐시 재읽기와 PreviewScene에서 7일 출석 선물·환영 선물·스테이지3 도달의3종 UI를 확인했다. 에디터 운영 서버나 Docker 호출 없이 동작했다.
- 게시 템플릿 버전1, 이벤트 revision2 그대로. eventId/occurrenceId/기간/보상 포함 전체 게시 내용 불변. 기존 persistentDataPath 7파일 해시 동일, 실제 수령0회, Play Mode 미진입.
- Firebase 격리58개 재통과(캐시·빈 목록·수령 기록 유지·게시 실패/충돌 등). Unity 컴파일 성공, 현재 콘솔 오류0. 결과: `Docs/Verification/Events-Standalone-20261129.json`.
- 실제 PUT 게시 성공은 앞선 승인 게시 때 확인한 결과다. 이번에는 게시 내용을 보존하기 위해 등록 경로의 서버 사전 검증까지만 했다. Android/iOS 실기기 수신은 여전히 후순위다.

변경 전 복구 자료: `Backups/20261129-before-remote-config-014940` (MobileGameFramework, Docs, AgentScripts, README, manifest/lock). 기존 SDK를 재설치/업그레이드하지 않았다. 복구는 Unity를 정상 종료하고 필요한 파일을 백업과 대조해 되돌린다. 새 파일 및 LegacyUnity로 보관한 파일도 대조해야 하며 백업을 무조건 덮어쓰는 자동 복구 스크립트는 제공하지 않는다.

격리 검사 진입점: `unity command run_script --file AgentScripts/VerifyFirebaseEvents.cs --entry RunFirebaseEventChecks.Main --caller plugin --skill unity-cli --project-path D:/Projects/LocalReference --format json`.
테스트 본체는 Editor/Tests/VerifyFirebaseEvents.cs이며 Unity 정상 컴파일 참조를 사용한다. Pipeline의 자체 System.Net.Http 4.0 참조와 Editor 4.2 참조 차이를 피하기 위한 얇은 실행 래퍼다. 검사 파일은 Temp의 고유 디렉터리에 보관한다. 실제 사용자 저장/인증/게시에는 접근하지 않는다.

### 2026-11-29 전환 검증 결과

- Unity 6000.3.20f1 정상 Editor 컴파일 통과. Firebase SDK/manifest/lock 업그레이드 없음.
- Firebase 전환 격리 검사 56개 통과: JSON/스키마/캐시/빈 목록/타입·revision 보호, 템플릿·조건·그룹 보존, PKCE/state/취소, DPAPI 메모리 왕복, HTTP If-Match/409·403·429·500/401 갱신, 주기 제한, 수령 기록 유지.
- 기존 이벤트 회귀 32개 통과: 한국 날짜 경계·비연속 접속·복수 보상·중복·원자 저장 등. 실제 사용자 보상 수령 없음.
- PreviewScene UI 4개 통과: 빈 목록 숨김→이벤트/새로고침 재표시→빈 목록 숨김, UI 갱신 자체 무통신. 실제 씬/저장/네트워크를 건드리지 않았다.
- 운영 창 기본 상태와 펼친 편집 상태를 네이티브 캡처로 확인. 제목/버튼/이벤트 필드/배열/스크롤/로컬 검증 표시 확인. 최초 화면 픽셀 캡처는 가려진 다른 앱을 찍어 증거로 사용하지 않았다. 검증 중 추가한 미저장 이벤트는 기본 초안으로 복원했다. 재컴파일 때 나타난 Android auto-resolution 안내는 Skip했으며 SDK를 다시 설치하지 않았다.
- 실제 Google OAuth 로그인·토큰 갱신·Firebase GET/validate/publish·모바일 SDK 수신·Android/iOS 빌드/실기기 검증은 수행하지 않았다. OAuth 클라이언트/대상 프로젝트/IAM을 준비하고 변경 내용을 확인한 뒤 실제 검증해야 한다.
- 백업 해시 대조상 기존 MobileGameFramework에서 바뀐 파일은 이벤트 서비스/캐시/설정/운영 창뿐이다. 로그인/EOS/광고/IAP 코드와 기존 수령 로직(GameEvents/LocalProgress)은 유지했다.

최종 상태 확인: Unity recompile_status=completed, compilationFailed=false, 현재 consoleErrors=0/consoleWarnings=0. Pipeline 누적 버퍼의 과거 오류1/경고11과 구분한다. 마지막 코드 보완 후 Firebase 격리 56개 재통과. Play Mode는 실행하지 않았고 실제 사용자 저장/구매/삭제를 시험하지 않았다.

## 2026-11-29 운영자 실제 연결 검증

- 사용자 승인으로 Desktop OAuth 생성 후 cloud-platform 범위로 Google 사용자 인증 성공. 게임 Firebase Authentication과 별도.
- 액세스/갱신 토큰은 프로젝트 밖 Windows DPAPI 저장소에 저장하고 재로드 확인. 다운로드한 Desktop OAuth JSON 원본은 같은 로컬 폴더에 보존하며 게임/공유 프로젝트에 포함하지 않는다.
- Unity 운영자 API로 대상 프로젝트 Remote Config GET 성공, ETag 확보. 현재 응답은 빈 템플릿 `{}`. 조회 성공은 게시 권한 검증 완료를 뜻하지 않는다.
- 실제 응답의 따옴표 없는 ETag가 .NET typed parser에서 누락되는 문제를 수정: 원시 헤더를 그대로 보존하고 If-Match에 전달. 격리 검사 58개 통과. 현재 Unity 컴파일 성공 및 콘솔 오류/경고 0.
- 3종 로컬 초안은 운영 창과 프로젝트 밖 초안 저장소에 유지. 실제 validate PUT/게시/모바일 수신은 수행하지 않았다. 게시 전 내용과 기간 확인 필요.
- 공식 허용 scope: https://firebase.google.com/docs/reference/remote-config/rest/v1/projects/getRemoteConfig

- 2026-11-29 게시 전 최종 검증: 사용자 승인 기간/보상/eventId/occurrenceId 유지, 3종 설명만 게시용으로 변경(갱신 시각 메타데이터 포함). 기존 초안 백업. 로컬 모델/아이템/아이콘 검증 및 Firebase validate_only 성공. 검증 전후 GET 템플릿·ETag 동일 확인. 실제 게시하지 않음. 결과: Temp/EventOperatorSetup/20261129-034843/final-validation.json, 게시 검토본: reviewed-template.json. 실제 게시 승인과 모바일 수신 검증은 남음.

## 2026-11-29 실제 Remote Config 게시 완료

- 사용자가 검증본 게시를 명시 승인한 뒤 Unity 운영자 API로 ETag 조건부 게시 성공.
- 대상 YOUR_PROJECT_SETTING, Remote Config 템플릿 버전 1, 이벤트 문서 revision 2. 게시 시각 한국 시간 2026-11-29 13:10:44.
- 게시 후 GET으로 이벤트 JSON 문자열 및 서버 버전 메타데이터를 제외한 템플릿 전체가 검토본과 일치함을 확인.
- welcome-week / welcome-gift / stage-three 및 occurrenceId=demo-2026 유지. 사용자 진행도와 수령 저장은 접근/수정하지 않음.
- 게시 전 원본과 응답 및 재조회 증거: Temp/EventOperatorSetup/20261129-034843 (publish-verification.json, published-verified.json, before-publish-*.json).
- 모바일 SDK의 실제 수신과 Android/iOS 실기기 검증은 아직 수행하지 않음. 에디터 자동 런타임 조회 비활성 정책은 유지.

## 2026-11-29 Unity Editor 실제 SDK 수신 격리 검증 완료

- 별도 이름의 FirebaseApp과 FirebaseRemoteConfig 인스턴스로 게시된 mobile_game_events_v1을 실제 Fetch/Activate. 운영자 REST 조회가 아닌 런타임 SDK RemoteValue이며 승인된 게시 JSON과 정확히 일치(revision 2).
- 기존 FirebaseEventSource.Fetch를 사용하되 별도 SDK 인스턴스 및 Temp 경로 주입. 기본 인스턴스의 RC 설정/캐시와 게임 저장을 사용하지 않음. 30분 fetch 설정 유지.
- PreviewScene에서 실제 GameEventService.Build/Refresh와 기존 프리팹을 사용하여 출석/환영/스테이지 이벤트 3종 라벨, 보상/기간 데이터와 새로고침 컨트롤 생성 확인. Temp 캐시 재로드도 통과. 픽셀 렌더링 스크린샷 검증은 아님.
- Play Mode/실제 보상 수령 실행 없음. 기존 persistentDataPath 파일 7개 검사 전후 해시 동일. 격리 진행도와 수령 기록도 UI 구성 전후 변경 없음. 임시 씬과 별도 앱은 검사 후 해제.
- 검사 중 GameEventService의 static Reset 이름이 Unity Reset 메시지와 충돌하여 오류를 발견, ResetStatics로 이름 변경 후 동일 검증 재통과. 원본은 Backups/20261129-live-event-preview에 보존.
- 증거: Temp/LiveFirebaseEvents-YOUR_SERVICE_ID/verification.json. 검사: AgentScripts/VerifyLiveFirebaseEventView.cs.
- Android/iOS 실제 빌드·실기기 SDK 수신은 여전히 후속 작업. 에디터 일반 자동 조회 비활성 유지.

## 이벤트 이미지 ID (2026-11-29)

- 이벤트의 선택 필드 `imageId`는 대표 이미지, `days[].imageId`는 날짜별 출석 카드 이미지다. 기존 `iconKey`(로비 이벤트 버튼 아이콘)는 별개로 유지한다.
- 예시(문서 일부): `"imageId":"welcome_banner"`, `"days":[{"day":1,"imageId":"attendance_day1","rewards":[{"kind":"coins","amount":100}]}]`. 실제 출석 문서는 기존대로 날짜 7개 및 필수 필드를 모두 포함한다.
- Unity `Resources/EventSettings`의 **Images**에 `id`와 Sprite를 등록한다. 운영 창 하단의 로컬 등록 정보에서 에셋을 선택할 수 있다. 이미지는 빌드에 포함하고 JSON/Remote Config에는 ID만 저장한다. URL/이미지 바이너리/다운로드 기능은 추가하지 않았다.
- ID는 영문/숫자/밑줄/하이픈 1~64자. `"imageId":""` 또는 필드 생략은 이미지 없음이다. null·숫자·URL은 검증 실패. 이미지가 없으면 영역 자체를 접어 텍스트 카드로 표시한다. 등록된 이미지를 다른 ID로 교체하거나 빈 문자열로 제거한 뒤 기존 게시 검증/확인 절차를 사용한다.
- 게시 검사에서 미등록 ID·중복 등록·Sprite 누락을 거부한다. 게임에서 존재하지 않는 장식 이미지 ID는 대체하지 않고 숨긴다. 이미지 누락으로 보상/수령 조건을 바꾸지 않는다. 미등록 보상 아이템 및 기존 iconKey의 검증 정책은 유지한다.
- **배포 순서:** 이미지 ID 필드를 지원하고 해당 Sprite를 포함한 게임 빌드를 먼저 배포한 뒤 이미지 ID가 있는 설정을 게시한다. 이번 클라이언트는 기존 schemaVersion 1의 이미지 없는 JSON을 수용한다. 이전 클라이언트는 strict unknown-field 검증으로 새 imageId 필드(빈 값 포함)를 거부하고 이전 정상 캐시를 유지할 수 있다. 새 이미지 자체를 Remote Config만으로 배포할 수 없다. 현재 운영 게시본은 수정하지 않았다.
- 이미지 변경은 eventId/occurrenceId/수령 기록에 영향을 주지 않는다. 실제 이벤트/기간/보상 변경 없음. 격리19개 통과, 기존 저장7파일 SHA256/파일 목록 동일, 인증/게시/네트워크 호출0회. 결과: Docs/Verification/EventImages-20261129.json. 백업: Temp/restore/20261129-event-image-ids. 실제 이미지 디자인과 실기기 레이아웃 검증은 후속 작업.

## 2026-11-29 보유량 UI 및 게임 연결 준비

로비 프로필에서 보유 아이템 이름/수량을 확인하고 미등록 ID도 보존한다. 빈 목록·0수량 제외·긴 목록 스크롤·열린 창 갱신을 지원하며 자동 지급/소비는 하지 않는다.

계정 삭제 완료가 확정된 경우에만 확인 후 새 게스트 진행도로 재개한다. 기존 진행도/백업은 앱 저장 영역의 별도 보관 경로에 남기고 기기 설정·독립 결제 원장·삭제 완료 UID 차단 표식을 유지한다. 저장 실패/결과 불명/대상 불일치에서는 진행하지 않는다. 실제 삭제 서버는 별도 구현 대상이다.

GameStageBridge와 게임 씬 연결 창을 추가했다. 게임 씬과 규칙 자체는 만들지 않았으며 기존 stageScenes 설정도 그대로다. 사용법은 [Game-Integration-Guide.md](Game-Integration-Guide.md), UI 검증은 [Editor-UI-Integration-QA.md](Editor-UI-Integration-QA.md), 남은 범위는 [Remaining-Work.md](Remaining-Work.md) 참조.

개발 환경에서 기존 격리367개와 카드 배치 검사를 수행했고, 이후 신규 재개/게임 연결 경로25개가 통과했다. 기존 저장7파일 해시 불변, 실제 구매/계정 삭제/네트워크 요청 없음. 실제 서버·모바일·신규 게임 씬 전환은 미검증이다. 이번 배포는 코드/문서만 포함하며 개인 설정·게임 저장·복구본·임시 세션·검증 원본 JSON은 제외했다.
