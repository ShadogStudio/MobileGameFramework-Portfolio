> **현재 이벤트 구성 — 2026-11-29:** 이벤트 운영은 Firebase Remote Config로 전환했다. 이전 Docker 운영 방침과 '우선 기록만' 지시는 이번 구현 요청으로 대체됐다. Unity 운영 창의 별도 Google Desktop OAuth, 이벤트 JSON 단일 파라미터, ETag 게시 및 SDK 30분 조회 구조를 사용한다. 설정/비용/실제 검증 제한은 [Event-Integration.md](Event-Integration.md) 참조. 아래 과거 Docker/API/서버 주소 관련 기록은 역사 자료다. 로그인·EOS·광고·IAP 및 결제 서버 인계 범위는 유지한다.
# 프로젝트 이동 및 새 Codex 채팅 인계

기록일: 2026-11-29 (한국 시간). 이 문서와 같은 루트의 실제 코드/설정을 우선한다. 이벤트 최신 결과는 마지막의 Firebase 이벤트 최신 인계 절에 통합했다. 이전 단계 기록과 최신 실제 검증을 구분한다.

## 1. 프로젝트와 사용자 의도

- 프로젝트: LocalReference / Mobile Game Framework. Unity 모바일 공통 프레임워크 포트폴리오.
- 기존 루트: `C:\Users\YOUR_USER\Documents\Projects\LocalReference`. 현재 루트는 `D:\Projects\LocalReference`이다.
- Unity 6.3 LTS `6000.3.20f1`, 현재 Android 대상. Android/iOS 양쪽 소스 지원.
- UI: 기존 uGUI / TextMesh Pro / IMGUI EditorWindow 유지. 로비 씬은 `Assets/Scenes/Lobby.unity`.
- 출시 목적이 아니다. 실기기 테스트는 후순위. Apple 계정 생성·실제 AdMob/미디에이션 운영 설정은 하지 않는다.
- 새 호스트 실제 배포는 하지 않는다. 서버 독립 배포본은 나중에 Git 공개 시 필요한 사람이 사용하도록 제공하는 자료다.
- 계정 삭제는 사용자가 필요한 기능으로 확정했다. 현재 UI/재인증/API 호출 기반만 있고 실제 삭제 처리는 아직 미구현.
- 사용자에게 이미 허용받은 일반 구현/검증을 반복 승인받지 않는다. 실제 사용자 계정 삭제·구매를 테스트 명목으로 실행하지 않는다.
- 이동 점검 후 사용자 요청으로 Firebase 이벤트 전환·실제 게시·에디터 SDK 격리 검증까지 완료했다. 별도 서버 개발은 실행하지 않았다.

## 2. 이동 시 필수 확인

- 마지막 확인 C 드라이브 여유 약 0.82GB, D 약 465GB. Unity Low disk space 모달 발생. 경고창만 닫았고 파일 삭제/정리는 하지 않았다.
- Unity 창 제목에 Lobby* 표시가 관찰되었다. 이동 전에 사용자가 보존할 씬/에셋 변경을 저장하고 Unity를 정상 종료한다. 자동으로 씬을 덮어쓰거나 에디터를 강제 종료하지 않는다.
- 이동 후 검증 전에는 원본을 보존한다. 같은 프로젝트 사본 두 개를 동시에 열고 명령을 보내지 않는다.
- **Assets(모든 .meta 포함), Packages, ProjectSettings, Vendor**는 필수다. Vendor는 캐시가 아니라 manifest의 file: 의존성이므로 누락하면 SDK가 깨진다.
- Docs, AgentScripts, Server, README.md도 함께 보존한다. Config/Web 및 Firebase 설정 파일도 현재 작업 보존 목적에서는 함께 유지한다. 용도를 확인하지 않고 삭제하지 않는다.
- Library/Temp/Logs/obj/생성된 csproj·솔루션은 재생성 가능하다. 다만 Temp/restore와 Backups, Builds는 작업 복구/검증 자료를 포함하므로 삭제 전 별도 보관 여부를 판단한다. 프로젝트 사본을 만들 공간이 없다고 원본을 먼저 지우지 않는다.
- Library를 빼면 첫 import/Android 의존성 해석에 시간이 걸린다. 전역 Unity/Gradle/SDK 캐시나 사용자 AppData가 자동으로 D로 이동하는 것은 아니다.
- 기존 로컬 진행도·이벤트 캐시·구매 기록은 `Application.persistentDataPath`에 있어 프로젝트 폴더 밖이다. 폴더 이동을 저장 데이터 초기화로 간주하지 않는다. 필요하면 Unity에서 실제 경로를 조회하여 별도 보존한다.
- 새 Codex 프로젝트는 이동한 폴더를 workspace로 연다. 기존 채팅의 writable root는 이전 경로에 묶여 있으므로 새 위치에서 새 채팅을 시작한다.
- Unity Hub에서 새 루트를 추가하고 동일 버전으로 연다. Pipeline/CLI는 새 `--project-path`로 다시 확인한다. 이전 PID/포트/창 ID는 재사용하지 않는다.
- manifest의 Vendor 의존성은 상대 경로이다. 과거 이벤트 서버 폴더 열기 버튼은 Firebase 전환 때 제거됐다.

## 3. 현재 기능별 상태

### 로비/진행도
- 프로필, 설정, 하트/코인, 공통 팝업, 데이터 기반 상점/랭킹/이벤트, 안전 영역/가로세로 대응, 로컬 원자적 저장 및 자동 저장 큐 구현.
- `Assets/MobileGameFramework/Settings/LobbyCatalog.asset`의 stageScenes는 빈 배열. 실제 게임 씬은 없음. StageSession의 하트 소비·클리어·진행도 저장·로비 복귀 기반은 구현.
- 포션/티켓은 보유 수량 데이터와 보상 매핑이 있으며 게임 내 사용 효과는 미정. 보유량 표시 UI 보완은 후속 후보.

### 광고
- Google Mobile Ads 11.7, AdMob 테스트 모드, 플랫폼별 앱/광고 ID 에디터, Unity Ads 미디에이션 어댑터 준비.
- 테스트 모드에서는 Google 테스트 ID를 사용. 실제 광고 노출은 기기 미검증. 운영 광고 계정/미디에이션 그룹은 범위 제외.

### 로그인/EOS/계정
- Firebase App/Auth 14.2, Google/Apple 로그인 코드, Google 제공자 설정. Apple 운영 설정은 미완료이며 의도적으로 제외.
- Firebase 로그인 세션 복원, 로그아웃/전환, 제공자 표시, 재인증 구현.
- EOS 6.3, Firebase ID token 기반 Connect, 개인 progress-v1.json 저장·조회·소유자 확인·로컬/서버 선택·자동 업로드 연결.
- Windows EOS 초기화/설정 조회와 격리 검사 성공. 모바일 인증 및 실제 사용자 파일 업로드/다운로드 왕복 성공을 의미하지 않음.
- 삭제는 확인 UI/재인증/HTTPS endpoint 호출 기반만 있음. Firebase 계정과 EOS 데이터의 실제 서버 정리·실패 복구는 아직 미구현.

### 확정 계정 데이터 정책
- 서로 다른 진행도는 **합산하지 않고 한쪽을 선택**.
- 계정 전환은 이전 서버 저장 성공 후 대상 계정 데이터를 불러온다. 이전 서버 데이터는 유지하고 이전 로컬 진행도/순환 백업은 교체한다. 저장 실패 시 전환을 보류하며 기기 설정과 독립 결제 원장은 유지한다.
- 기존 저장을 덮어쓸 때만 대상/양쪽 진행도/저장 시각을 보여주고 명시적 확인.
- 미저장 변경을 조용히 버리지 않음. 게스트에서 신규 계정으로 이전 가능, 기존 서버 저장이 있으면 사용할 데이터 선택.
- 구매 원장/소유권은 진행도 선택으로 초기화하지 않음.
- 전환 정책은 2026-11-29 코드/격리 검사에 반영했다. 실제 모바일 인증·EOS 왕복과 일반 데이터 선택 확인 UI·동시 저장 충돌은 미완료. 최신 계정 전환 인계 절 참조.

