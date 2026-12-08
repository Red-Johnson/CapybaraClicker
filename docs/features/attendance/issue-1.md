# 이슈 1. 출석 팝업을 열어 7칸 보상을 본다 — 시그니처와 테스트 시나리오

`issues.md`의 이슈 1을 구현하기 전에 정한 시그니처와, 완료 조건에서 뽑은 테스트 시나리오다. 구현 코드와 테스트 코드는 담지 않는다.

관련 US: US-02, US-09 / 관련 ADR: ADR-005, ADR-006, ADR-007

## 시그니처

### 파일 자리

| 구분 | 경로 (`Assets/01_Script` 아래) | 이름 | 역할 |
| --- | --- | --- | --- |
| 변경 | `Outgame/Attendance/Domain/AttendanceRewardTableSO.cs` | `AttendanceRewardTableSO` | `Validate()`를 더한다. 7칸인지, 각 칸이 `Currency`로 만들어지는지 검사한다. |
| 변경 | `Outgame/Attendance/Manager/AttendanceManager.cs` | `AttendanceManager` | `Awake`의 직접 7칸 확인을 `_rewardTable.Validate()` 호출로 바꾼다. 멤버 시그니처는 그대로다. |
| 변경 | `UI/Attendance/UI_AttendancePopup.cs` | `UI_AttendancePopup` | 켜진 연출 이미지 4개를 `Awake`에서 끈다(ADR-007). Play 조건이라 시나리오는 없다. |
| 신규 | `Tests/Editor/Attendance/AttendanceRewardTableTests.cs` | `AttendanceRewardTableTests` | 보상 표 검사 테스트 |
| 유지 | `AttendanceReward.cs`, `AttendanceManager.GetReward`, `UI_AttendanceButton`, `UI_AttendanceSlot` | | 이 이슈에서 바꾸지 않는다. |

`Assets/07_Data/AttendanceRewardTable.asset`은 테스트를 받은 뒤 사람이 Unity Editor에서 만들고 고친다. 이 문서의 작업 범위가 아니다.

테스트 파일 자리: `Assets/01_Script/Tests/Editor/Attendance/AttendanceRewardTableTests.cs`

### AttendanceRewardTableSO

```csharp
// 현재 시그니처에 아래 한 줄만 더한다. Rewards와 _rewards는 그대로다.
public void Validate();
```

- 보상이 `Attendance.CycleLength`(7)개이고 각 보상이 `Currency`로 만들어지면 아무것도 하지 않는다. 틀리면 예외를 던진다.
- 테스트는 `ScriptableObject.CreateInstance<AttendanceRewardTableSO>()`로 만들고, `_rewards`와 `AttendanceReward`의 `_currencyType`, `_amount`는 리플렉션으로 채운다(`UpgradeTests` 방식).

### UI_AttendancePopup

```csharp
// 필드 하나만 더한다. Play 조건이라 시나리오는 없다.
[SerializeField] private GameObject[] _staticEffects;
```

- `Confetti`, `FxGlow`, `FxRays`, `FxSparkle`을 Unity Editor에서 연결하고, `Awake`가 모두 끈다.

### 실패하는 경우

| 대상 | 조건 | 돌려주거나 던지는 것 |
| --- | --- | --- |
| `Validate` | 보상이 6개, 8개, 0개처럼 7개가 아님 | `InvalidOperationException`. 메시지는 "출석 보상은 7칸이어야 합니다: N칸"이다. |
| `Validate` | 어느 칸이 null임 | `InvalidOperationException`. 메시지에 일차를 담는다. |
| `Validate` | 어느 칸이 `Currency`로 못 만들어짐(종류가 `Count`나 미정의, 금액이 음수·NaN·무한대) | `InvalidOperationException`. 메시지에 일차를 담고 `InnerException`에 `Currency`의 `ArgumentOutOfRangeException`을 넣는다. |
| `Validate` | 7칸 모두 유효함(금액 0 포함) | 예외 없이 끝난다. |

## 테스트 시나리오

### 정상

