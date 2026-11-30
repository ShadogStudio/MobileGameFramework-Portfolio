# 계정 삭제 상태 조회·재시도 연동 계약안

2026-11-29 후속 구현. **Unity 클라이언트와 모의 서버 격리 검증은 구현했고 실제 서버는 미구현이다.** 실제 삭제, 로그인, 기존 저장 변경, 서버 배포는 수행하지 않았다. 실기기 검증은 나중에 진행한다. 결제 서버 인계 및 Firebase 이벤트 운영과 별도 범위다.

## 이전 코드와의 차이

- `FirebaseAccountService.DeleteAccount`: 설정 확인 → 제공자 재인증 → ID token 획득 → 로그아웃 → 단일 POST → `completed && uid 일치` 확인.
- `AccountDeletionClient`: `{}` POST, HTTP 제한30초. 작업 ID·상태 조회·재시도·앱 재시작 복구가 없다.
- `PopupHost.BindConfirm`: 기본20초 후 UI 대기를 종료한다. 삭제 HTTP나 서버 작업 취소를 의미하지 않는다. 제한 시간을 늘리는 것만으로 해결되지 않는다.
- 위 내용은 이번 구현 전 상태다. 현재는 AccountDeletionWorkflow/AccountDeletionClient/DeletionSecureStore가 준비·실행·조회·재시도·재시작 복구를 담당한다. 삭제 서버는 미구현이며 삭제 기본값도 비활성이다. 서버는 아래 v1 계약을 구현해야 하며 기존 단일 POST와 호환되지 않는다.

## 사용자 흐름

1. 삭제 대상 계정과 범위를 보여주고 명시적 확인을 받는다. 재인증 취소/실패 시 요청하지 않는다.
2. 재인증된 Firebase token으로 삭제 작업을 **준비**한다. 이 단계는 예약만 하며 계정 삭제·비활성화·저장 차단을 실행하지 않는다.
3. 작업 ID와 조회/재시도 증표를 OS 보안 저장소에 기록한 뒤 파괴적 실행을 요청한다. 증표 저장 실패 시 실행하지 않는다. 준비 응답이 유실되면 삭제는 시작되지 않은 상태다.
4. 실행 요청 직전에 해당 계정의 로컬 업로드·진행도 변경을 중지한다. 계정 전환과 달리 삭제 전 미저장 데이터 업로드를 필수로 요구하지 않는다. 기존 데이터는 보존한다.
5. 실행이 접수되면 로그아웃하고 전용 처리 상태 화면을 표시한다. 실행 요청 응답 유실/시간 초과도 `결과 확인 필요`로 표시하고 업로드 차단을 유지한다. 창 닫기·앱 종료는 서버 삭제 취소가 아니다.
6. 앱 재실행 시 새 삭제 요청 대신 기존 작업의 상태를 조회한다. 저장된 작업/계정과 응답을 대조하며 해당 계정의 자동 로그인/자동 업로드보다 먼저 미완료 작업을 확인한다.
7. 일시 실패는 서버가 같은 작업을 재개한다. 사용자 `다시 시도` 역시 같은 작업 ID를 사용한다. 완료된 단계를 반복해 다른 계정이나 재가입 계정을 삭제하지 않는다.
8. 서버가 모든 완료 조건을 만족한 `completed`를 반환할 때만 완료를 표시한다. 서버 완료와 단말 정리 결과는 별개로 표시한다.

## 상태 및 UI

| 상태 | 의미 | 화면/동작 |
|---|---|---|
| `prepared` | 삭제 실행 전 예약 | 실행 전 취소/예약 만료 가능. 자동 삭제 금지 |
| `queued` | 실행 동의 및 작업이 영속적으로 접수됨 | 접수 완료, 상태 조회 |
| `processing` | 서버 단계 실행 중 | 처리 중, 중복 삭제 버튼 차단 |
| `retry_wait` | 일시 장애, 같은 작업 재시도 예정 | 다음 확인 시점 표시, 서버 간격에 따라 재시도 |
| `needs_attention` | 권한/매핑/지속 장애로 자동 복구 불가 | 문의용 작업 ID 표시, 무한 재시도 금지 |
| `completed` | 삭제 및 쓰기 재생성 방지 확인 완료 | 삭제 완료. 일반 로그인으로 결과 조회 요구 금지 |
| `expired` / `cancelled` | 실행 전 예약만 만료/취소됨 | 실행하지 않았음을 확인한 후 잠금 해제 가능 |
| 클라이언트 `outcome_unknown` | 통신 실패로 서버 상태 불명 | 삭제 실패/취소/완료로 단정하지 않고 조회 |