### 랭킹
- EOS 조회·내 순위·상태/새로고침 UI·에디터 준비. 기본 비활성, leaderboard ID 없음.
- 사용자가 기록 기준은 나중에 정하고 조회 기반만 요청. 점수 업로드·시즌·동점·EOS 정의/추가 권한은 미구현.

### 이벤트 — 현재 Firebase Remote Config
- 기존 Docker events/catalog API 운영은 이번 요청으로 대체했다. SDK 14.2.0 재사용, 전용 mobile_game_events_v1 파라미터, 30분 fetch 및 검증 후 정상 캐시 반영.
- 운영 창: Google Desktop OAuth/PKCE/loopback, Windows DPAPI 프로젝트 밖 저장, 프로젝트 연결, 초안/JSON, 세 이벤트 타입과 날짜별 복수 보상 편집, 검증/비교/명시적 게시.
- 원본 Remote Config 템플릿의 다른 파라미터·조건·그룹 보존, If-Match 충돌 거부. 게임 Auth와 운영자 인증 분리.
- 기존 수령 규칙·빈 목록 숨김 유지. 실제 OAuth/서버 검증/게시/GET 비교와 Editor 런타임 SDK 수신·격리 UI 검증 완료. 실기기는 나중에 한다. Editor 일반 자동 fetch는 계속 차단한다.
- 사용자가 기존 외부 Docker 이벤트 서버를 삭제했다. Unity 의존성은 없으며 복구/재배포할 필요 없다. 로컬 Server/GameEvents는 과거 소스로 남아 있고 Web/EventAdmin이나 외부 서버가 존재한다고 가정하지 않는다. 결제 서버 인계와 별개다.
- 상세 설치/비용/제한/검증은 Event-Integration.md 참조. Spark 100,000 fetch/일 무료 기준을 공식 문서에서 확인했으며 결제 계정/Blaze 전환은 하지 않았다.
### 결제: 가장 최근 구현
- Unity IAP 5.6.0. 상품 coins_100, 소모성 코인100. 실제 구매 enablePurchases=false. 스토어 상품/검증 URL/Google 공개 키는 미설정.
- `Tools > Mobile Game Framework > 인앱 결제 설정 (Unity IAP)`에서 아래 3모드 선택:
  - 서버 전용(기본값)
  - 로컬 전용
  - 서버 우선·장애 시 로컬 대체
- 혼합 모드: `장애 시 로컬 검증 후 먼저 지급` 토글. 꺼짐이면 서버 확인까지 지급 보류. 켜짐이면 검증 후 먼저 지급하되 서버 확인 전 스토어 확정 보류.
- Android 로컬은 CrossPlatformValidator + Google 라이선스 공개 키로 서명 검증 및 purchaseToken/앱/상품/상태/계정/수량 확인. 에디터 빌드에서는 Android 검증 코드가 전처리로 제외됨.
- iOS 로컬은 Unity IAP StoreKit 2가 전달한 verified PendingOrder 사용. JWS 본문 대조는 별도 서명 검증을 대체하지 않음. StoreKit1은 로컬 경로 거부.
- 로컬 모드에서도 기존 Firebase 로그인/EOS 진행도 선택·저장 조건은 유지됨. 결제 검증 서버가 없다는 뜻이며 완전 오프라인 결제 시스템이 아님.
- fallback 대상: 연결 실패/HTTP408/429/502/503/504. 명시적 거부, 나머지 HTTP 오류(500 포함), 잘못된 성공 JSON, verified=false, UID/상품/거래/지급량 불일치는 우회하지 않음.
- `IapValidationJournal`: 선택 가능한 진행도와 별도의 iap-validation-v1.json. 거래 해시/UID/상품/수량/서버주소/대기/지급 시작·완료 기록. 원문 영수증·인증 토큰 저장하지 않음. 스토어의 미완료 구매 조회로 원문 재확보.
- 서버 대기 거래는 모드를 바꿔도 서버 확인 의무 유지. endpoint 변경 시 이전 대기 거래를 새 서버로 자동 전송하지 않음.
- 과거 진행도를 골라 구매 마커가 사라졌으면 자동 재지급하지 않고 구매 반영 저장 복구 필요 상태. 기기 삭제/파일 변조/다중 기기까지 중앙 원장 수준으로 보장하지 않음.
- 장기간 미확정 구매는 스토어 자동 환불 가능. 환불 정산·지급 ACK·재설치/다중 기기 대조는 서버 후속 범위.
- **서버는 구현하지 말라는 사용자 지시를 준수했다.** DockerPortfolio에 전달할 계약/요구사항만 `Docs/IAP-Server-Handoff.md`에 작성했고 복사 가능한 메시지도 제공했음. 다른 채팅에서 개발을 시작/완료했는지는 미확인.

## 4. 검증 상태와 재실행 주의

최근 완료:
- VerifyIapValidationModes: 19개 통과(모드 분기, 거부/장애, 설정, 독립 journal, 소유자, 진행도 롤백).
- VerifyIapGrant: 8개 통과(원자 지급, 중복·재시작, 소유자, overflow, 이전 저장 호환).
- 마지막 Unity console_status: compilationFailed=false, consoleErrors=0, consoleWarnings=0. 과거 누적 counts에는 이전 오류가 남아 있으므로 현재 groundTruth와 구분.
- 에디터 검사는 실제 Android 서명 영수증/StoreKit 구매 검증 또는 모바일 빌드 성공을 의미하지 않음.

이전 완료 기록:
- 이벤트 로직32, API/캐시17, 독립 서버 Node19, Compose config 검사.
- 이벤트 숨김→재표시→숨김, 실제 게시 이벤트 수신/목록 확인.
- 랭킹 표시9, 로그인/EOS 관련 격리 검사와 로컬 저장/경제/UI 검사 기록은 각 상세 문서에 있음. 다른 시점 검사 수치를 무조건 합산해 최신 전체 검사로 표현하지 않음.
- Firebase 로그인 세션 복원까지 포함한 Android APK 성공 기록 있음. 이후 IAP/랭킹/이벤트 최신 변경은 해당 APK에 미포함.

주의:
- `AgentScripts/VerifyEventUI.cs`는 초기 welcome-week 등 오래된 fixture를 가정. 현재 API 데이터와 불일치하므로 무작정 실행하지 않음.
- VerifyLiveEvents/VerifyEventAPI는 서버 연결 설정·네트워크를 전제로 함. 공유 기본값은 서버 꺼짐이므로 사전조건 확인.
- AgentScripts의 Install/Build/Rebuild/Fix 계열을 복구 명목으로 전체 실행하지 않음. 초기 씬/카탈로그를 다시 만들거나 최신 상태를 덮을 수 있음.
- 최근 임시 검증: Temp/VerifyPublishedAttendance.cs, Temp/ConfigurePortableEvents.cs, Temp/OpenIapSettings.cs. Temp를 이동에서 제외해도 제품 코드에 영향 없음.

## 5. Unity 연결

기존 환경 CLI 1.1.0, Pipeline 0.8.0-exp.1. 설치 버전 명령은 underscore 방식이다. 새 버전 문서 예시를 그대로 쓰기 전 현재 CLI 검색/명령 스키마를 확인한다.

```powershell
unity command editor_status --caller plugin --skill unity-cli --project-path "새 프로젝트 절대 경로" --format json
unity command console_status --caller plugin --skill unity-cli --project-path "새 프로젝트 절대 경로" --format json
unity command run_script --file AgentScripts/VerifyIapValidationModes.cs --entry VerifyIapValidationModes.Main --caller plugin --skill unity-cli --project-path "새 프로젝트 절대 경로" --format json
```

