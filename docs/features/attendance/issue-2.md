# 이슈 2. 첫 접속 계정이 1일차 보상을 받는다 — 시그니처와 테스트 시나리오

`issues.md`의 이슈 2를 구현하기 전에 정한 시그니처와, 완료 조건에서 뽑은 테스트 시나리오다. 구현 코드와 테스트 코드는 담지 않는다.

관련 US: US-03, US-04, US-07, 관련 ADR: ADR-001, ADR-003, ADR-006

## 시그니처

### 파일 자리

| 구분 | 경로 | 이름 | 역할 |
| --- | --- | --- | --- |
| 변경(이름·타입) | `Assets/01_Script/Outgame/Attendance/Domain/IDateProvider.cs` | `IDateProvider` | 오늘 날짜의 바탕이 되는 시각(UTC)을 주는 약속. 기존 `ITimeProvider.cs`를 이름 바꿔 대신한다. |
| 변경(이동·이름) | `Assets/01_Script/Outgame/Attendance/Domain/DeviceDateProvider.cs` | `DeviceDateProvider` | 기기 시계 구현체. 기존 `Manager/SystemTimeProvider.cs`를 `Domain` 폴더로 옮기고 이름을 바꾼다. |
| 변경(사용처) | `Assets/01_Script/Outgame/Attendance/Manager/AttendanceManager.cs` | `AttendanceManager` | `Awake`에서 `DeviceDateProvider`를 만들고 `IDateProvider`로 든다. 공개 멤버는 그대로다. |
| 유지 | `Assets/01_Script/Outgame/Attendance/Domain/Attendance.cs` | `Attendance` | 규칙 메서드와 `GetDayNumber`(5시 경계 변환)가 이미 있다. 그대로 쓴다. |
| 유지 | `Assets/01_Script/Outgame/Attendance/UseCase/ClaimAttendanceUseCase.cs` | `ClaimAttendanceUseCase` | `CanExecute`, `Execute`가 이미 있다. 그대로 쓴다. |

테스트 파일 자리: `Assets/01_Script/Tests/Editor/Attendance/AttendanceTests.cs`(기존), `Assets/01_Script/Tests/Editor/Attendance/DeviceDateProviderTests.cs`(신규)

### IDateProvider

```csharp
public interface IDateProvider
{
    DateTime UtcNow { get; }
}
```

- ADR-001 TODO 확정: `IDateProvider`는 UTC 시각을 돌려주고, 한국 시간 오전 5시 경계 변환은 지금처럼 `Attendance.GetDayNumber`가 맡는다. 근거는 이슈 2의 완료 조건 4, 5가 "시각 → 날짜 번호" 계산을 EditMode로 확인하라고 하고, 이미 있는 순수 정적 메서드와 테스트가 그것을 지키기 때문이다. 서버 날짜로 바꿀 때도 공급자는 시각만 바꿔 끼우면 된다.

### DeviceDateProvider

```csharp
public class DeviceDateProvider : IDateProvider
{
    public DateTime UtcNow { get; }
}
```

- 기기 시계의 `DateTime.UtcNow`를 그대로 돌려준다. 값을 저장하지 않고 읽을 때마다 새로 읽는다.

### Attendance (변경 없음)

```csharp
public class Attendance
{
    public const int CycleLength = 7;
    public const long NeverClaimedDay = -1;
    public Attendance(int claimedCount = 0, long lastClaimDay = NeverClaimedDay);
    public int ClaimedCount { get; }
    public long LastClaimDay { get; }
    public static long GetDayNumber(DateTime utcNow);
    public bool CanClaim(long today);
    public int GetClaimableDay();
    public int GetDisplayedClaimedCount(long today);
    public bool TryClaim(long today, out int claimedDay);
}
```

- 받을 수 있는 조건은 `today > LastClaimDay`다.
- `AttendanceManager`와 `ClaimAttendanceUseCase`의 공개 멤버는 바뀌지 않는다. 둘은 싱글톤을 쓰는 클래스라 EditMode 시나리오가 없고 Play 조건으로 남는다.

### 실패하는 경우

| 대상 | 조건 | 돌려주거나 던지는 것 |
| --- | --- | --- |
| `Attendance.TryClaim` | `today`가 `LastClaimDay`와 같거나 작다 | `false`, `claimedDay`는 0, 기록은 그대로 |
| `Attendance.CanClaim` | `today`가 `LastClaimDay`와 같거나 작다 | `false` |

## 테스트 시나리오

### 정상

- [x] [정상] Attendance.CanClaim — 받은 적 없는 기록(`new Attendance()`)에 오늘 날짜 번호를 주면 `true`다. [이미 동작]
- [x] [정상] Attendance.GetClaimableDay — 받은 적 없는 기록이면 받을 일차는 1이다. [이미 동작]
- [x] [정상] Attendance.TryClaim — 받은 적 없는 기록이 오늘 수령하면 `true`를 돌려주고 `claimedDay`는 1이다. [이미 동작]
- [x] [정상] Attendance.TryClaim — 받은 적 없는 기록이 오늘 수령하면 `ClaimedCount`는 1, `LastClaimDay`는 오늘 날짜 번호가 된다. [이미 동작]
- [x] [정상] DeviceDateProvider.UtcNow — 읽은 값이 읽기 직전과 직후의 `DateTime.UtcNow` 사이에 있다.
- [x] [정상] DeviceDateProvider.UtcNow — 읽은 값의 `Kind`가 `DateTimeKind.Utc`다.