`processing → retry_wait → queued/processing`, `processing → needs_attention`, 복구 후 동일 작업 재개를 지원한다. `completed`는 종결 상태이며 역행하지 않는다. 실행 접수 후 사용자 취소 API는 제공하지 않는다. `stateVersion`을 증가시켜 늦게 도착한 응답이 최신 상태를 덮어쓰지 않게 한다.

## 제안 API v1

아래 경로·시간·필드 이름은 구현 전 합의할 계약안이다. 서버 주소나 개인 프로젝트 ID를 기본값에 넣지 않는다. HTTPS만 사용하며 리다이렉트와 공유 캐시를 금지한다.

| 요청 | 인증 | 동작 |
|---|---|---|
| `POST /v1/account-deletions` | Firebase ID token, 최근 재인증 | 예약 생성. `Idempotency-Key` 필수. 요청 본문에는 삭제 범위 버전만 포함하고 UID는 token에서 결정 |
| `POST /v1/account-deletions/{id}/confirm` | 같은 계정의 최근 Firebase ID token + 작업 증표 | 명시적 동의의 실행 접수. 예약/동의 범위 일치 검증. 성공202; 이미 접수됐으면 동일 작업 반환 |
| `GET /v1/account-deletions/{id}` | 작업 증표 | 현재 상태 조회. Firebase 계정이 삭제된 뒤에도 가능 |
| `POST /v1/account-deletions/{id}/retry` | 작업 증표, 재시도용 `Idempotency-Key` | 이미 실행 동의가 접수된 작업만 재개. 새 삭제 생성 또는 범위 확대 불가 |

Unity 구현의 헤더: Firebase 인증은 `Authorization: Bearer ...`, 작업 증표는 `X-Deletion-Token`, 멱등 키는 `Idempotency-Key`. `deletionEndpoint`에는 준비 API 전체 경로를 설정한다. 작업 ID는 영문/숫자/`-`/`_` 1~200자로 제한한다. 상태 응답은 최대16KiB JSON, 필수 필드/스키마/소유자/작업 ID/상태 버전/상태 역행을 검증한다. `completed`에는 완료 시각이 필요하다. status GET은 강한 일관성으로 실행 접수 여부를 알려야 하며, 오래된 prepared 응답으로 접수된 작업의 차단을 해제해서는 안 된다.

예약 응답은 `operationId`, `subjectUid`, `scopeVersion`, `state`, `stateVersion`, `createdAt`, `updatedAt`, `expiresAt`, `operationToken`을 반환한다. 클라이언트는 `subjectUid`를 재인증한 계정과 대조하고, 증표 보안 저장 완료 후에만 confirm한다. 예약 응답 유실 시 같은 Firebase 계정과 동일 key로 재요청해 같은 예약을 복구한다. 증표 재발급은 소유권 검증 후 안전하게 수행하고 이전 증표의 유효성을 명확히 관리한다.

confirm/status/retry 응답 예시(증표는 다시 노출하지 않음):

```json
{
  "operationId": "opaque-operation-id",
  "subjectUid": "original-firebase-uid",
  "scopeVersion": 1,
  "state": "retry_wait",
  "stateVersion": 4,
  "stage": "delete_game_data",
  "retryable": true,
  "errorCode": "DEPENDENCY_UNAVAILABLE",
  "retryAfterSeconds": 30,
  "updatedAt": "2026-11-29T06:00:00Z",
  "completedAt": null
}
```