- sandbox에서 Editor 미검출 시 실제 미실행으로 단정하지 않는다. 이전 환경은 require_escalated로 CLI 연결 필요.
- 기존 프로젝트 port7800/PID2332 정보는 과거 값일 뿐 새 프로젝트에 재사용하지 않는다.
- Android Auto-Resolution/Missing Signature/Low disk space 모달이 Pipeline을 막은 이력이 있다. timeout 뒤 실제 모달/컴파일 상태를 확인하고 같은 명령을 무한 반복하지 않는다.
- 이전 Low disk space는 CUA에서 Unity 하위 대화상자를 Raise한 뒤 Enter로 닫았다. 재컴파일 후 검사27개 성공.
- Unity Assets/씬/프리팹 직렬화 파일은 Editor API로 수정. 코드 변경은 일반 파일 편집 가능. 기존 SDK 설치/업그레이드를 무조건 다시 하지 않는다.

## 6. 외부 프로젝트와 비밀 정보

- DockerPortfolio 기존 위치: `PATH_TO_SERVER_PROJECT` (Unity와 별도 프로젝트).
- 이벤트 서버 실제 소스: `projects/game-events` 하위.
- 이벤트 접속 인계 파일: `PATH_TO_SERVER_PROJECT\secrets\game-events-access\unity-handoff.md`. 로그인 정보 포함. 읽더라도 비밀번호를 채팅/로그/공개 문서에 다시 출력하지 않는다.
- 이 문서에는 운영 URL/키/비밀번호를 복사하지 않았다. 필요하면 사용자 소유 비공개 인계 파일에서 확인한다.
- 현재 Unity에는 Firebase/EOS 앱 설정이 들어 있다. EOS 클라이언트/암호화 키의 프로젝트 저장과 빌드 포함은 이전에 사용자 승인됨. 이것은 Git 공개 승인이 아니다.
- Firebase 설정 파일, EOS 설정, 서비스 키, 백업/로그/로컬 데이터를 포함한 전체 공개 전 점검은 아직 안 했다. 단순 프로젝트 이동과 Git 공개 준비를 구분한다.
- 루트 .gitignore 내용은 현재 `*`이며 정상 공개 저장소 구성이 아니다. Git 저장/원격 백업 완료라고 주장하지 않는다. 파일은 디스크에 있음.
- Web/EventAdmin은 과거 자료로 보관한다. 현재 이벤트 운영은 Firebase Remote Config SDK를 사용한다.

## 7. 후속 작업

1. 폴더 이동 후 새 루트 인식·Vendor 복원·Unity 컴파일·Pipeline 연결·주요 에디터 메뉴 확인.
2. 사용자가 요청한 계정 삭제 실제 처리 설계/구현. 서버 담당 범위를 합의하며 실제 계정을 삭제하지 않고 격리 검증부터 진행.
3. 확정된 데이터 선택/전환 정책을 기존 코드/UI에 대조하고 보완.
4. DockerPortfolio 결제 서버 완료 시 최종 endpoint/계약/오류/대조 API 인계받아 Unity 연결. 이 채팅에서 서버를 임의 구현하지 않음.
5. 최소 플레이 씬, 아이템 보유량 UI, 상점/랭킹 시연 모드, 최신 통합 UI QA, 최신 Android 빌드는 후속 후보이며 임의로 새 게임 전체를 만들지 않음.
6. 실기기·Apple 설정·실제 운영 광고·새 호스트 배포는 현재 보류/제외 조건 유지.

## 8. 문서 읽는 순서

PROJECT-HANDOFF.md → Remaining-Work.md → Account-Management.md → IAP-Integration.md → IAP-Server-Handoff.md → Event-Integration.md → Event-Server-Distribution.md → Account-Integration-Status.md.

README/Confirmed-Goals-Audit/Lobby-QA의 초기 기록에는 이미 연결한 기능도 미연결이라고 적혀 있다. 날짜가 최신인 인계/서비스 문서와 실제 코드로 판정한다.

## 이동 후 점검 및 계정 코드 검토 — 2026-11-29 (이벤트 전환 전 기록)

현재 실제 프로젝트 루트는 `D:\Projects\LocalReference`이다. 위의 이동 전 기록보다 이 절을 우선한다. 사용자 후속 지시는 **우선 기록만**이며 아래 미해결 사항은 구현하지 않았다.

### 이동 점검 결과

- Unity 6000.3.20f1, CLI 1.1.0 / Pipeline 0.8.0-exp.1 연결 정상. Application.dataPath=`D:/Projects/LocalReference/Assets`. editor_status=ready, Play Mode 중지, Android 대상, 활성 씬 미저장 변경 없음. 샌드박스 내 unreachable은 밖에서 정상 연결을 확인했으므로 에디터 미실행으로 해석하지 않는다.
- Assets/Packages/ProjectSettings/Vendor/Backups 존재. Vendor 상대 의존성 5개 모두 존재. .meta 2,242개 확인. 개별 .meta가 없는 22개 항목은 모두 .androidlib 내부이고 라이브러리 루트 3개는 AssetDatabase GUID 인식 확인. 이전 원본 경로가 없어 이동 전후 전체 파일/해시 일치는 검증하지 못했다.
- 이벤트/IAP/계정 설정 에셋 로드 및 메뉴 실행 성공, EditorWindow 3개 생성 확인. 점검 종료 시 열린 상태이며 시각적 전체 UI QA는 수행하지 않았다.
- 최종 compilationFailed=false, compiling=false, consoleErrors=1, consoleWarnings=11. 오류는 미지원 `editor status` 호출 기록으로 C# 컴파일 오류가 아니다. 경고는 Firebase/EOS/IAP/Android 라이브러리의 SourceAssetDB와 디스크 수정 시각 불일치. 점검 중에도 같은 유형 경고가 추가돼 해결 완료로 보지 않는다. 콘솔 삭제/전체 재임포트/Library 삭제는 하지 않았다.
- 조사한 제품 코드/설정에는 이전 프로젝트 절대 경로가 발견되지 않았으나 문서 및 Library/.utmp 생성 캐시에는 남아 있다. AgentScripts/AuditLobbyInteraction.cs와 VerifyCommonPopup.cs에는 별도의 예전 C드라이브 검증 출력 경로가 있어 재실행 전 수정 대상이다.
- persistentDataPath 예시: `C:/Users/YOUR_USER/AppData/LocalLow/DefaultCompany/Mobile Game Framework`. 저장 내용은 수정하지 않았다.
- 이벤트 주소 비움/조회 꺼짐, 실제 구매 꺼짐, 계정 삭제 비활성/endpoint 미설정 확인. SDK 재설치, 실제 로그인/삭제/구매/배포는 하지 않았다. 기존 결제 검사 27개는 이번에 재실행하지 않았고 최신 Android/iOS 빌드도 미검증이다.

### 확정 계정 정책과 코드 차이 — 미해결