- [x] [정상] AttendanceRewardTableSO.Validate — 1·2·4·5일차가 골드 100이고 3·6·7일차가 젬 5인 보상 7개이면 예외가 나지 않는다

### 경계

- [x] [경계] AttendanceRewardTableSO.Validate — 유효한 보상이 6개(7보다 하나 적음)이면 `InvalidOperationException`이 난다
- [x] [경계] AttendanceRewardTableSO.Validate — 유효한 보상이 8개(7보다 하나 많음)이면 `InvalidOperationException`이 난다
- [x] [경계] AttendanceRewardTableSO.Validate — 금액이 0인 골드 보상이 섞인 유효한 7개이면 예외가 나지 않는다
- [x] [경계] AttendanceRewardTableSO.Validate — 종류가 젬이고 금액이 0인 보상이 섞인 유효한 7개이면 예외가 나지 않는다
- [x] [경계] AttendanceRewardTableSO.Validate — 1일차(첫 칸)만 금액이 음수이면 `InvalidOperationException`이 난다
- [x] [경계] AttendanceRewardTableSO.Validate — 7일차(마지막 칸)만 금액이 음수이면 `InvalidOperationException`이 난다

### 예외

- [x] [예외] AttendanceRewardTableSO.Validate — 보상이 0개이면 `InvalidOperationException`이 난다
- [x] [예외] AttendanceRewardTableSO.Validate — 보상이 6개이면 예외 메시지에 "6칸"이 들어 있다
- [x] [예외] AttendanceRewardTableSO.Validate — 4일차 칸이 null이면 `InvalidOperationException`이 나고 메시지에 "4일차"가 들어 있다
- [x] [예외] AttendanceRewardTableSO.Validate — 3일차 칸의 종류가 `CurrencyType.Count`이면 `InvalidOperationException`이 난다
- [x] [예외] AttendanceRewardTableSO.Validate — 3일차 칸의 종류가 정의되지 않은 값(`(CurrencyType)99`)이면 `InvalidOperationException`이 난다
- [x] [예외] AttendanceRewardTableSO.Validate — 3일차 칸의 금액이 -1이면 `InvalidOperationException`이 나고 메시지에 "3일차"가 들어 있다
- [x] [예외] AttendanceRewardTableSO.Validate — 3일차 칸의 금액이 NaN이면 `InvalidOperationException`이 난다
- [x] [예외] AttendanceRewardTableSO.Validate — 3일차 칸의 금액이 무한대이면 `InvalidOperationException`이 난다
- [x] [예외] AttendanceRewardTableSO.Validate — 3일차 칸의 금액이 -1이면 `InnerException`이 `ArgumentOutOfRangeException`이다
- [x] [예외] AttendanceRewardTableSO.Validate — 2일차 칸의 금액이 -1이고 5일차 칸이 null이면 `InvalidOperationException`이 나고 메시지에 "2일차"가 들어 있다

## Play로 확인 (시나리오로 만들지 않음)

`issues.md`의 Play 완료 조건이다. MonoBehaviour, 프리팹·씬 연결, Unity 콜백, 연출이 얽혀 EditMode 테스트로 확인할 수 없어 사람이 Play에서 본다.

1. Given 로그인한 계정으로 GameScene에 들어왔을 때, When HUD 출석 버튼을 누르면, Then 팝업이 열리고 7칸에 일차와 보상 종류·금액이 보인다. 1·2·4·5일차는 골드 100, 3·6·7일차는 젬 5이고 칸의 아이콘도 그에 맞다.
2. Given 팝업이 열려 있을 때, When 닫기 버튼을 누르면, Then 팝업이 닫히고, HUD 출석 버튼을 다시 누르면 다시 열린다.
3. Given 팝업이 열려 있을 때, Then `Confetti`, `FxGlow`, `FxRays`, `FxSparkle`이 보이지 않는다.
4. Given 로그인하지 않고 GameScene을 바로 실행했을 때, When 씬이 시작되면, Then 경고가 남고 LoginScene이 열린다.
5. Given 보상 표가 연결되지 않았거나 7칸이 아닐 때, When 플레이를 시작하면, Then Console에 예외가 찍힌다.