증표는 추측 불가능한 고엔트로피 비밀이며 정확히 한 작업의 조회/기존 동의 재시도 권한만 부여한다. URL/query/log/PlayerPrefs/진행도 JSON/Assets/Git에 넣지 않는다. Android Keystore 기반 암호화 저장 및 iOS Keychain 등 플랫폼별 구현이 필요하다. 서버는 검증용 해시를 보관하고 응답에 `Cache-Control: no-store`를 사용한다. Firebase/Google refresh token을 별도로 복제하지 않는다. 증표 만료 시점·완료 증거 보존 기간·분실 후 본인 확인 절차는 서버 운영자가 확정해야 한다. 계정이 삭제됐다는 이유로 새 Firebase 로그인을 강제하지 않는다.

## 재시도·오류 규칙

- 실행 요청의 timeout/5xx: 상태 조회부터 한다. 같은 작업 ID의 confirm/retry만 허용하며 새 삭제 예약을 자동 생성하지 않는다. `prepared`로 보이면 현재 동의/재인증 유효성을 확인하고 같은 confirm을 재전송한다. 앱 재시작으로 동의 흐름이 끊겼으면 사용자 확인 없이 prepared를 실행하지 않는다.
- 멱등 key는 계정+요청 종류+본문 해시에 결합한다. 같은 key/다른 본문은409. 여러 기기/다른 key로 중복 요청해도 같은 계정 세대의 활성 삭제 작업은 하나만 존재해야 한다. 클라이언트가 임의 UID/PUID를 지정할 수 없다.
- `GET`의404는 삭제 완료/미실행의 증거가 아니다. 잘못된 ID·증표·만료·서버 복구 상태를 구분할 수 없으면 결과 불명으로 유지한다. 401/403은 자동 반복하지 않고 증표/권한 복구 안내를 표시한다.
- 429/503은 `Retry-After`를 존중한다. 제안 조회 간격은5→10→20→30→60초+jitter, 화면 표시 중에만 polling, 백그라운드에서는 중지하고 복귀 시 조회한다. 재시도 버튼 연타와 중복 worker 실행을 막는다. 실제 시간값은 서버 정책으로 합의한다.
- 재시도는 성공 단계의 체크포인트 이후부터 재개한다. 인증 삭제 응답 유실 후 `user-not-found`는 해당 작업의 원래 UID임이 입증된 경우에만 완료 증거로 사용할 수 있다. 권한 오류나 조회 실패를 `이미 없음`으로 처리하지 않는다.
- 증표만으로 최초 confirm, 삭제 대상 변경, 일반 데이터 열람, 재가입 계정 삭제는 불가능해야 한다. 완료 작업의 retry는 상태만 반환한다.

## 서버 단계와 완료 조건

1. Firebase ID token 서명/대상 프로젝트/issuer/audience/만료/폐기 여부와 최근 `auth_time`을 검증한다. 강제 token 갱신만으로 재인증을 대체하지 않는다. 최근 인증 허용 시간은 서버 정책으로 정한다.
2. 실행 접수와 삭제 표식, 작업 outbox를 같은 트랜잭션에 저장한다. 작업자는 lease/락과 체크포인트를 사용해 중단 후 재개한다. UID 및 신뢰 가능한 UID→EOS PUID 매핑을 고정하며 표시 이름/이메일로 삭제 대상을 찾지 않는다.
3. 해당 계정의 신규 저장/재로그인에 의한 데이터 재생성을 차단한다. 기존 Firebase 세션 폐기와 EOS의 기존 세션/업로드를 각각 다룬다.
4. 합의된 게임 데이터 범위(EOS 진행도 안의 재화·아이템·이벤트 수령 기록 등)를 삭제하고 부재를 검증한다. 추가 랭킹/프로필 데이터가 있으면 실제 저장 위치별 삭제/익명화 adapter를 계약한다.
5. Firebase Auth 사용자를 삭제한다. 이 단계만 성공했다고 EOS/게임 데이터 삭제가 완료됐다고 응답하지 않는다.
6. 늦은 쓰기와 외부 시스템 결과를 재확인하고 모든 필수 범위가 완료된 경우 `completed`를 영속 기록한다. 일부 실패는 처리 상태에 남긴다. 일반 재가입은 별도 계정 세대로 취급하며 이전 삭제 작업을 새 UID/PUID에 재적용하지 않는다.