1. FirebaseAccountService.SignOut은 업로드를 중단하고 공용 로컬 진행도를 유지하지만 계정별 미동기화 저장을 보관하지 않는다. EosCloudSaveService.Select에서 서버 선택 시 LocalProgress.ApplySnapshot이 공용 저장을 교체한다. 이전 계정 미동기화 변경의 지속 보존을 보장하지 못한다. 일반 .bak는 계정별 보존 정책의 대체가 아니다.
2. EosCloudSaveService.Load는 서버 저장 유무와 무관하게 Conflict 선택 상태로 진입한다. 기기 선택은 기존 cloudOwner와 무관하게 대상 UID로 바꾼다. 단순 계정 전환/게스트 이전/다른 계정 진행도 이전을 구분해야 한다. 합산 없이 선택하는 구조는 정책과 일치한다.
3. LobbyController.AccountActionRow는 단순 전환에도 확인창을 표시하며, 실제 데이터 선택 확인은 일반 문구다. 대상 계정, 교체되는 저장, 양쪽 진행도와 실제 저장 시각 표시가 필요하다. 현재 deviceSavedAt은 시각 대신 '현재 기기의 진행도' 문구다.
4. FirebaseAccountService.DeleteAccount의 재인증→토큰 확보→로그아웃→HTTPS 요청→completed/UID 확인 기반은 존재한다. 실제 삭제 서버/부분 실패 복구/완료 상태 조회는 미구현이다. PopupHost.BindConfirm 기본 제한 20초와 AccountDeletionClient HTTP 제한 30초가 달라 완료 여부 불명 및 늦은 응답 처리도 보완 대상이다.
5. 삭제 서버 계약 필요: 계정 기준 멱등 처리, 재시도/상태 조회, 늦은 EOS 업로드 차단, Firebase/EOS 삭제 순서와 부분 실패 복구, 구매 원장 처리 및 EOS 사용자 제거 범위. 결제 서버는 별도 DockerPortfolio 개발 예정이며 완료를 가정하지 않는다.
6. IapValidationJournal은 진행도와 분리돼 있으며 소유권 대조와 과거 저장 선택에 따른 자동 재지급 차단이 구현돼 있다. 이번에는 코드 대조만 수행했다.

제품 코드/설정 수정과 원본/백업/로컬 저장 삭제는 하지 않았다. 프로젝트 이동과 Git 공개는 별개이며 공개 전 개인 설정 검토는 여전히 남아 있다.



## Firebase 이벤트 최신 인계 — 2026-11-29 (한국 시간)

이 절이 이전의 미인증/빈 템플릿/미게시/SDK 미수신 단계 기록을 대체한다. 다음 작업자는 게시를 반복하거나 SDK를 재설치하지 않는다. 실기기 테스트는 사용자가 나중으로 보류했다.

### 구현 및 서비스 경계

- 루트 D:\Projects\LocalReference, Unity 6000.3.20f1, Firebase Remote Config SDK 14.2.0 재사용.
- 이벤트는 Firebase Remote Config 단일 구성. Docker events/catalog API와 이중 구성 없음. Server/GameEvents 및 Web/EventAdmin은 과거 보관 자료이며 기존 외부 서버·컨테이너·실제 데이터는 삭제/중지하지 않았다.
- 로그인·EOS 저장·광고·결제의 서비스 구성은 변경하지 않았다. 결제 서버는 DockerPortfolio 별도 개발 예정이며 완료를 가정하지 않는다.
- 운영 창: Tools > Mobile Game Framework > 이벤트 설정. Google Desktop OAuth + PKCE + loopback, 게임 Firebase Authentication과 분리. firebase.remoteconfig가 실제 사용자 인증에서 거부되어 명시적 승인으로 openid/email/cloud-platform 범위를 사용한다. 넓은 scope이며 접근은 계정 IAM에 제한된다.
- Desktop 클라이언트 LocalReference Event Operator 생성, 실제 로그인 및 토큰 재로드 확인 완료. 액세스/갱신 토큰은 프로젝트 밖 %LOCALAPPDATA%/LocalReferenceEventOperator/operator.dpapi에 Windows DPAPI 암호화 저장. 다운로드한 Desktop OAuth JSON 원본도 같은 로컬 폴더에 보존되어 있으며 공개/빌드 대상이 아니다. 비밀 값은 문서/Assets/Git에 복사하지 않는다.
- 원본 템플릿을 읽고 mobile_game_events_v1만 변경하며 다른 파라미터·조건·그룹 보존. 원시 ETag와 If-Match로 충돌 거부, 자동 게시/강제 덮어쓰기 없음.
- 게임 SDK 30분 최소 fetch 간격 및 throttling 대응, 검증 후 정상 캐시 반영. 최초 실패는 내장 기본값, 정상 빈 목록은 그대로 적용하고 이벤트 영역/새로고침 숨김. UI 열기/수령마다 조회하지 않는다. 일반 Editor 자동 외부 조회 비활성 유지.

### 실제 게시된 3종 이벤트

- 대상 YOUR_PROJECT_SETTING (이번 실제 검증 대상이며 공용 기본값으로 하드코딩하지 않음).
- Remote Config 템플릿 버전 **1**, 이벤트 문서 revision **2**. 게시 시각 **2026-11-29 13:10:44 KST**.
- 공통 기간: **2026-11-29 00:00 이상 ~ 2026-12-13 00:00 미만 KST**, 모두 활성화.
- 회차는 모두 demo-2026. 기존 내장 이벤트와 eventId/occurrenceId가 같으므로 기존 수령 기록을 이어간다. 새 회차/재지급으로 임의 변경하지 않는다.

| 이벤트 / eventId | 보상 | 수령 조건 |
|---|---|---|
| 7일 출석 선물 / welcome-week | 1일 코인100, 2일 포션2, 3일 코인300, 4일 포션4, 5일 코인500, 6일 포션6, 7일 코인500+티켓1 | 한국 자정 기준 하루 1단계, 비연속 허용, 미접속일 유지, 7회 완료 |
| 환영 선물 / welcome-gift | 코인100 + 하트2 | 기간 중 해당 회차 1회 |
| 스테이지 3 도달 / stage-three | 코인300 + 티켓2 | 저장된 stage >= 3, 해당 회차 1회. 시작 전 도달도 인정 |

설명은 각 이벤트의 게시용 문구로 교체해 사용자 승인 후 게시했다. 보상 및 수령 기록은 함께 원자 저장하는 기존 로직 유지. revision/보상 수정으로 기록 초기화 금지. 미등록 아이템/아이콘 대체 지급 없음. 현재 하트 설정은 초과 보유 허용.

### 검증 결과와 한계

| 검증 | 결과 |
|---|---|
| 운영자 OAuth/프로젝트 조회 | 실제 Google 인증, DPAPI 토큰 저장/재로드, Remote Config GET 성공 |
| 게시 전 검증 | 로컬 모델/매핑 검사 및 실제 Firebase validate_only 성공. 검증 전후 템플릿·ETag 동일 |
| 실제 게시/재조회 | 사용자 승인 검토본을 조건부 게시. GET 이벤트 JSON 문자열과 서버 버전 메타데이터 제외 전체 템플릿 일치 |
| 격리 회귀 | Firebase 58개 통과(초기56 + 원시 ETag2). 기존 이벤트32/UI4는 이전 별도 실행 기록이며 이번에 모두 재실행한 것은 아님 |
| Editor 실제 SDK | 별도 이름의 FirebaseApp/RemoteConfig로 Fetch/Activate 성공, RemoteValue 및 승인 JSON 정확히 일치. 운영자 REST로 대체한 검사가 아님 |
| 격리 캐시/UI | Temp 캐시 재로드, PreviewScene에서 실제 GameEventService.Build/Refresh와 기존 프리팹으로 3종 라벨·기간/보상 데이터·새로고침 생성 확인. 픽셀 렌더링 스크린샷 QA는 아님 |
| 저장 보호 | persistentDataPath 기존 파일7개 검사 전후 해시 동일. Play Mode/실제 수령 미실행. 임시 진행도도 UI 구성 전후 변경 없음. 임시 씬과 별도 앱 해제 |
| 최종 Unity | 컴파일 성공, 현재 오류0/경고0. Pipeline 누적 과거 오류와 구분 |

### 증거·복구·재현

