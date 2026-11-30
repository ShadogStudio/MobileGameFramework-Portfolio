# 필요한 도구·SDK·설정

## 무엇을 하려는지에 따른 준비

| 목적 | 필요한 것 | 불필요한 것 / 제한 |
|---|---|---|
| 화면·설계·코드 보기 | GitHub/웹 브라우저 | Unity, SDK, 계정 가입 불필요 |
| Unity 프로젝트 열기·컴파일 | Unity 6000.3.20f1, manifest의 Unity 패키지, 아래 외부 SDK 복원 | 외부 서비스 OFF여도 소스가 SDK 타입을 참조하므로 SDK는 필요 |
| 모의 구매·잔액·구매 내역 확인 | 위 컴파일 준비 완료 후 에디터 메뉴의 모의 결제 창 | 스토어 가입·실제 과금·Firebase 로그인·EOS 서버 저장 불필요 |
| 이벤트 운영·조회 | 본인 Firebase 프로젝트/앱 설정, Remote Config, 운영자용 Desktop OAuth, 수정 권한 | Docker 이벤트 서버·Cloud Functions 불필요. 운영자 DPAPI 저장은 Windows Editor 기준 |
| 로그인·클라우드 저장 | 본인 Google/Apple/Firebase 설정, EOS Product/Sandbox/Deployment/Client 설정 | 실제 모바일 로그인·EOS 왕복 검증은 별도 |
| 모바일 빌드 | Android Build Support SDK/NDK/JDK, 또는 macOS/Xcode/iOS 모듈과 서명 환경 | 실기기 테스트·Apple 계정 생성은 현재 작업 범위에서 보류 |
| 실제 광고·결제 | 각 서비스 콘솔, 상품/광고 설정, 선택한 검증 방식의 준비 | 지금은 실제 결제 OFF. 스토어 가입/유료 설정 변경은 진행하지 않음 |
| 계정 삭제·결제 서버 | 별도 서버 구현/인증/운영 및 계약 기반 통합 | 이 저장소에 완성 서버 없음 |

## 버전 목록

| 항목 | 개발 환경 기준 |
|---|---|
| Unity | 6000.3.20f1 |
| Firebase App/Auth/Remote Config | 14.2.0 |
| Google Mobile Ads | 11.7.0 |
| PlayEveryWare EOS | 6.3.0 |
| Unity Ads 어댑터 | 3.22.0 |
| Unity IAP | 5.6.0 |
| Input System / uGUI | 1.19.0 / 2.0.0 |
| Google 모바일 로그인 | siwg_unity_mobile_plugin.unitypackage, 버전 미기록. SDK-Fingerprints.json으로 원본 식별 |
| Pipeline | 0.8.0-exp.1, 개발 자동화용. 서비스 기능 SDK와 별개 |

정확한 상대 경로와 설치 순서는 [V2-Setup.md](V2-Setup.md), Unity 패키지 목록은 [manifest](../Packages/manifest.json)에 있습니다. 원본 개발 환경의 SDK를 무조건 최신 버전으로 업그레이드하지 마세요.

## 설치 후 확인 순서

1. SDK와 Google 로그인/미디에이션 패키지를 복원하고 의존성을 해석합니다.
2. Unity 컴파일 오류를 해결합니다. 같은 PC의 별도 소스 복사본/새 Library에서 컴파일을 확인했습니다. 새 PC 다운로드와 모바일 빌드는 별도입니다.
3. 실제 구매 OFF 및 로그인/광고/이벤트 기본 OFF를 확인합니다.
4. Tools > Mobile Game Framework > 모의 결제 · 임시 저장소에서 새 세션을 만듭니다.
5. 성공/취소/실패, 잔액과 내역, 같은 거래 재전달, 저장 다시 읽기를 확인합니다.
6. 외부 기능이 필요할 때만 본인 서비스 설정을 추가합니다. 운영 게시/실제 구매/삭제는 별도 확인 후 진행합니다.

## 제외한 파일

Vendor SDK, ConsolePro/RainbowFolders, 개인 Firebase/EOS/OAuth 설정, 인증 토큰, UserSettings, Library/Temp/Backups, 원본 사용자 저장과 운영 스크립트는 포함하지 않습니다. SDK 라이선스와 운영 자격 증명을 직접 마련해야 합니다. 소스 검토용 저장소를 완성된 서비스 배포본으로 해석하지 마세요.
