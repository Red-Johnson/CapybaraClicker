# 이슈 3. 받은 기록이 다시 접속해도 남는다 — 시그니처와 테스트 시나리오

`issues.md`의 이슈 3을 구현하기 전에 정한 시그니처와, 완료 조건에서 뽑은 테스트 시나리오다. 구현 코드와 테스트 코드는 담지 않는다.

관련 US: US-08, 관련 ADR: ADR-002, ADR-003

## 시그니처

### 파일 자리

| 구분 | 경로 | 이름 | 역할 |
| --- | --- | --- | --- |
| 유지 | `Assets/01_Script/Outgame/Attendance/Repository/IAttendanceRepository.cs` | `IAttendanceRepository` | 출석 기록 저장·불러오기 약속. 이미 있다. |
| 유지 | `Assets/01_Script/Outgame/Attendance/Repository/PlayerPrefsAttendanceRepository.cs` | `PlayerPrefsAttendanceRepository` | 이메일별 PlayerPrefs 저장 구현체. 이미 있다. |
| 유지 | `Assets/01_Script/Outgame/Attendance/Domain/Attendance.cs` | `Attendance` | 생성자의 범위 검사가 이미 있다. 그대로 쓴다. |
| 유지 | `Assets/01_Script/Outgame/Attendance/Manager/AttendanceManager.cs` | `AttendanceManager` | `Awake`의 불러오기·범위 맞춤과 저장 후 보상 반환이 이미 있다. 싱글톤이라 EditMode 시나리오가 없다. |

테스트 파일 자리: `Assets/01_Script/Tests/Editor/Attendance/PlayerPrefsAttendanceRepositoryTests.cs`(신규), `Assets/01_Script/Tests/Editor/Attendance/AttendanceTests.cs`(기존)

### IAttendanceRepository

```csharp
public interface IAttendanceRepository
{
    void Save(int claimedCount, long lastClaimDay);
    void Load(out int claimedCount, out long lastClaimDay);
}
```

### PlayerPrefsAttendanceRepository

```csharp
public class PlayerPrefsAttendanceRepository : IAttendanceRepository
{
    public PlayerPrefsAttendanceRepository(string email);
    public void Save(int claimedCount, long lastClaimDay);
    public void Load(out int claimedCount, out long lastClaimDay);
}
```

- 키는 `<이메일>_Attendance_ClaimedCount`(int), `<이메일>_Attendance_LastClaimDay`(문자열로 저장한 long)다.
- 저장소는 값을 검사하지 않고 있는 그대로 저장하고 읽는다. 범위 맞춤은 매니저가 한다.
- ADR-002 TODO(`PlayerDataRepository`에 묶을지)는 이 이슈에서 묶지 않기로 확정한다. 이슈 범위에 변경이 없고 지금 코드가 이미 독립 저장소로 동작한다.

### Attendance (변경 없음)

```csharp
public class Attendance
{
    public Attendance(int claimedCount = 0, long lastClaimDay = NeverClaimedDay);
}
```

### 실패하는 경우

| 대상 | 조건 | 돌려주거나 던지는 것 |
| --- | --- | --- |
| `PlayerPrefsAttendanceRepository` 생성자 | 이메일이 `null`이거나 빈 문자열이다 | `ArgumentException` |
| `PlayerPrefsAttendanceRepository.Load` | 그 이메일로 저장한 적이 없다 | `claimedCount` 0, `lastClaimDay` `NeverClaimedDay` |
| `PlayerPrefsAttendanceRepository.Load` | 저장된 날짜 번호 문자열이 숫자가 아니다 | `lastClaimDay`는 `NeverClaimedDay` |
| `Attendance` 생성자 | 받은 칸 수가 음수이거나 7보다 크다 | `ArgumentOutOfRangeException` |

## 테스트 시나리오

### 정상

- [x] [정상] PlayerPrefsAttendanceRepository.Load — 받은 칸 수 3, 날짜 번호 12345를 저장한 이메일로 불러오면 3과 12345가 나온다. [이미 동작]
- [x] [정상] PlayerPrefsAttendanceRepository.Load — 이메일 a@test.com에 (2, 100), b@test.com에 (5, 200)을 저장하고 각각 불러오면 값이 섞이지 않는다. [이미 동작]
- [x] [정상] PlayerPrefsAttendanceRepository.Save — 같은 이메일에 (1, 10) 다음 (2, 11)을 저장하고 불러오면 나중 값 (2, 11)이 나온다. [이미 동작]

### 경계

