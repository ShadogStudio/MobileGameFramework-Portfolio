# 공통 팝업 기본 UI

> 2026-11-27: 런타임 창 교체·이력·뒤로가기·확인 결과 분기·닫기 페이드가 추가됐습니다. 새 구현은 Runtime/CommonPopup.prefab과 PopupHost를 사용합니다. [현재 구현 안내](Runtime-Implementation.md)를 참고하세요. 아래는 최초 UI 제작 기록입니다.

2026-11-08: 기본 프리팹 제작 및 Unity Editor 화면·입력 검증 완료.

## 파일과 배치

- `Assets/MobileGameFramework/UI/Prefabs/Popups/PopupLayer.prefab`: 전체 화면 반투명 배경과 안전 영역, 창 배치 영역을 포함합니다.
- `Assets/MobileGameFramework/UI/Prefabs/Popups/PopupWindow.prefab`: 교체·복사해 사용할 기본 창입니다.
- `Assets/Scenes/Lobby.unity`의 `Canvas/PopupLayer`에 프리팹 인스턴스가 있습니다. 기본 저장 상태는 비활성입니다. 계층 창에서 활성화하면 기본 형태를 확인할 수 있습니다.
- 공용 배경은 `PopupLayer/Backdrop` 한 개이며, 안전 영역의 바깥까지 전체 화면을 덮습니다. 팝업 창은 안전 영역 안에서 중앙 정렬됩니다.

## 창의 기본 영역

- `Header/Title`: 제목.
- `Header/CloseButton`: 닫기 버튼.
- `BodyScroll/Viewport/Content/Message`: 내용. 긴 문장은 내부에서 스크롤됩니다. 같은 Content 아래에 필요한 UI를 구성할 수 있습니다.
- `Footer/CancelButton`: 취소.
- `Footer/ConfirmButton`: 확인.

제목 영역 또는 버튼 등 필요 없는 오브젝트는 비활성화해서 사용합니다. 레이아웃 그룹이 활성 영역만 정렬하며, 취소 버튼을 끄면 확인 버튼이 남은 폭을 채웁니다.

`PopupWindow`의 Layout Element에서 선호 크기를, 레이아웃 그룹에서 여백·간격을 조정합니다. 기본 선호 크기는 840×650 UI 단위이며 가용 영역이 작아지면 배치 영역에 맞게 조정됩니다. 배경 이미지·색·불투명도는 각각의 Image에서 편집합니다. 기존 Kenney 이미지와 Pretendard 폰트를 재사용했습니다.

## 현재 동작과 이후 연결

- 현재는 한 개 창을 확인하는 기본 UI입니다. PopupLayer에 포함된 배경·X·취소·확인은 Unity Button의 기본 이벤트로 해당 레이어를 비활성화합니다.
- 확인 버튼에는 게임 기능 실행이 연결되어 있지 않습니다. 현재 닫기는 단일 첫 팝업을 닫는 미리보기 동작입니다.
- 단독 PopupWindow 프리팹에는 호스트에 대한 닫기 대상이 고정되어 있지 않습니다. PopupLayer에 중첩된 인스턴스에 단일 창 미리보기 이벤트가 연결돼 있습니다.
- 팝업 이동 이력, 창 교체, 이전 팝업 복귀, 작업 실행 후 성공·실패 분기, 닫기 애니메이션, 기기 뒤로가기는 이후 스크립트 작업 범위입니다. 해당 구현에서 현재 단일 창 미리보기 이벤트를 교체·연결해야 합니다.
- 향후 창을 교체할 때에도 PopupLayer와 Backdrop은 유지하고 WindowSlot 안의 창만 교체하는 기존 기획을 따릅니다.
- 로비의 기존 버튼에는 아직 팝업 열기 동작을 연결하지 않았습니다.
- 신규 게임 실행용 C# 스크립트는 추가하지 않았습니다. 안전 영역에는 기존 SafeAreaPanel을 재사용했습니다. AgentScripts의 제작·검사 도구는 런타임 동작 코드가 아닙니다.

## 검증

- 720×1280, 1080×2400, 1280×720, 2400×1080, 1536×2048, 2048×1536.
- 상단·하단 또는 좌측 안전 영역을 모의 적용한 상태에서 창과 버튼이 안전 영역 내부에 있는지 확인.
- 전체 화면 배경, 로비 입력 차단, 창 내부 입력이 배경으로 통과하지 않는지 확인.
- 각 화면에서 배경·X·취소·확인을 통한 닫기: 모의 입력 총 24회 통과.
- 긴 내용의 스크롤 끝 도달, 제목·취소 버튼 비활성 시 자동 정렬 확인.
- 누락 스크립트 0개, 검증 중 새 Console 오류 0개.
- 실제 기기의 터치와 시스템 뒤로가기는 아직 검증하지 않았습니다.

제작 도구: `AgentScripts/BuildCommonPopup.cs`. 기존 프리팹이 있으면 덮어쓰지 않도록 중단합니다.

검사 도구: Play Mode에서 `AgentScripts/VerifyCommonPopup.cs`의 `VerifyCommonPopup.Main`을 Unity Pipeline의 `run_script`로 실행합니다. 검사 중 임시 변경은 종료 시 복원합니다. 캡처와 결과는 현재 채팅 작업 폴더의 `popup-review`에 보관합니다.

