# 이슈 5. 다음 날부터 일차가 이어지고 7일 뒤 1일차로 돌아간다 — 시그니처와 테스트 시나리오

`issues.md`의 이슈 5를 구현하기 전에 정한 시그니처와, 완료 조건에서 뽑은 테스트 시나리오다. 구현 코드와 테스트 코드는 담지 않는다.

관련 US: US-05, US-06, 관련 ADR: ADR-004, ADR-005

## 시그니처

### 파일 자리

| 구분 | 경로 | 이름 | 역할 |
| --- | --- | --- | --- |
| 유지 | `Assets/01_Script/Outgame/Attendance/Domain/Attendance.cs` | `Attendance` | 누적 출석과 7일 순환 규칙(`TryClaim`, `GetClaimableDay`, `GetDisplayedClaimedCount`)이 이미 있다. 그대로 쓴다. |
| 유지 | `Assets/01_Script/Outgame/Attendance/Domain/AttendanceRewardTableSO.cs` | `AttendanceRewardTableSO` | 일차별 보상 표. 이슈 1에서 다뤘다. 이 이슈에서 바꾸지 않는다. |
| 유지 | `Assets/01_Script/Outgame/Attendance/Manager/AttendanceManager.cs` | `AttendanceManager` | `GetReward(day)`가 보상 표에서 `Currency`를 읽는다. 싱글톤이라 EditMode 시나리오가 없다. |
| 유지 | `Assets/01_Script/Outgame/Attendance/UseCase/ClaimAttendanceUseCase.cs` | `ClaimAttendanceUseCase` | 받은 보상의 종류로 지급한다. MonoBehaviour 매니저에 기대므로 EditMode 시나리오가 없다. |

테스트 파일 자리: `Assets/01_Script/Tests/Editor/Attendance/AttendanceTests.cs`(기존)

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

- 수령할 때 받은 칸 수가 7이면 0으로 되돌린 뒤 하나 늘린다. 빠뜨린 날이 있어도 받은 칸 수는 그대로다.
- 화면에 그릴 받은 칸 수는 7칸을 다 받은 상태에서 오늘이 마지막 수령일이면 7, 새 날이면 0이다. 그 밖에는 받은 칸 수 그대로다.

### 실패하는 경우

| 대상 | 조건 | 돌려주거나 던지는 것 |
| --- | --- | --- |
| `Attendance.TryClaim` | 오늘이 마지막 수령일이거나 그보다 앞이다 | `false`, `claimedDay` 0, 기록은 그대로 |

## 테스트 시나리오

### 정상

- [x] [정상] Attendance.TryClaim — 마지막 수령일이 10이고 받은 칸 수가 1인 기록이 날짜 번호 11로 수령하면 `true`가 나오고 `claimedDay`가 2, `ClaimedCount`가 2다. [이미 동작]
- [x] [정상] Attendance.GetClaimableDay — 받은 칸 수가 3이면 4가 나온다. [이미 동작]
- [x] [정상] Attendance.GetDisplayedClaimedCount — 받은 칸 수가 2이고 마지막 수령일이 10일 때 오늘이 11이면 2가 나온다. [이미 동작]
- [x] [정상] Attendance.TryClaim — 7일을 연달아 수령한 기록이 다음 날 수령하면 `claimedDay`가 1이고 `ClaimedCount`가 1이다. [이미 동작]

### 경계

- [x] [경계] Attendance.TryClaim — 마지막 수령일이 10이고 받은 칸 수가 1인 기록이 6일 뒤인 16으로 수령하면 `claimedDay`가 2다. [이미 동작]
- [x] [경계] Attendance.TryClaim — 받은 칸 수가 6이고 마지막 수령일이 10인 기록이 11로 수령하면 `claimedDay`가 7이고 `ClaimedCount`가 7이다. [이미 동작]
- [x] [경계] Attendance.GetClaimableDay — 받은 칸 수가 7이면 1이 나온다. [이미 동작]
- [x] [경계] Attendance.GetDisplayedClaimedCount — 받은 칸 수가 7이고 마지막 수령일이 10일 때 오늘이 10이면 7이 나온다. [이미 동작]
- [x] [경계] Attendance.GetDisplayedClaimedCount — 받은 칸 수가 7이고 마지막 수령일이 10일 때 오늘이 11이면 0이 나온다. [이미 동작]
- [x] [경계] Attendance.GetDisplayedClaimedCount — 받은 칸 수가 6이고 마지막 수령일이 10일 때 오늘이 11이면 6이 나온다. [이미 동작]

### 예외