- 게시 증거: Temp/EventOperatorSetup/20261129-034843/의 events-draft.json, reviewed-template.json, final-validation.json, publish-verification.json, published-verified.json, before-publish-*.json.
- SDK/UI 증거: Temp/LiveFirebaseEvents-YOUR_SERVICE_ID/verification.json.
- 재현 검사: AgentScripts/VerifyFirebaseEvents.cs, VerifyFirebaseEventView.cs, VerifyLiveFirebaseEventView.cs. 마지막 스크립트는 실제 SDK 통신을 하므로 오프라인 검사와 구분한다.
- 실제 검증 중 수정: .NET typed ETag 파싱 누락을 원시 헤더 보존으로 해결. static Reset과 Unity 예약 메시지 충돌을 ResetStatics로 변경 후 실제 SDK/UI 재검증 통과.
- 복구본: Backups/20261129-before-remote-config-014940, 20261129-operator-oauth-scope, 20261129-live-event-preview. 문서 통합 전 기록은 Backups/20261129-event-handoff-consolidation에 보존.
- Temp 증거/Backups/로컬 저장은 임의 삭제하지 않는다. Git 공개 전 개인 설정·키·원본 OAuth JSON·백업·로그·저장 검토는 별도 미완료.

### 남은 작업과 금지된 자동 진행

1. Android/iOS 최신 빌드 및 **실기기 SDK 수신·재실행 캐시·백그라운드 복귀·throttling 검증은 나중에**. Editor 성공을 실기기 성공으로 해석하지 않는다.
2. 실제 EOS 수령 기록 왕복/다중 기기 정합성, 픽셀·스크롤·안전 영역 통합 UI QA는 별도 미검증.
3. 실제 운영자 토큰 만료/갱신·취소·권한 부족·동시 수정 충돌의 종합 시나리오는 미완료. 격리 검사 통과와 구분한다.
4. macOS/Linux 운영 도구가 필요하면 OS 보안 저장소 구현 필요. 현재 Windows DPAPI와 Android/iOS 런타임을 구분한다.
5. 계정 삭제 서버 및 계정 전환/데이터 선택 정책의 미해결 항목은 위 계정 검토 기록 및 Remaining-Work.md를 따른다.
6. 임의 재게시·새 회차·실제 수령/계정 삭제/구매·유료 플랜 전환·Cloud Functions·새 호스트 배포는 진행하지 않는다.

## 계정 전환 최신 인계 — 2026-11-29

**이 절이 위 이동 당시 계정 검토와 이전 로컬 보존 방침을 대체한다.** 사용자 승인 범위는 계정 전환 구현 및 격리 검증이다. 실제 계정 삭제나 기존 저장 데이터 변경은 하지 않았다.

- 전환: 이전 진행도 변경 잠금 → 기존 EOS 자동 저장 큐의 성공 확인 → 새 Google/Apple 계정 인증 → 대상 EOS 데이터 검증 → 이전 로컬 진행도와 순환 `.bak` 교체. 이전 계정 서버 저장은 유지하고 로컬 계정별 보관본은 만들지 않는다.
- 저장 실패/시간 초과/취소는 새 인증 전에 전환을 보류한다. 인증 취소/실패 및 같은 UID 재선택은 기존 진행도를 유지한다. 대상 저장 조회/검증/기기 쓰기 실패는 기존 로컬 진행도를 잠근 상태로 남겨 재시도하며, 실패를 빈 계정으로 오인해 초기화하지 않는다.
- 다른 UID로 전환하면 기기/서버 선택 대신 대상 서버 데이터를 적용한다. 서버 저장이 없다고 확인된 경우만 새 진행도로 시작한다. 타 계정의 진행도/재화/수령 기록을 합치거나 소유자를 바꿔 업로드하는 경로는 막았다.
- 기기 음량/효과음/진동 유지. 독립 `iap-validation-v1.json`은 그대로 보존한다. 진행도 내부의 결제 반영 표시와 이벤트 수령 기록은 대상 계정의 값을 사용한다. 이전 계정 구매 원장의 소유권/중복 지급 및 롤백 복구 검사는 유지한다.
- EOS SDK 이전 사용자 캐시는 동일 프로세스의 사용자 변경 때 공식 로컬 `DeleteCache`로 정리한다. 실제 서버 파일/계정 삭제 API는 추가하지 않았다. 공통 이벤트 설정 캐시는 유지한다.
- 복구본: `Backups/20261129-account-switch`. SDK 설치/업그레이드, 새 서비스/호스트 배포, Firebase 이벤트 재게시는 하지 않았다.

검증: Unity 6000.3.20f1 컴파일 성공, 현재 콘솔 오류0. `AgentScripts/VerifyAccountSwitch.cs`의 모의 저장·Temp 격리39개와 기존 `VerifyCloudSaveSafety.cs` 10개 통과. 기존 persistentDataPath 7파일의 목록·SHA-256 동일. 최신 증거: `Docs/Verification/AccountSwitch-20261129.json` (원본 `Temp/AccountSwitch-YOUR_SERVICE_ID/verification.json`). Play Mode·실제 인증·EOS 왕복·SDK 캐시 삭제·계정 삭제·구매·실제 보상 수령을 실행하지 않았다.

남은 작업: Android/iOS 실제 인증 취소/실패/같은 계정 재선택, EOS 두 계정 왕복과 SDK 캐시/프로세스 중단 복구, 일반 게스트/동일 계정 데이터 선택 확인 UI, 다중 기기 저장 충돌. 계정 삭제 서버 및 결과 조회·재시도 계약은 미구현이며 이번 변경에 포함하지 않았다. 상세 정책과 일반 로그아웃 차이는 Account-Management.md 참조.

## 계정 삭제 상태·재시도 계약 정리 — 2026-11-29

후속 사용자 요청으로 [Account-Deletion-Contract.md](Account-Deletion-Contract.md)를 작성했다. 문서만 변경했으며 런타임 코드/설정/기존 저장은 변경하지 않았다. 실제 계정 삭제, 인증, 서버 요청/배포와 실기기 검사는 수행하지 않았다.

- 현재 단일 POST와20초 UI/30초 HTTP 대기의 한계를 구분하고, prepare/confirm/status/retry 계약안을 정리했다.
- 삭제 전 안전하게 보관한 작업 증표로 Firebase 계정 삭제 후에도 상태를 조회한다. 응답 유실은 결과 불명으로 처리하고 같은 작업만 조회/재시도한다. 앱 재시작이나 창 닫기는 서버 취소가 아니다.
- 서버는 실행 동의/삭제 표식/작업을 영속 기록하고 단계별 재개·멱등 처리한다. 원래 UID/PUID에 대상을 고정하며 재가입 계정을 건드리지 않는다.
- EOS 직접 업로드는 서버 DB 표식만으로 차단되지 않는다. 실제 세션/권한/진행 중 쓰기 차단과 완료 검증 방법을 확인하기 전 삭제 활성화를 보류한다.
- 삭제 후 단말 정리, 구매 기록 및 증표/감사 기록 보존 범위는 별도 결정 항목이다. 계정 전환 정책을 삭제 정책으로 자동 확장하지 않는다.
- 모의 서버/임시 저장 기반 검사 시나리오를 작성했으나 아직 구현/실행하지 않았다. 삭제 서버와 상태 조회 클라이언트는 미구현이며 결제 서버 인계와 별도다.
- 문서 복구본: `Backups/20261129-account-deletion-contract`.

## 계정 삭제 Unity 클라이언트 최신 구현 — 2026-11-29

**이 절이 위 계약 작성 시점의 클라이언트 미구현 기록을 대체한다. 실제 삭제 서버는 여전히 미구현이다.** 사용자 요청에 따라 실제 서비스 대신 모의 transport와 임시 저장소로 구현/검증했다. 실제 삭제·로그인·EOS 요청·구매·기존 저장 변경은 실행하지 않았다.

