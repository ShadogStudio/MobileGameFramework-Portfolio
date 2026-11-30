# 이전 Docker 이벤트 서버 기록

2026-11-29: 사용자가 기존 외부 Docker 이벤트 서버를 삭제했다. 현재 Unity 이벤트는 **Firebase Remote Config 단일 구성**이며 별도 이벤트 서버·Docker API·웹 관리 페이지가 필요 없다.

현재 설치와 운영은 [Event-Integration.md](Event-Integration.md)를 따른다. Unity 운영 창에서 Google 운영자 인증 → 프로젝트 연결 → 이벤트 편집 → 검증/변경 확인 → 명시적 게시를 진행하고, 게임은 Firebase SDK로 조회한다. Unity 에디터를 종료해도 게시본은 유지된다.

이 workspace에는 Server/GameEvents의 과거 소스가 남아 있다. 현재 런타임 의존성이 아니며 보관 기록이다. Web/EventAdmin의 과거 위치나 외부 서버가 존재한다고 가정하지 않는다. 이번 점검에서 원본·백업·컨테이너·외부 프로젝트를 추가 삭제하거나 재배포하지 않았다.

과거 ConfigureEventAPI / VerifyEventAPI / VerifyLiveEvents 실행 진입점은 설정 변경과 서버 호출을 하지 않는 폐기 안내로 교체했다. 원본은 Backups/20261129-event-standalone-audit에 보관했다. 현행 검사는 AgentScripts/VerifyFirebaseEvents.cs 및 VerifyStandaloneEvents.cs를 사용한다.

새 호스트나 Cloud Functions는 필요 없다. 결제 서버·계정 삭제 서버 인계는 별도이며, 이벤트 서버 삭제로 구현 완료된 것이 아니다. 옛 Docker/Node/Compose/API 검증 수치는 당시 기록일 뿐 현재 운영 조건이 아니다.
