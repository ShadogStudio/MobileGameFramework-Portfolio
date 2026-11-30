# EOS 온라인 랭킹 조회 준비

2026-11-28. 사용자가 기록 기준은 나중에 정하고 조회·설정 기반만 준비하도록 선택했습니다.

Unity 메뉴: **Tools > Mobile Game Framework > 온라인 랭킹 설정 (EOS)**.

- Enable Online Ranking: 실제 조회 활성화. 초기값 꺼짐.
- Local Ranking Id: LobbyCatalog의 목록 ID. 기본 `default`.
- Eos Leaderboard Id: EOS 포털에서 생성한 랭킹 ID. 초기값 비어 있음.
- Displayed Rows: 상위 표시 수 1~10.
- Refresh Seconds: 자동 새로고침 간격(최소 30초).
- Timeout Seconds: 조회 제한 시간 5~60초.
- 로비 랭킹의 표시 제목도 같은 창에서 수정 가능.

Android/iOS 공통 코드이며 기존 Firebase 로그인에서 EOS Product User ID를 얻습니다. 별도 계정이나 SDK를 추가하지 않습니다. 로그인 상태가 바뀌면 이전 요청 결과를 폐기합니다. EOS 공용 캐시는 요청별로 직렬화하며, 취소 이후 늦게 도착한 응답도 다른 목록의 결과와 섞이지 않게 처리합니다.

화면은 준비 중/로그인 필요/조회 중/실패/기록을 구분하며 수동 새로고침을 제공합니다. 내 순위는 로컬 저장 ID가 아닌 EOS 사용자 ID로 식별합니다. EOS 집계 범위 밖의 사용자는 정확한 순위를 알 수 없으므로 참가하지 않았다고 단정하지 않습니다. 공개 이름 정책이 정해지기 전에는 OpenID의 UID를 노출하지 않고 `플레이어`로 표시합니다.

## 나중에 연결할 작업

1. 점수 기준, 동점 규칙, 집계 기간을 결정합니다.
2. EOS Stats와 Leaderboard를 생성하고 현재 게임 클라이언트 정책에 필요한 랭킹 조회 권한을 설정합니다. 현재 정책은 저장 파일 접근용이며 이 작업에서 변경하지 않았습니다.
3. 에디터에 실제 랭킹 ID를 입력하고 조회를 켭니다. 로컬 설정을 바꿔도 서버의 랭킹 정의는 생성/변경되지 않습니다.
4. 점수 등록과 검증 방식을 별도 구현합니다. 이번 변경에는 점수 업로드가 없습니다.
5. 로그인한 Android/iOS에서 실제 기록·내 순위·권한 오류·네트워크 오류를 확인합니다. 실기기 확인과 새 모바일 빌드는 보류했습니다.

참고: https://dev.epicgames.com/docs/epic-online-services/player-and-game-data/leaderboards-interface/leaderboards-guide/set-up-leaderboards

수정 전 코드 백업: `Backups/20261128-ranking`.

검증: Unity Play Mode에서 랭킹 표시 검사 9개 통과(중복 제거, 동점 순위, 범위 밖 내 순위, EOS 사용자 식별, 다른 계정의 기록 배제 포함). 이는 실제 EOS 서버 조회 성공을 의미하지 않습니다.
