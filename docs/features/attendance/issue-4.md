# 이슈 4. 접속하면 미수령일 때만 팝업이 열린다 — 시그니처와 테스트 시나리오

`issues.md`의 이슈 4를 구현하기 전에 정한 시그니처와, 완료 조건에서 뽑은 테스트 시나리오다. 구현 코드와 테스트 코드는 담지 않는다.

관련 US: US-01, 관련 ADR: ADR-006

## 시그니처

### 파일 자리

| 구분 | 경로 | 이름 | 역할 |
| --- | --- | --- | --- |
| 유지 | `Assets/01_Script/UI/Attendance/UI_AttendanceButton.cs` | `UI_AttendanceButton` | `Start`에서 로그인 확인, 클릭 연결, 미수령이면 팝업 자동 열기 |
| 유지 | `Assets/01_Script/Outgame/Attendance/UseCase/ClaimAttendanceUseCase.cs` | `ClaimAttendanceUseCase.CanExecute()` | 수령 가능 여부 (이슈 2의 결과를 그대로 쓴다) |

새로 정하는 시그니처는 없다. 이 이슈의 동작은 모두 MonoBehaviour(`UI_AttendanceButton`)와 싱글톤(`AccountManager`)에 있어 순수 C# 규칙으로 꺼낼 것이 없다.

테스트 파일 자리: 없음

### 실패하는 경우

| 대상 | 조건 | 돌려주거나 던지는 것 |
| --- | --- | --- |
| 없음 | 새 시그니처가 없다 | 해당 없음 |

## 테스트 시나리오

### 정상

없음. EditMode로 확인할 새 순수 C# 규칙이 없다.

### 경계

없음. 위와 같다.

### 예외

없음. 위와 같다.

## 완료 조건 대조

| EditMode 완료 조건 | 지키는 시나리오 |
| --- | --- |
| 없음 (`issues.md`가 EditMode 조건을 「없음」으로 적었다) | 해당 없음 |

### 완료 조건 밖에서 더한 것

- 없음

## Play로 확인 (시나리오로 만들지 않음)

`issues.md`의 Play 완료 조건이다. MonoBehaviour, 프리팹·씬 연결, Unity 콜백, 연출이 얽혀 EditMode 테스트로 확인할 수 없어 사람이 Play에서 본다.

1. Given 오늘 보상을 아직 받지 않은 계정, When GameScene에 들어오면, Then HUD 출석 버튼을 누르지 않아도 팝업이 저절로 열린다.
2. Given 오늘 이미 보상을 받은 계정(저장된 기록), When GameScene에 들어오면, Then 팝업이 열리지 않고, HUD 출석 버튼을 누르면 열린다.
3. Given 자동으로 열린 팝업, When 닫기 버튼을 누르면, Then 팝업이 닫히고 같은 접속 동안 다시 저절로 열리지 않는다.
4. Given 로그인하지 않고 GameScene을 바로 실행했을 때, Then 팝업이 열리지 않고 LoginScene이 열린다.
