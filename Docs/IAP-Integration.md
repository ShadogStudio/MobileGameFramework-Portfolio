# Unity IAP 준비 상태

## 2026-11-29 모의 결제 기록 불일치 보완

에디터 `모의 결제 · 임시 저장소`는 `Temp/MockIap/<세션 ID>`만 사용한다. 지급 이력과 진행도의 거래 마커가 불일치하면 **복구 필요**를 표시하고 신규 구매와 같은 거래 재전달을 차단한다. 이미 지급한 거래를 자동 재지급하거나, 누락된 기존 세션 파일을 새 파일로 초기화하지 않는다. 지급 대기/시작 상태인데 마커가 없는 경우도 결과 불명으로 차단한다.

파일 누락·손상·계정 불일치·내역에 없는 지급 마커·저장 실패도 복구 대상으로 취급한다. 구매/재전달 직전에 디스크 변경을 확인한다. 마커가 남고 내역만 대기인 경우 표시 상태만 완료로 보정하며 파일을 자동 덮어쓰지 않는다. 지급 전에는 시작 상태를 기록한다.

복구 시 원본 임시 파일을 보존하고, 같은 시점의 일치하는 `history.json`/`progress.json`을 복원한 뒤 **저장 다시 읽기**를 누른다. 일치하는 복구본이 없으면 기존 세션을 보관하고 새 모의 세션에서 검증을 계속한다. 복구 버튼을 통한 임의 재지급은 제공하지 않는다. 이는 로컬 모의 검사의 보호이며 두 파일이 함께 과거로 복원된 상황까지 판별하는 외부 원장이나 실제 결제 서버를 구현한 것은 아니다.

Unity 컴파일 및 임시 저장소 검사 **31개 통과**. 기존 저장 **7파일 SHA256 불변**, 실제 구매 OFF·네트워크 호출 없음. 상세 검증 항목: `Assets/MobileGameFramework/Scripts/Editor/Tests/VerifyMockIap.cs`. 원본 임시 세션 ID와 로컬 검증 원본 JSON은 배포에서 제외한다. 실기기/스토어/결제 서버 검증은 계속 보류한다.

## 2026-11-29 검증 방식 선택 추가

Tools > Mobile Game Framework > 인앱 결제 설정 (Unity IAP)에서 서버 전용 / 로컬 전용 / 서버 우선·장애 시 로컬 대체를 선택한다. 기존 설정 호환을 위해 기본값은 서버 전용이며 실제 구매는 계속 비활성이다. Android 로컬 검증에는 Play Console 라이선스 공개 키가 필요하고 iOS 로컬 검증은 StoreKit 2를 사용한다. 에디터에서는 실제/모의 영수증으로 재화를 지급하지 않는다.

혼합 모드는 장애 시 먼저 지급할지 선택 가능하다. 먼저 지급해도 서버 확인 전 스토어 확정은 보류하여 미완료 거래 재조회로 재검증한다. 명시적 거부·잘못된 응답에는 로컬 우회하지 않는다. 로컬 전용은 결제 검증 서버 없이 동작하지만 기존 Firebase 로그인·EOS 진행도 선택/저장 조건은 유지한다.

독립 구매 검증 기록(iap-validation-v1.json)은 선택 가능한 진행도와 분리된다. 과거 진행도 복원으로 지급 기록이 없어진 경우 자동 재지급 대신 복구 필요 상태로 둔다. 중앙 원장 복구·환불/다중 기기 정산은 아직 구현하지 않았다.

이번에는 Unity만 구현했다. 서버 개발 전달 계약은 [IAP-Server-Handoff.md](IAP-Server-Handoff.md)를 따른다. 아래 기존 문서의 서버 전용 설명은 초기 구현 기록이며 현재는 선택한 모드에 따라 검증한다.

검증: 검증 정책·설정·독립 기록·소유자/롤백 검사 19개와 기존 원자적 지급 검사 8개 통과. 실제 Google 서명 영수증/StoreKit 거래 검증 및 모바일 빌드는 수행하지 않았다. 서버·스토어 자격 증명은 새로 생성하지 않았다.

2026-11-28. Android Google Play / iOS App Store 표준 결제. 실기기 테스트는 사용자 요청으로 보류.

## 설치와 편집

- Unity Registry `com.unity.purchasing` 5.6.0 설치. UGS 로그인이나 D2C 결제는 추가하지 않음.
- `Tools > Mobile Game Framework > 인앱 결제 설정 (Unity IAP)`에서 활성화 여부, 검증 서버 주소, 상품별 공통/Android/iOS ID와 코인 수량 편집.
- 상품 데이터는 기존 `LobbyCatalog.asset` 한 곳을 사용. `IapSettings.asset`은 이 카탈로그를 참조.
- 첫 상품: 내부 ID `coins_100`, Android ID `coins_100`, iOS ID `coins_100`, 소모성, 코인 100개. 두 스토어에 실제 등록한 ID와 반드시 일치시켜야 함. 현재는 등록 전 개발용 값.
- 현재 구현은 제한/쿨다운 없는 소모성 코인 상품만 지원. 영구 상품, 하트/아이템 상품, 구독은 지원하지 않으며 설정 검증에서 차단.
- 기본 구매 활성화는 꺼짐. 검증 서버 HTTPS 주소가 없거나 로그인이 없거나 EOS 진행도 선택 전이면 구매 차단. 에디터 Fake Store로 실제 게임 재화를 지급하지 않음.