### 경계

- [x] [경계] Attendance.GetDayNumber — 한국 시간 오전 4시 59분 59초(UTC 20시 1초 전)와 5시 정각(UTC 20시)이면 5시 정각의 번호가 하루 큰 값이다. [이미 동작]
- [x] [경계] Attendance.GetDayNumber — 한국 시간 오전 5시와 다음 날 오전 4시 59분 59초이면 두 번호가 같다. [이미 동작]
- [x] [경계] Attendance.CanClaim — `LastClaimDay`가 10이고 `today`가 10이면 `false`다. [이미 동작]
- [x] [경계] Attendance.CanClaim — `LastClaimDay`가 10이고 `today`가 11이면 `true`다. [이미 동작]

### 예외

- [x] [예외] Attendance.TryClaim — 오늘 이미 수령한 기록이 같은 날 다시 수령하면 `false`를 돌려주고 `claimedDay`는 0이다. [이미 동작]
- [x] [예외] Attendance.TryClaim — 오늘 이미 수령한 기록이 같은 날 다시 수령해도 `ClaimedCount`는 1 그대로다. [이미 동작]
- [x] [예외] Attendance.CanClaim — `LastClaimDay`가 11이고 `today`가 10이면(기기 시계를 과거로 돌린 상태) `false`다. [이미 동작]
- [x] [예외] Attendance.TryClaim — `LastClaimDay`가 11이고 `today`가 10이면 `false`를 돌려주고 `ClaimedCount`와 `LastClaimDay`는 그대로다. [이미 동작]

## 완료 조건 대조

| EditMode 완료 조건 | 지키는 시나리오 |
| --- | --- |
| 1. 받은 적 없는 기록, 수령 가능 여부와 받을 일차 | `Attendance.CanClaim — 받은 적 없는 기록(new Attendance())에 오늘 날짜 번호를 주면 true다.`, `Attendance.GetClaimableDay — 받은 적 없는 기록이면 받을 일차는 1이다.` |
| 2. 받은 적 없는 기록이 오늘 수령 | `Attendance.TryClaim — 받은 적 없는 기록이 오늘 수령하면 true를 돌려주고 claimedDay는 1이다.`, `Attendance.TryClaim — … ClaimedCount는 1, LastClaimDay는 오늘 날짜 번호가 된다.` |
| 3. 같은 날 다시 수령하면 실패 | `Attendance.TryClaim — 오늘 이미 수령한 기록이 같은 날 다시 수령하면 false를 돌려주고 claimedDay는 0이다.`, `Attendance.TryClaim — … ClaimedCount는 1 그대로다.` |
| 4. 4시 59분 59초와 5시 정각 | `Attendance.GetDayNumber — 한국 시간 오전 4시 59분 59초와 5시 정각이면 5시 정각의 번호가 하루 큰 값이다.` |
| 5. 5시와 다음 날 4시 59분 59초 | `Attendance.GetDayNumber — 한국 시간 오전 5시와 다음 날 오전 4시 59분 59초이면 두 번호가 같다.` |
| 6. 마지막 수령일이 오늘보다 뒤이면 받을 수 없음 | `Attendance.CanClaim — LastClaimDay가 11이고 today가 10이면 false다.` |

### 완료 조건 밖에서 더한 것

- `DeviceDateProvider.UtcNow` 시나리오 2개: `ITimeProvider`를 `IDateProvider`로 바꾸고 구현체를 `DeviceDateProvider`로 옮기는 변경(ADR-001, `issues.md`의 "현재 코드와의 관계" 이슈 2 행)이 이 이슈에서 새로 생기는 코드라서 더했다.
- `Attendance.CanClaim` 경계 2개(`LastClaimDay`와 같은 날, 하루 뒤)와 `Attendance.TryClaim`의 `LastClaimDay` 뒤 날짜 실패 1개: 실패하는 경우 표의 모든 행을 지키기 위해 더했다.

## Play로 확인 (시나리오로 만들지 않음)

`issues.md`의 Play 완료 조건이다. MonoBehaviour, 프리팹·씬 연결, Unity 콜백, 연출이 얽혀 EditMode 테스트로 확인할 수 없어 사람이 Play에서 본다.

1. Given 받은 적 없는 새 계정으로 GameScene에 들어왔을 때, When 팝업을 열면, Then 1일차 칸에 받을 수 있음 표시가 있고, 수령 버튼이 켜져 있고, 안내 글이 "오늘 출석 보상을 받으세요."이다.
2. Given 위 상태에서, When 수령 버튼을 누르면, Then HUD의 골드가 100 늘고, 1일차 칸에 체크가 커지며 나타나고, 받을 수 있음 표시가 사라진다.
3. Given 수령한 직후, Then 수령 버튼이 꺼지고, 안내 글이 "오늘 보상을 이미 받았어요."로 바뀌고, 팝업은 열려 있다.
4. Given 수령한 뒤, When 팝업을 닫았다가 다시 열면, Then 같은 상태로 그려지고 수령 버튼은 꺼져 있어 같은 날 두 번째 수령이 불가능하다.