- [x] [경계] PlayerPrefsAttendanceRepository.Load — 받은 칸 수 0, 날짜 번호 `NeverClaimedDay`를 저장하고 불러오면 0과 `NeverClaimedDay`가 나온다. [이미 동작]
- [x] [경계] PlayerPrefsAttendanceRepository.Load — 받은 칸 수 7을 저장하고 불러오면 7이 나온다. [이미 동작]
- [x] [경계] PlayerPrefsAttendanceRepository.Load — int 범위를 넘는 날짜 번호 3000000000을 저장하고 불러오면 같은 값이 나온다. [이미 동작]
- [x] [경계] Attendance.Attendance — 받은 칸 수 0과 7로 만들면 예외 없이 `ClaimedCount`가 각각 0과 7이다. [이미 동작]

### 예외

- [x] [예외] PlayerPrefsAttendanceRepository.PlayerPrefsAttendanceRepository — 이메일이 `null`이면 `ArgumentException`이 난다. [이미 동작]
- [x] [예외] PlayerPrefsAttendanceRepository.PlayerPrefsAttendanceRepository — 이메일이 빈 문자열이면 `ArgumentException`이 난다. [이미 동작]
- [x] [예외] PlayerPrefsAttendanceRepository.Load — 저장한 적 없는 이메일로 불러오면 받은 칸 수 0, 날짜 번호 `NeverClaimedDay`가 나온다. [이미 동작]
- [x] [예외] PlayerPrefsAttendanceRepository.Load — 날짜 번호 키에 "abc"가 저장돼 있으면 `lastClaimDay`는 `NeverClaimedDay`다. [이미 동작]
- [x] [예외] Attendance.Attendance — 받은 칸 수 -1로 만들면 `ArgumentOutOfRangeException`이 난다. [이미 동작]
- [x] [예외] Attendance.Attendance — 받은 칸 수 8로 만들면 `ArgumentOutOfRangeException`이 난다. [이미 동작]

## 완료 조건 대조

| EditMode 완료 조건 | 지키는 시나리오 |
| --- | --- |
| 1. 저장한 값을 같은 이메일로 불러오면 같은 값 | `PlayerPrefsAttendanceRepository.Load — 받은 칸 수 3, 날짜 번호 12345를 저장한 이메일로 불러오면 3과 12345가 나온다.` |
| 2. 저장한 적 없는 이메일은 0과 받은 적 없음 | `PlayerPrefsAttendanceRepository.Load — 저장한 적 없는 이메일로 불러오면 받은 칸 수 0, 날짜 번호 NeverClaimedDay가 나온다.` |
| 3. 이메일 두 개의 값이 섞이지 않음 | `PlayerPrefsAttendanceRepository.Load — 이메일 a@test.com에 (2, 100), b@test.com에 (5, 200)을 저장하고 각각 불러오면 값이 섞이지 않는다.` |
| 4. 받은 칸 수가 음수이거나 8 이상이면 예외 | `Attendance.Attendance — 받은 칸 수 -1로 만들면 ArgumentOutOfRangeException이 난다.`, `Attendance.Attendance — 받은 칸 수 8로 만들면 ArgumentOutOfRangeException이 난다.` |

### 완료 조건 밖에서 더한 것

- `PlayerPrefsAttendanceRepository.Save — 나중 값 덮어쓰기`, 경계 3개, `Attendance` 생성자 0과 7 경계: 정상·경계 구분의 기본 기준
- 생성자의 `null`·빈 이메일, 깨진 날짜 문자열: 실패하는 경우 표의 행
- 겹치는 기존 테스트: `AttendanceTests`의 `범위를_벗어난_받은_칸_수는_만들_때_예외가_난다`가 완료 조건 4와 겹친다.

## Play로 확인 (시나리오로 만들지 않음)

`issues.md`의 Play 완료 조건이다. MonoBehaviour, 프리팹·씬 연결, Unity 콜백, 연출이 얽혀 EditMode 테스트로 확인할 수 없어 사람이 Play에서 본다.

1. Given 1일차를 수령한 계정, When Play를 멈췄다가 다시 시작해 같은 계정으로 들어와 팝업을 열면, Then 1일차 칸이 완료로 보이고, 수령 버튼이 꺼져 있고, 골드가 다시 늘지 않는다.
2. Given 수령한 직후, When 곧바로 Play를 멈췄다가 다시 시작하면, Then 같은 날 다시 받을 수 없고 골드는 100만 늘어 있다. 저장 순서(기록, 재화)는 이 방법으로 완전히 입증되지 않으므로 검수 때 코드로도 확인한다.
3. Given 계정 A가 오늘 수령했을 때, When 받은 적 없는 계정 B로 로그인하면, Then B는 1일차를 받을 수 있다.
4. Given 저장된 받은 칸 수가 범위를 벗어난 값(예: 99)으로 깨져 있을 때, When 접속하면, Then 예외 없이 0~7로 맞춰 읽고 팝업이 정상으로 열린다.
