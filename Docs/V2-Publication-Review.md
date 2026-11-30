# v2 공개 준비 검토 — 2026-11-29

현재 업로드는 **비공개** 저장소다. 코드 라이선스 부여와 공개 전환은 사용자 선택으로 보류한다. 별도 소스 복사본 재현 검사와 외부 자산 고지 보완 결과는 Public-Readiness-Check.md에 기록한다.

| 점검 항목 | 발견 / 처리 |
|---|---|
| Firebase 설정 | 개인 프로젝트 식별자와 API 설정 파일 존재. Android/iOS/Desktop 설정 및 생성 리소스를 제외 |
| EOS 설정 | 개인 Product/Sandbox/Client 연결 설정 존재. 전체 EOS 설정 폴더와 설정 스크립트 제외 |
| 운영자 자격 증명 | 프로젝트 밖 DPAPI/UserSettings 및 로컬 작업 폴더는 업로드 대상에서 제외. 원본 삭제/변경 없음 |
| 문서/작업 스크립트 | 과거 개인 프로젝트 ID·사용자 경로·이메일 익명화. AgentScripts와 검증 raw JSON 제외 |
| 상용/외부 배포 파일 | ConsolePro, RainbowFolders, Vendor SDK/네이티브 및 추출 폴더 제외. 개별 설치 안내 제공 |
| 포함 그림/폰트 | Kenney CC0, Pretendard OFL 라이선스 파일 보존 |
| 자동 외부 연결 | 배포본 로그인/광고/이벤트 OFF, 실제 구매 OFF. 원본 개발 설정 유지 |
| Git 작성자 | 개인 이메일 대신 GitHub noreply 사용 |
| 버전 | VERSION 및 배포본 bundleVersion = 2.0.0, v2.0.0 태그 업로드 완료 |

인증 토큰/API 키 패턴·서비스 계정 private key 헤더·개인 OAuth ID·실제 설정 파일·바이너리/큰 파일을 점검했다. 소스의 token/clientSecret 같은 변수명 및 모의 데이터는 실제 자격 증명과 구분했다. 발견된 실제 개인 설정은 업로드하지 않는다. 이 검토는 원본 로컬 기록 전체의 삭제나 키 폐기를 수행하지 않는다.

이 복사본에는 SDK가 없으므로 원본의 컴파일 성공과 새 checkout의 컴파일 성공은 다르다. 공개 전에 V2-Setup.md의 복원 흐름을 새 환경에서 검증해야 한다. 프로젝트 코드 자체의 공개 라이선스는 사용자가 결정할 때까지 미지정이다. 검토하지 않은 SDK를 다시 추가하거나 비공개 저장소를 공개로 전환할 때는 추가 검토가 필요하다.


## 포트폴리오 준비 후속
사용자 선택에 따라 코드/설계/화면을 보여주는 포트폴리오 구성을 채택했다. 라이선스 부여와 공개 전환은 보류한다. README 캡처2종, Portfolio.md, Requirements.md, THIRD_PARTY_NOTICES.md를 추가했다. Unity 리소스 배포 고지와 OFL Reserved Font Name/생성 atlas 명칭의 최종 확인, 새 환경 SDK 복원/빌드 검증은 공개 전에 남아 있다.



## 실제 점검 후 보완
Pretendard 공식 전체 저작권 고지를 복원하고 배포본 SDF atlas/material을 LRPortfolio 이름으로 정리했다. 원본 OTF와 GUID는 유지했다. 설치된 Unity uGUI 2.0.0 리소스의 출처를 대조하고 관련 라이선스 고지를 포함했다. 상세는 [Public-Readiness-Check.md](Public-Readiness-Check.md) 참조. 이전 절의 미확인 사항은 당시 기록이다.