## 구매와 저장

`UnityIAPServices.StoreController()` → 모든 성공/실패/보류 이벤트 구독 → `Connect()` → `FetchProducts()` → `FetchPurchases()`.

가격은 `localizedPriceString`을 사용. 구매는 `PurchaseProduct`로 요청. 팝업 닫기/시간 초과는 스토어 거래 취소로 간주하지 않음. 미완료 거래를 30초 간격으로 다시 조회하고 재시작 시에도 수신.

`OnPurchasePending` → 구매 계정 확인 → 서버 영수증 검증 → `IapGrant.Coins` → 기존 `LocalProgress.Commit`으로 코인과 해시 거래 기록을 함께 원자적 저장 → `RetryServerSave`로 EOS 저장 완료 확인 → `ConfirmPurchase`.

같은 저장 데이터 내 중복 알림/재시작 중복 지급을 막음. 승인 보류에는 지급하지 않음. 검증/로컬 저장/EOS 저장 실패에는 결제를 확정하지 않으며 재처리를 기다림. 스토어 계정 변경 시 카탈로그/구매를 다시 조회하고 이전 비동기 결과를 무시함.

**이 기록은 클라이언트/EOS 진행도에 포함되므로 서버 권한 기반 경제 원장이 아니다.** 과거 진행도 복원, 여러 기기 동시 구매, 환불/재설치 복구까지 출시 수준으로 보장하려면 아래 서버 계약을 구현하고 서버 원장을 기준으로 재조정해야 함. 현재 실제 구매는 비활성 상태.

## 검증 서버 계약 — 연결 준비만 완료, 서버 미구현

`IapReceiptClient`가 개발자가 지정한 HTTPS endpoint에 POST. Firebase ID 토큰은 Authorization Bearer 헤더로 전달. 리다이렉트 금지, 25초 제한. 토큰/영수증을 로그나 별도 저장 파일에 기록하지 않음.

요청 필드: `store`, `productId`, `storeProductId`, `transactionId`, `receipt`, `appleJws`.

서버는 Firebase 토큰을 검증하고, Google Play Developer API 또는 Apple JWS/App Store Server API로 앱·상품·거래 상태·구매 계정을 검증해야 한다. 클라이언트의 상품 ID나 보상 수량을 신뢰하지 않는다. Google의 ObfuscatedAccountId는 Firebase UID의 SHA256 소문자 hex, Apple AppAccountToken은 해당 hex 앞 32자를 Guid로 해석한 값. 서버에서도 구매 영수증에 서명된 이 값을 검증해야 하며 누락/불일치는 거부한다.

응답 예시(검증 성공 시만):

```json
{"verified":true,"uid":"verified-firebase-uid","productId":"coins_100","transactionId":"verified-store-transaction","coins":100}
```

거래의 전역 소유 계정을 서버에 영속적으로 고정하고 재요청에 동일 결과를 반환해야 한다. 다른 계정에 같은 거래를 허용하면 안 된다. 출시 전 서버 구매 원장·환불 정책·EOS 진행도와의 재조정을 구현해야 함. Apple 개인 키/Google 서비스 계정 키는 서버에만 저장.

## 복원

확정 소비된 `coins_100`은 스토어 구매 복원 대상이 아님. 따라서 오해를 주는 Restore Purchases 버튼을 추가하지 않음. 잔액은 기존 EOS 진행도 복원을 사용. 미확정 구매만 스토어에서 재수신하여 처리. 이후 영구 상품/구독을 추가하면 해당 권한 모델과 iOS 구매 복원 버튼도 함께 구현해야 함.

## 검증과 남은 설정

- 에디터의 격리된 임시 저장에서 신규 지급 검사 8개, 기존 진행도 무결성 검사 17개 통과. 실제 결제/서버 호출 없음.
- v5 API와 이벤트 구독, 저장 후 확정 순서를 설치된 5.6 소스 및 `api-notes.md`와 대조.
- 이번 변경의 Android APK/iOS Xcode 빌드 및 실기기 구매는 미검증. 기존 Firebase 테스트 APK는 이번 IAP 변경 이전 산출물.
- Google Play Console: 앱 등록/서명, 소모성 일회성 상품 `coins_100`, 지역별 가격/판매 설정, 내부 테스트 및 라이선스 테스트 계정 준비.
- App Store Connect: 앱/계약 설정, Consumable 상품 `coins_100`, 가격/지역/메타데이터 및 Sandbox 계정 준비. Mac/Xcode 서명 빌드 필요.
- 검증 서버 구현 후 endpoint 설정, 구매 활성화. 결제 성공/취소/승인 대기/재시작/저장 실패/재전송/계정 변경 테스트는 이후 수행.
- 변경 전 백업: `Backups/20261128-iap` (패키지 설정과 저장/상품 코드). 테스트 저장과 API 문서 캐시는 `Temp`에만 생성.

참고: [Unity IAP 초기화](https://docs.unity.com/en-us/iap/set-up-in-app-purchasing), [구매 처리](https://docs.unity.com/en-us/iap/purchases), [영수증 검증](https://docs.unity.com/en-us/iap/receipt-validation), [복원](https://docs.unity.com/en-us/iap/restore-purchases).