**구현 전 해결해야 할 핵심 제약:** 현재 Unity는 EOS에 직접 `WriteFile`한다. 삭제 서버 DB에 표식만 추가해도 EOS가 그 표식을 검사하는 것은 아니다. Firebase token 폐기만으로 이미 발급된 EOS 세션/진행 중 업로드가 즉시 막힌다고 가정하지 않는다. 실제 EOS 권한/세션 제어와 서버 삭제 권한, 진행 중 업로드 소진 또는 검증 가능한 차단·재정리 전략을 확인해야 한다. 재생성을 막을 수 없다면 `completed`를 보장할 수 없으므로 삭제 활성화를 보류한다. 전체 저장 서비스를 자동으로 중계 서버 방식으로 바꾸는 승인은 아니다.

서버 자격 증명과 Firebase Admin/EOS 권한은 서버 비밀 저장소에서 관리한다. Unity 게임 빌드나 이벤트 운영자 OAuth 자격 증명을 재사용하지 않는다. 새 호스트·Cloud Functions 추가/배포 및 권한 변경은 이번 문서 작업에 포함하지 않는다.

## 데이터 보존 경계와 구현 전 결정

- 계정 전환의 로컬 초기화 정책을 계정 삭제에 자동 적용하지 않는다. 현행 삭제 흐름은 로컬 데이터를 보존한다. 새 삭제 상태 기록은 진행도 및 결제 원장과 분리해야 한다.
- 삭제 대기/결과 불명/완료된 계정의 잔여 진행도를 자동 업로드하거나 다른 계정으로 이전해 삭제한 서버 데이터를 되살리지 않는다. 완료 후 단말 진행도를 언제 초기화할지는 별도 확정이 필요하다. 이번 작업에서는 초기화하지 않는다.
- 기기 설정·결제 중복 방지 원장은 자동 삭제하지 않는다. 서버 구매 기록의 삭제/익명화/필요 보존 범위, 작업 증표·삭제 표식·감사 기록 보존 기간은 별도 정책 결정 사항이다. 결제 서버가 이미 구현되어 있다고 가정하지 않는다.
- EOS 진행도 삭제와 EOS Product User 자체 삭제, Google/Apple 원본 계정 삭제는 서로 다르다. 기본 대상은 게임의 Firebase 계정과 합의된 게임 데이터다. EOS PUID 자체 제거/공유 데이터 영향/제공자 연동 해제 범위는 서버 인계 전에 확인한다. Google/Apple 계정 자체는 삭제 대상이 아니다.

## Unity 구현 및 격리 검사 — 완료 범위

클라이언트: 기존 단일 Delete 메서드를 prepare/confirm/status/retry로 분리했다. 팝업과 분리된 워크플로, 실행 전 영속 기록, 재시작 복구, 서버 상태 기반 UI, 계정별 업로드 차단을 구현했다. 삭제 작업 확인창 대기는180초이며 그 종료를 서버 취소/완료로 해석하지 않는다. 준비 응답/증표를 보관한 다음 실행 전에 로그아웃·진행도 잠금을 적용한다. 기존 진행도·설정·결제 원장을 수정하지 않고 차단 상태는 별도 저장한다.