- `AccountDeletionWorkflow`: 준비 멱등 키/증표의 선행 영속 저장, 실행 요청, 처리 상태 조회, 같은 작업 실패 재시도, 앱 재시작 복구, 상태 버전/UID/작업 ID 검증, 중복 실행 방지. 응답 유실은 결과 불명으로 보관하며 새 삭제를 만들지 않는다. 재시작한 prepared 작업은 사용자 재확인 없이 실행하지 않는다.
- `AccountDeletionClient`: v1 prepare/confirm/status/retry HTTPS adapter. Firebase 인증은 Bearer, 작업 증표는 X-Deletion-Token, 요청 멱등 키는 Idempotency-Key. 기존 단일 POST 서버와 호환되지 않는다. 주소는 현재 빈 기본값, 실제 삭제 설정 비활성 유지.
- `DeletionSecureStore`: 진행도와 별도 OS 보안 저장. Windows DPAPI, Android Keystore AES-GCM/noBackupFilesDir, iOS Keychain ThisDeviceOnly. 보안 저장 실패·손상 시 자동 실행과 업로드 차단, 평문 fallback 없음. Firebase 토큰은 영속 저장하지 않는다.
- Firebase 서비스에 재시작/포그라운드 복귀 조회 연결, 로그아웃 후 계정 관리의 삭제 상태 조회·같은 작업 재시도 UI 추가. 화면 표시 중 polling, 백그라운드/종결 상태 중지, 서버 재시도 대기와 통신 실패 지수 대기 적용. Editor 자동 네트워크 조회는 하지 않는다. 공통 확인창의 대기 종료와 서버 작업 취소를 구분한다.
- 진행도 생성 시 복구된 삭제 표식을 먼저 확인하며, 해당 계정의 진행도 변경/자동 업로드와 EOS 인증·쓰기 경로를 차단한다. 완료 후에도 표식을 유지해 잔여 진행도가 다시 업로드되지 않게 한다. 기기 설정·결제 원장·기존 진행도 파일은 보존한다. 완료 후 로컬 정리/사용 재개 정책은 후속 결정이다.
- 복구본: `Backups/20261129-account-deletion-client`. SDK 설치/업그레이드, 실제 서버 배포, 서비스 계정 키/개인 정보 추가는 하지 않았다.

검증 결과:

- Unity 6000.3.20f1 C# 컴파일 성공, 현재 콘솔 오류0. Android 보안 저장 Java bridge를 설치된 OpenJDK/android.jar로 javac 검사 통과.
- `AgentScripts/VerifyAccountDeletion.cs`: 모의 서버·Temp DPAPI 저장·PreviewScene UI 격리68개 통과. 요청 취소, 준비/실행/재시도 응답 유실, 재시작, 잘못된 응답, HTTP 오류/대기, 보안 저장 실패/손상, 로그아웃 상태 UI를 검사했다. 실제 네트워크0회.
- `VerifyAccountSwitch.cs` 회귀39개 통과. 두 검사에서 기존 persistentDataPath 7파일 목록·SHA-256 동일. Play Mode에 진입하지 않았다.
- 증거: `Docs/Verification/AccountDeletion-20261129.json`, `Docs/Verification/AccountSwitch-AfterDeletion-20261129.json`.

남은 검증/구현: 실제 서버 API와 EOS 늦은 쓰기 차단·UID/PUID 매핑·부분 실패 worker 재개, 증표 만료/분실 지원, 기록 보존 및 삭제 완료 후 단말 정리 정책. Android Keystore/iOS Keychain 실제 동작, iOS 네이티브 빌드/링크, 모바일 빌드/인증·서버 통합은 미검증이며 실기기는 나중에 한다. 모의 상태 전환 성공을 실제 서버 삭제 성공으로 해석하지 않는다. 상세는 Account-Deletion-Contract.md.

## Docker 이벤트 서버 삭제 후 단독 운영 재확인 — 2026-11-29

사용자가 기존 외부 Docker 이벤트 서버를 삭제했다. Unity 이벤트는 Firebase Remote Config 단일 구성으로 동작하며 기존 서버를 복구/배포하지 않는다. 이 절이 과거 외부 서버 보존/배포 폴더 안내보다 우선한다.

- 런타임/Editor/현행 AgentScripts에서 과거 eventsUrl/catalogUrl/EventEndpointCache/API 경로 참조0건 확인. 기존 서버 설정/검사 스크립트3개는 안전한 폐기 안내로 교체했다. 로컬 Server/GameEvents 소스는 삭제하지 않고 README/API 문서를 역사 자료로 표시했다.
- README, 이벤트 설치/배포 안내, 남은 작업, 새 채팅 지침 및 IAP 인계의 옛 이벤트 서버 전제 문구를 정리했다. IAP/계정 삭제 서버 구성은 변경하지 않았다.
- `VerifyStandaloneEvents.cs` → `VerifyStandaloneFirebaseEvents`: 실제 관리자 GET 성공, 검증용 이벤트1개를 추가한 후보4개가 Firebase validate_only 통과. 다시 GET하여 템플릿 버전/ETag/전체 내용 불변 확인. **실제 Publish 호출0회**, 기존 게시 버전1/revision2 유지.
- 실제 Unity Firebase SDK fetch Success/RemoteValue, 관리자 게시 JSON과 정확히 일치. Temp 캐시 재읽기 및 PreviewScene에서 7일 출석 선물/환영 선물/스테이지3 도달 표시 확인. 기존 저장7파일 해시 동일, 실제 보상 수령0회, Play Mode 미진입.
- Firebase 격리58개 재통과, Unity 컴파일 성공 및 현재 콘솔 오류0. 신규 등록의 실제 게시를 다시 수행한 것이 아니라 서버 사전 검증과 조회 경로를 검증했다. 실제 게시 성공은 이전 승인 게시 기록을 따른다.
- 증거: `Docs/Verification/Events-Standalone-20261129.json`. 복구본: `Backups/20261129-event-standalone-audit`. Android/iOS 실기기 수신은 나중에 한다.

## 2026-11-29 계정 데이터 선택 UI 보완

- 게스트/동일 계정 선택 화면과 최종 확인창에 대상 표시 이름·UID, 기기/서버 각각 닉네임·스테이지·코인·하트·아이템(최대6종 요약)·이벤트 수령 회차/단계·구매 반영 기록 수를 표시한다.
- 기기는 파일 최종 저장 시각, 서버는 EOS 저장본의 savedUtc를 한국 시간으로 표시한다. 파일 시각은 복사/복원으로 달라질 수 있고 서버 기록 시각은 클라이언트가 작성하므로 최신성/우선순위의 근거로 자동 선택하지 않는다. 없는/잘못된 시각은 확인 불가로 표시한다.
- 기기 선택은 대상 서버를, 서버 선택은 현재 기기를 교체한다는 방향과 사라지는 항목을 명시한다. 서버 저장 없음은 첫 저장/새 진행도 시작을 구분한다. 기기 설정 및 독립 결제 중복 방지 원장은 유지한다. 합산 및 자동 재지급은 하지 않는다.
- 확인창 이후 기기 진행도 또는 계정 상태/처리기가 변경되면 저장 호출을 차단하고 재확인을 요청한다. 비교 읽기 실패 또는 다른 계정 소유 기기의 업로드 선택도 차단한다. 다른 UID로 단순 전환하는 기존 자동 대상 데이터 적용 정책은 유지한다.
- 검증: Unity 컴파일 성공, AgentScripts/VerifyAccountChoice.cs 격리39개 통과. Temp 저장·PreviewScene 팝업·모의 처리기 사용, 기존 저장7파일 SHA256/파일 목록 동일. 실제 EOS/인증 요청0회. 결과: Docs/Verification/AccountChoice-20261129.json.
- 백업: Backups/20261129-account-selection-ui. 실기기 가독성/인증/EOS 왕복과 다중 기기 동시 수정 충돌은 미검증/미구현이며, 이번 로컬 변경 감지가 서버 동시성 제어를 대신하지 않는다.

## 2026-11-29 이벤트 보상 카드 UI