- [x] [예외] Attendance.GetDisplayedClaimedCount — 받은 칸 수가 7이고 마지막 수령일이 11일 때 오늘이 10(시계를 과거로 돌린 상태)이면 7이 나온다. [이미 동작]
- [x] [예외] Attendance.TryClaim — 받은 칸 수가 7이고 마지막 수령일이 10인 기록이 같은 날 10으로 수령하면 `false`가 나오고 `ClaimedCount`가 7 그대로다. [이미 동작]

## 완료 조건 대조

| EditMode 완료 조건 | 지키는 시나리오 |
| --- | --- |
| 1. 첫날 수령 뒤 다음 날 수령하면 2일차, 칸 수 2 | `Attendance.TryClaim — 마지막 수령일이 10이고 받은 칸 수가 1인 기록이 날짜 번호 11로 수령하면 true가 나오고 claimedDay가 2, ClaimedCount가 2다.` |
| 2. 6일 뒤 수령해도 2일차 | `Attendance.TryClaim — 마지막 수령일이 10이고 받은 칸 수가 1인 기록이 6일 뒤인 16으로 수령하면 claimedDay가 2다.` |
| 3. 7일 연속 뒤 다음 날 수령하면 1일차, 칸 수 1 | `Attendance.TryClaim — 7일을 연달아 수령한 기록이 다음 날 수령하면 claimedDay가 1이고 ClaimedCount가 1이다.` |
| 4. 7일차를 받은 날의 화면 칸 수는 7 | `Attendance.GetDisplayedClaimedCount — 받은 칸 수가 7이고 마지막 수령일이 10일 때 오늘이 10이면 7이 나온다.` |
| 5. 다음 날의 화면 칸 수 0, 받을 일차 1 | `Attendance.GetDisplayedClaimedCount — … 오늘이 11이면 0이 나온다.`, `Attendance.GetClaimableDay — 받은 칸 수가 7이면 1이 나온다.` |

### 완료 조건 밖에서 더한 것

- `Attendance.GetClaimableDay` 받은 칸 수 3: 정상 구분의 공개 멤버 기본 시나리오
- `Attendance.GetDisplayedClaimedCount` 받은 칸 수 2와 6: 7이 아닐 때 칸 수가 그대로인 것
- `Attendance.TryClaim` 받은 칸 수 6에서 7일차: 순환 직전 경계
- `Attendance.GetDisplayedClaimedCount` 시계를 과거로 돌린 7칸, `Attendance.TryClaim` 7칸 같은 날 재수령: 실패하는 경우 표와 PRD의 시계 규칙
- 겹치는 기존 테스트: `AttendanceTests`의 `다음_날이_되면_다음_일차를_받는다`, `며칠을_빠뜨려도_진행_일수는_유지된다`, `일곱_일을_받은_다음_수령은_1일차부터_다시_시작한다`, `일곱_일을_받은_날에는_일곱_칸이_모두_받음이다`, `일곱_일을_받은_뒤_새_날이_되면_화면은_빈_칸으로_시작한다`가 완료 조건 1~5와 겹친다.

## Play로 확인 (시나리오로 만들지 않음)

`issues.md`의 Play 완료 조건이다. MonoBehaviour, 프리팹·씬 연결, Unity 콜백, 연출이 얽혀 EditMode 테스트로 확인할 수 없어 사람이 Play에서 본다.

1. Given 받은 칸 수가 2이고 마지막 수령일이 어제인 기록(`..._Attendance_ClaimedCount`, `..._Attendance_LastClaimDay` 값으로 만든다), When 접속해 수령하면, Then 3일차 칸에 체크가 나오고 젬이 5 늘며 골드는 늘지 않는다. 1·2일차는 완료로 남아 있다.
2. Given 받은 칸 수가 3이고 마지막 수령일이 어제인 기록, When 수령하면, Then 4일차 칸에 체크가 나오고 골드가 100 늘어난다.
3. Given 받은 칸 수가 1이고 마지막 수령일이 5일 전인 기록, When 수령하면, Then 2일차를 받는다(빠뜨린 날이 있어도 유지).
4. Given 받은 칸 수가 7이고 마지막 수령일이 오늘인 기록, When 팝업을 열면, Then 7칸이 모두 완료로 보이고 수령 버튼이 꺼져 있다.
5. Given 받은 칸 수가 7이고 마지막 수령일이 어제인 기록, When 팝업을 열면, Then 7칸이 모두 비어 있고 1일차에 받을 수 있음 표시가 있다. 이때 수령하면 골드가 100 늘고 1일차만 완료로 보인다.
6. Given 마지막 수령일이 오늘보다 뒤인 기록(기기 시계를 과거로 돌린 상태), When 접속하면, Then 팝업이 저절로 열리지 않고 수령 버튼이 꺼져 있다.