- `AccountDeletionWorkflow`: 저장된 멱등 키로 준비 응답 유실 복구, 작업 증표로 로그아웃 후 조회, 실패 시 결과 불명, 동일 작업 재시도, 서버 버전이 재시도를 확인하면 다음 시도에 새 멱등 키 사용. 완료 계정 표식 유지. 보안 저장소 손상/쓰기 실패는 자동 진행 차단.
- 앱 시작/포그라운드 복귀 시 보관된 미완료 작업을 간격 제한 내에서 한 번 조회한다. 지속 polling은 계정 관리 화면이 보일 때만 수행한다. 백그라운드/완료/운영자 확인 필요/401·403·404에서는 자동 반복을 막는다. 일반 Editor 자동 조회는 하지 않는다. 실제 삭제 설정이 비활성이면 네트워크 경로를 실행하지 않는다.
- 서버 응답의 `retryAfterSeconds` 및 HTTP `Retry-After`(최대86400초 계약)를 반영한다. 통신 실패는5~60초 지수 대기+jitter. 현재 단말의 상태만으로 실제 서버의 늦은 EOS 쓰기를 막을 수 있다는 뜻은 아니다.
- Windows: 프로젝트 밖 LocalApplicationData의 앱 식별자별 DPAPI 파일. Android: Keystore AES-GCM + 앱 noBackupFilesDir의 AtomicFile. iOS: 앱 서비스명별 Keychain ThisDeviceOnly. 평문 저장 fallback 없음. 토큰/증표를 로그·게임 진행도·PlayerPrefs에 기록하지 않는다.
- 삭제 완료 후 로컬 진행도는 보존/잠금 상태다. 자동 초기화·다른 계정 이전은 하지 않는다. 완료 후 사용 재개/로컬 정리 UI 정책은 후속 결정이다. 증표 만료·분실 시 서버 지원 절차도 필요하다.
- 복구본 `Backups/20261129-account-deletion-client`. 검사 스크립트 `AgentScripts/VerifyAccountDeletion.cs`, 결과 `Docs/Verification/AccountDeletion-20261129.json`. 모의 transport·Temp DPAPI·PreviewScene UI 검사68개 통과, 기존 저장7파일 목록/SHA-256 동일, 실제 네트워크0회. Unity C# 컴파일 및 Android Java bridge javac 통과. 실제 Android Keystore/iOS Keychain, iOS 빌드/네이티브 링크, 전체 모바일 빌드는 미검증. Android minify는 현재 꺼져 있으며 추후 켤 경우 JNI bridge keep 규칙을 포함해야 한다.

검사 시나리오와 서버 후속 구분:

- 재인증 취소, 준비 응답 유실, 보안 저장 실패에서 삭제 실행0회.
- confirm 응답 유실/앱 재시작/중복 클릭에도 작업1개, 조회 후 같은 작업 재개.
- 클라이언트는 모의 retry_wait/processing으로 부분 실패 후 재개를 검사했다. 실제 EOS 삭제 성공 후 Firebase 실패, worker 중단/lease 만료, 이미 삭제된 원래 UID의 재시도는 서버 구현 후 검증해야 한다.
- 잘못된 UID/작업 ID/증표/낮은 stateVersion, 401/403/404/429/503, 손상 JSON에서 기존 상태 보호.
- 삭제 후 Firebase token 없이 증표로 완료 조회, 증표만으로 신규 삭제 불가, 완료 후 retry 무효화.
- 늦은 업로드/다른 기기/재가입 계정에 대한 실제 서버 차단 및 대상 고정은 서버 구현 후 검증해야 한다. Unity의 로컬 업로드 차단과 혼동하지 않는다.
- 기존 저장 파일·기기 설정·결제 원장 해시 유지. 실사용 계정과 서버에는 연결하지 않는다.

## 확인한 공식 근거

- [Firebase 세션 관리](https://firebase.google.com/docs/auth/admin/manage-sessions): 서버에서 token 폐기 여부를 확인하려면 해당 검증 옵션을 사용해야 한다. Firebase 검증이 EOS 세션의 즉시 취소를 보장한다는 근거로 해석하지 않는다.
- [Firebase Admin 사용자 관리](https://firebase.google.com/docs/auth/admin/manage-users): UID 기준 사용자 삭제와 결과/오류 처리. 다른 서비스 데이터는 별도 단계로 취급한다.
- 설치된 EOS SDK `PlayerDataStorageInterface`와 현재 `EosPlayerStorage.cs`의 직접 WriteFile 경로를 확인했다. 서버 관리 삭제/세션 차단 API의 실제 권한과 동작은 후속 검증 대상이다.

2단계 접수, 작업 증표, 상태·오류·재시도 필드는 이 프로젝트를 위한 설계 제안이며 Firebase/EOS가 기본 제공하는 통합 삭제 API가 아니다.