- EventRewardCards를 추가해 실제 이벤트 팝업을 남색/금색 보상 화면으로 표시한다. 7일 출석은 3+3+마지막 넓은 카드, 진행 막대, 날짜별 복수 보상 및 완료/수령 가능/대기 상태를 제공한다. 선물·스테이지 보상은 단일 보상 카드로 표시한다.
- GameEventService는 기존 검증된 날짜별 보상과 claimedDays를 표시 모델로 전달한다. JSON/Remote Config 설정, eventId+occurrenceId 수령 식별, 지급/저장 로직은 변경하지 않았다. 보상 아이콘을 임의 대체하지 않는다.
- 팝업 높이를 화면에 맞춰 확장하고 스크롤/고정 수령 버튼을 유지한다. 컴파일 성공. AgentScripts/PreviewEventCards.cs에서 실제 이벤트 프리팹을 PreviewScene에 띄워 7카드, 완료2/수령가능1, 대기, 완료7, 선물/시작전/종료 상태를 검증했다. 렌더 이미지 Temp/EventCards/attendance.png는 임시 예시 보상/기간을 사용한 디자인 검증이며 게시 내용 변경이 아니다.
- 실제 저장 파일을 로드하거나 보상 수령/게시/네트워크 호출을 하지 않았다. 실기기 화면 비율·터치 확인은 후속 작업. 변경 전 백업: Temp/restore/20261129-event-cards.
- 참고: 설치된 uGUI 문서 UIAutoLayout.md, HOWTO-UIFitContentSize.md와 Unity create-ui/uGUI/visual-design 안내. 기존 Unity 6000.3.20f1과 SDK 유지.

## 이벤트 이미지 ID (2026-11-29)

- 이벤트의 선택 필드 `imageId`는 대표 이미지, `days[].imageId`는 날짜별 출석 카드 이미지다. 기존 `iconKey`(로비 이벤트 버튼 아이콘)는 별개로 유지한다.
- 예시(문서 일부): `"imageId":"welcome_banner"`, `"days":[{"day":1,"imageId":"attendance_day1","rewards":[{"kind":"coins","amount":100}]}]`. 실제 출석 문서는 기존대로 날짜 7개 및 필수 필드를 모두 포함한다.
- Unity `Resources/EventSettings`의 **Images**에 `id`와 Sprite를 등록한다. 운영 창 하단의 로컬 등록 정보에서 에셋을 선택할 수 있다. 이미지는 빌드에 포함하고 JSON/Remote Config에는 ID만 저장한다. URL/이미지 바이너리/다운로드 기능은 추가하지 않았다.
- ID는 영문/숫자/밑줄/하이픈 1~64자. `"imageId":""` 또는 필드 생략은 이미지 없음이다. null·숫자·URL은 검증 실패. 이미지가 없으면 영역 자체를 접어 텍스트 카드로 표시한다. 등록된 이미지를 다른 ID로 교체하거나 빈 문자열로 제거한 뒤 기존 게시 검증/확인 절차를 사용한다.
- 게시 검사에서 미등록 ID·중복 등록·Sprite 누락을 거부한다. 게임에서 존재하지 않는 장식 이미지 ID는 대체하지 않고 숨긴다. 이미지 누락으로 보상/수령 조건을 바꾸지 않는다. 미등록 보상 아이템 및 기존 iconKey의 검증 정책은 유지한다.
- **배포 순서:** 이미지 ID 필드를 지원하고 해당 Sprite를 포함한 게임 빌드를 먼저 배포한 뒤 이미지 ID가 있는 설정을 게시한다. 이번 클라이언트는 기존 schemaVersion 1의 이미지 없는 JSON을 수용한다. 이전 클라이언트는 strict unknown-field 검증으로 새 imageId 필드(빈 값 포함)를 거부하고 이전 정상 캐시를 유지할 수 있다. 새 이미지 자체를 Remote Config만으로 배포할 수 없다. 현재 운영 게시본은 수정하지 않았다.
- 이미지 변경은 eventId/occurrenceId/수령 기록에 영향을 주지 않는다. 실제 이벤트/기간/보상 변경 없음. 격리19개 통과, 기존 저장7파일 SHA256/파일 목록 동일, 인증/게시/네트워크 호출0회. 결과: Docs/Verification/EventImages-20261129.json. 백업: Temp/restore/20261129-event-image-ids. 실제 이미지 디자인과 실기기 레이아웃 검증은 후속 작업.

## 2026-11-29 결제 작업 범위 변경 — 로컬 격리 검증 우선

사용자 요청으로 스토어 가입/등록 및 실제 구매 상세 내역 확인은 보류한다. 우선 모의 거래와 임시 저장소를 이용한 로컬 격리 검증만 진행한다. 실제 구매는 `enablePurchases=false`로 유지하며, 기존 결제 3모드·중복 지급 방지 원장·서버 인계 구현은 보존한다. 실제 영수증이나 서버 응답을 가짜 성공으로 처리하지 않는다. 기존 사용자 저장/구매 기록에 모의 지급을 섞지 않는다.

`LocalOnly`는 실제 스토어 구매의 영수증을 기기에서 검증하는 모드로, 무료 모의 결제 모드와 다르다. 이번 범위 변경으로 이를 활성화하지 않는다. 스토어 연결·실제 구매/복원·영수증 검증·결제 서버 연동 및 실기기 테스트는 나중에 별도 재개한다. 결제 서버가 완료됐다고 가정하지 않는다. 로그인/EOS/광고/이벤트 구성은 유지한다.

## 2026-11-29 Unity 에디터 모의 결제 창

메뉴 **Tools > Mobile Game Framework > 모의 결제 · 임시 저장소**. 새 모의 세션 → 카탈로그의 IAP 상품 선택 → 성공/취소/실패 선택 → 모의 구매 실행. 코인 잔액, 지급 거래 수, 상품명/ID·거래 ID·한국 시간·결과·보상 수량을 확인할 수 있다. 같은 거래 다시 전달로 중복 지급 차단, 저장 다시 읽기로 영속화를 확인한다. 보관된 세션을 다시 불러올 수 있고 새 세션은 기존 내역을 삭제하지 않는다.

Editor 전용 MockIapSession/MockIapWindow는 Temp/MockIap/<GUID>/progress.json 및 history.json만 사용한다. 모의 계정 고정, 스토어/서버/인증/EOS 호출 없음. 현재 코인 소모성 IAP만 지원하며 실제 가격/영수증/과금 증명은 제공하지 않는다. 성공 경로는 기존 IapGrant.Coins의 원자 지급/거래 마커/구매 누적 기록을 사용한다. 내역을 지급 대기로 먼저 저장하고 원자 지급 후 완료로 갱신한다. 지급 직후 내역 갱신이 중단된 경우 재로딩 시 저장된 거래 마커로 완료 상태를 복구한다. 취소/실패는 내역만 기록한다. 실제 결제 원장/검증 정책/스토어 확정 통합 시험을 대신하지 않는다.

실제 구매 enablePurchases=false 유지. Play Mode 또는 실제 구매 사용 상태에서는 창의 조작을 막는다. 기존 저장은 사용하지 않는다. 컴파일 및 격리16개 통과, 기존 저장7파일 SHA256/파일 목록 동일, 실제 구매/네트워크0회. 결과: Docs/Verification/MockIap-20261129.json. 검증 후 창에는 검증용 임시 세션을 표시한다. Temp는 장기 보관용이 아니며 Unity/사용자가 정리하면 모의 내역은 없어질 수 있다. 이 작업은 원본/백업/실사용 저장을 삭제하지 않았다.

## 2026-11-29 모의 결제 기록 불일치 수정

지급 이력과 진행도의 거래 마커 불일치 시 자동 재지급하지 않고 복구 필요 상태로 전환한다. 기존 세션 파일의 누락·손상·저장 실패도 차단하며, 새 구매/재전달을 비활성화한다. 같은 시점의 일치하는 내역/진행도를 복원하고 명시적으로 다시 읽거나, 이전 자료를 보관한 채 새 임시 세션을 이용한다. 상세 정책과 제한은 [IAP-Integration.md](IAP-Integration.md) 참조.

