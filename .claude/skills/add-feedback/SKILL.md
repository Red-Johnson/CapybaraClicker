---
name: add-feedback
description: IFeedback을 구현하는 새 피드백 컴포넌트를 추가할 때 쓴다. 예: 피드백 추가, 타격 시 화면 흔들기, 대미지 숫자 띄우기. Assets/01_Script/Ingame/Feedback/에 <이름>Feedback.cs 하나만 만든다.
---

# add-feedback

카피바라 클릭 시 재생되는 연출(피드백) 컴포넌트를 하나 추가한다.

## 먼저 읽을 것

- `CLAUDE.md` (코드 규칙, UI·범위 규칙)
- `Assets/01_Script/Ingame/Feedback/IFeedback.cs`
- `Assets/01_Script/Ingame/Feedback/` 의 기존 피드백 (ScaleFeedback, FlashFeedback, SoundFeedback)
- `FeedbackContainer.cs`가 있으면 함께 읽는다. 현재 저장소에는 없고, `Capybara`가 `GetComponentsInChildren<IFeedback>()`로 피드백을 모아 `Play(ClickInfo)`를 호출한다. 이 구조를 먼저 확인한다.
- `Assets/01_Script/Ingame/Click/ClickInfo.cs` (Damage, HitPosition, ClickType)

## 작업 순서

1. `IFeedback`의 재생 메서드 시그니처(현재 `void Play(ClickInfo clickInfo)`)와 `ClickInfo`의 값을 확인하고, 새 연출에 필요한 참조·조절값을 정리한다.
2. `Capybara`, `FeedbackContainer`, `IFeedback`, `GameManager`나 기존 피드백을 바꿔야 하면 **파일을 만들기 전에 멈추고** 이유를 알린다. 사용자 확인 없이 고치지 않는다.
3. `Assets/01_Script/Ingame/Feedback/<이름>Feedback.cs` 하나만 만든다. `.meta`는 Unity가 만든다.
4. `dotnet format --verify-no-changes`로 서식 검사를 돌린다 (대상은 새 파일). 그다음 Unity CLI(또는 Unity MCP)가 연결돼 있으면 다시 컴파일해 Console에 오류가 없는지 확인한다. 연결이 없으면 "컴파일 미확인"으로 보고한다.

## 구현 규칙

- 클래스는 `MonoBehaviour, IFeedback`을 구현하고 클래스 위에 한국어 한 줄 주석을 단다. 메서드 안에는 단계마다 한국어 주석을 한 줄씩 단다.
- 재생 메서드는 연출만 한다. 골드나 게임 데이터를 바꾸지 않고, 다른 피드백·`Capybara`·`GameManager`를 참조하지 않는다.
- 조절값은 기본값을 둔 `[SerializeField] private _camelCase` 필드로 둔다. public 필드는 쓰지 않는다.
- 고정된 참조(`GetComponent` 등)는 `private void Awake()`에서 한 번 찾는다. 재생 때마다 찾지 않는다.
- 같은 대상에 Tween을 다시 시작하면 이전 Tween을 `DOKill()`로 끊고 기준값(원래 스케일·색·위치)에서 시작한다. 기준값은 Awake에서 저장한다.
- 필수 Inspector 칸이 비어 있으면 조용히 건너뛰지 않는다. `Debug.LogError`로 알리거나 `[RequireComponent]`를 쓴다.
- 씬과 프리팹은 건드리지 않는다. 붙이는 일은 사용자가 Unity에서 한다.
- UI 타입(TextMeshPro 등)을 새로 만들어 쓰지 않는다. 오브젝트 풀링 등 범위 밖 기능을 넣지 않는다.
- 요청에 없는 기능은 추가하지 않는다.

## 보고할 것

- 새 파일 경로와 기존 파일 변경 여부 (원칙적으로 새 파일 1개, 변경 없음)
- 서식 검사 결과, Console 컴파일 확인 여부 (미확인이면 그대로 밝힌다)
- 붙일 오브젝트 (`Capybara`의 자식이어야 `GetComponentsInChildren`에 잡힘), 연결할 Inspector 칸, Play에서 볼 동작