개발 프로젝트 Unity 컴파일 성공, Temp 전용 격리 검사 31개 통과. 과거 진행도 복원, 재시작, 파일 누락/손상, 저장 실패, 정상 구매/중복 방지 확인. 기존 저장 7파일 SHA256 불변. 실제 구매 OFF, 서버 호출 및 실기기 테스트 없음. 배포본에는 수정 코드·검사 코드·문서만 반영하고 개인 설정, 저장 데이터, 임시 세션과 원본 검증 JSON은 포함하지 않는다. 실제 계정 삭제·결제 서버 구현과 모바일 검증은 여전히 남은 작업이다.

## 2026-11-29 보유량 UI 및 게임 연결 준비

로비 프로필에서 보유 아이템 이름/수량을 확인하고 미등록 ID도 보존한다. 빈 목록·0수량 제외·긴 목록 스크롤·열린 창 갱신을 지원하며 자동 지급/소비는 하지 않는다.

계정 삭제 완료가 확정된 경우에만 확인 후 새 게스트 진행도로 재개한다. 기존 진행도/백업은 앱 저장 영역의 별도 보관 경로에 남기고 기기 설정·독립 결제 원장·삭제 완료 UID 차단 표식을 유지한다. 저장 실패/결과 불명/대상 불일치에서는 진행하지 않는다. 실제 삭제 서버는 별도 구현 대상이다.

GameStageBridge와 게임 씬 연결 창을 추가했다. 게임 씬과 규칙 자체는 만들지 않았으며 기존 stageScenes 설정도 그대로다. 사용법은 [Game-Integration-Guide.md](Game-Integration-Guide.md), UI 검증은 [Editor-UI-Integration-QA.md](Editor-UI-Integration-QA.md), 남은 범위는 [Remaining-Work.md](Remaining-Work.md) 참조.

개발 환경에서 기존 격리367개와 카드 배치 검사를 수행했고, 이후 신규 재개/게임 연결 경로25개가 통과했다. 기존 저장7파일 해시 불변, 실제 구매/계정 삭제/네트워크 요청 없음. 실제 서버·모바일·신규 게임 씬 전환은 미검증이다. 이번 배포는 코드/문서만 포함하며 개인 설정·게임 저장·복구본·임시 세션·검증 원본 JSON은 제외했다.


## 2026-11-29 3매치 구현 및 Play Mode 검증

PRISM MATCH 8×8/6종 보드, 교환·연쇄·재도전·클리어 저장·로비 복귀를 구현했다. Match3 씬을 빌드 목록과 로비 10개 스테이지에 연결했다. Additive 로드 중 중복 EventSystem을 방지하고, Editor 전용 명시적 격리 저장/서비스 차단을 추가했다.

초기 격리 검사 17개와 실제 Unity Play Mode 검사 38개 통과. 로비→플레이→클리어→재입장→패배→재도전→로비 복귀를 확인했다. 클리어는 seed 0의 실제 15회 교환으로 1020점을 얻었고, 패배/재도전 확인에는 남은 이동을 1회로 제한한 별도 조건을 사용했다. 버튼 콜백·실제 코루틴과 타일 raycast를 확인했으며 실기기 손가락 조작 검증은 아니다. 기존 저장 7파일 해시 동일, 종료 시 격리 해제, 최종 콘솔 오류/경고 0.

검증 원본·임시 저장·캡처는 제외하고 결과 요약만 포함했다. 모바일 테스트, 스와이프·특수 조각·스테이지별 레벨/밸런스·연출은 남아 있다. 계정 삭제/결제 서버는 별도 미구현 상태이며 이번 작업으로 변경하지 않았다. [3매치 상세](Match3-Game.md).


## 2026-11-29 3매치 스테이지 설정·스와이프·애니메이션

스테이지별 이동 수·목표 점수·조각 종류 수·시드를 Match3Stages.asset으로 분리하고 기존 Match3 씬에 연결했다. 기존 10개 스테이지의 24이동/6종/1000부터 150씩 증가하는 목표를 유지했다. 실행 중 설정은 복사하여 에셋 변경의 영향을 받지 않는다. 범위 밖 스테이지/유효하지 않은 설정을 임의 대체하지 않는다.

두 칸 탭과 스와이프를 함께 지원한다. 교환/무효 교환 원복, 제거 축소, 낙하/보충 애니메이션을 추가했다. 드래그 후 추가 클릭·반복 드래그·연출 중 입력·보드 가장자리 넘어가기·중복 포인터를 차단한다. 보드 마스크가 낙하 조각을 보드 안으로 제한한다.

격리 검증 85개 통과: 설정/모델 29개(3~6종 각 100시드 포함), 실제 Play Mode 왕복·모션 49개, Input System 가상 마우스 및 설정 적용 7개. 실제 프레임에서 교환/낙하 위치 변화와 클리어·재도전·로비 복귀를 확인했다. 기존 저장 7파일 목록/SHA256 동일, Play Mode 종료·격리 해제 완료. 실기기 터치는 미검증이다.

컴파일 성공, 새 게임 코드 오류/경고는 발견되지 않았다. 콘솔 전체 0건으로 표현하지 않는다: 기존 오류 외에 CLI/Pipeline 상태 조회 명령 호환성 오류 3건과 main-thread 조회 타임아웃 1건이 기록됐다. SDK/Pipeline 업그레이드는 하지 않았다. 실제 인증·광고·이벤트·결제·랭킹 서비스는 격리 중 차단했다.

다음: 목표/결과 화면, 튜토리얼·힌트, 특수 조각·다양한 목표, 레벨 밸런싱·음향/효과. 중단 보드 복구와 실기기는 별도다. 이번 코드·설정·씬 연결과 검증 요약을 비공개 배포본에 반영했다. 개인 설정·저장·임시 검사 자료는 제외했다. 상세 [Match3-Game.md](Match3-Game.md).


## 2026-11-29 3매치 시작 목표·결과 화면

시작 안내 카드에 스테이지/목표 점수/이동 횟수/탭·스와이프 조작을 표시하고 명시적인 시작 버튼 뒤에만 보드 입력을 허용한다. 입장 하트 사용 시점은 기존 로비 진입 그대로이며 시작 확인으로 다시 차감하지 않는다. 재도전 후에도 새 목표 안내를 보여준다.

클리어 카드에 점수/목표, 사용·남은 이동, 저장 결과를 표시한다. 저장 완료 후 로비 복귀를 제공하며 마지막 등록 스테이지는 완료 안내를 표시한다. 저장 실패 때는 완료로 오인시키지 않고 저장 재시도를 제공하며 미저장 로비 이탈을 막는다. 실패 카드에는 부족한 점수·재도전 비용 안내·재도전/로비 버튼을 제공한다. 하트 부족 또는 재도전 저장 실패 시 결과 화면과 기존 진행도를 유지한다. 연습 모드는 저장하지 않는다는 안내와 다시 연습/로비 복귀를 제공한다.

이번 격리 검사 82개 통과(실제 Play Mode 58개 + 연습/배치 24개). 임시 저장 파일 잠금으로 클리어/재도전 저장 실패를 재현하고 복구·중복 진행 차단을 확인했다. 720×1280/1080×1920/1920×1080 크기의 카드/텍스트 배치 검사 및 실제 GameView 캡처 검토 완료. 기존 저장 7파일 목록/SHA256 불변, Play Mode 종료·격리 해제·runInBackground 복원 완료. 컴파일 성공, 이번 작업 이후 신규 콘솔 오류/경고 0; 최종 콘솔 표시도 오류/경고 0이었다. 외부 서비스·실제 삭제·구매는 실행하지 않았다.

튜토리얼/힌트, 특수 조각·다양한 목표, 스테이지 밸런싱·음향/효과, 중단 보드 복구, 실기기 검증은 남아 있다. 이번 UI 코드와 검증 요약을 비공개 배포본에 반영했다. 개인 설정·저장·임시 검사 자료는 제외했다. 상세 [Match3-Round-UI.md](Match3-Round-UI.md).
