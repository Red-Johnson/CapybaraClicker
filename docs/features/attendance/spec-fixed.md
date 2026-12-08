# 출석체크 확정 스펙

`spec-original.md`(기능 정의서)에 구현 전 확정한 규칙과 실제 구현 구조를 더한 명세다.

## 기능 개요

출석체크는 하루에 한 번 출석부에 적힌 보상을 받는 기능이다. 보상은 플레이어가 수령 버튼을 눌러야 지급된다.

## 확정한 규칙

### 출석 규칙

- 보상은 7칸(1~7일차)이고, 수령 버튼을 눌러야 계정에 즉시 지급된다.
- 하루를 빠뜨려도 진행 일수는 유지된다. 연속 출석이 아니라 누적 출석이다.
- 7일차를 받은 뒤 다음 수령부터는 1일차로 돌아간다.
- 하루에 한 번만 받을 수 있다.
- 처음 접속한 계정은 바로 1일차를 받을 수 있다.

### 날짜 기준

- 날짜는 한국 시간(UTC+9) 오전 5시에 바뀐다. 오전 4시 59분 59초까지는 전날이다.
- 시각은 기기 시계(UTC)를 쓰고, `ITimeProvider`로 분리해 서버 시간으로 바꿀 때 구현체만 교체한다.
- 기기 시계를 과거로 돌리면 받을 수 없다. 마지막으로 받은 날보다 뒤의 날이어야 받을 수 있다.
- 기기 시계를 미래로 돌리는 조작은 막지 않는다. 서버 저장으로 바꿀 때 해결한다.

### 보상

| 일차 | 보상 |
| --- | --- |
| 1일차 | 골드 100 |
| 2일차 | 골드 100 |
| 3일차 | 젬 5 |
| 4일차 | 골드 100 |
| 5일차 | 골드 100 |
| 6일차 | 젬 5 |
| 7일차 | 젬 5 |

보상 값은 `Assets/07_Data/AttendanceRewardTable.asset`에서 조정한다.

## 화면 흐름

1. 게임에 접속했을 때 오늘 보상을 아직 받지 않았으면 UI_AttendancePopup이 자동으로 열린다. 이미 받았으면 열리지 않는다.
2. HUD의 Attendance 버튼을 누르면 UI_AttendancePopup이 열린다.
3. 팝업은 열 때마다 날짜를 다시 판정해 7칸을 그린다.
   - 이미 받은 칸은 완료 표시(DoneCover, Check)를 보인다.
   - 오늘 받을 칸은 받을 수 있음 표시(Highlight)를 보인다.
   - 7일차를 받은 뒤 새 날이 되면 7칸이 모두 비어 있고 1일차가 받을 수 있음 상태다.
4. 보상 수령 버튼을 누르면 해당 일차의 칸에 완료 연출(체크가 커지며 나타남)이 나오고 보상이 즉시 지급된다.
5. 오늘 이미 받았으면 수령 버튼은 비활성화되고 안내 글은 "오늘 보상을 이미 받았어요."로 바뀐다. 오늘 받을 수 있으면 "오늘 출석 보상을 받으세요."를 보인다.
6. 수령한 뒤에도 팝업은 열려 있고, 닫기 버튼으로 닫는다.

## 저장

- 저장 항목은 이번 순환에서 받은 칸 수(0~7)와 마지막으로 받은 날짜 번호다.
- 지금은 PlayerPrefs에 이메일별로 저장한다. 키는 `<이메일>_Attendance_ClaimedCount`, `<이메일>_Attendance_LastClaimDay`다.
- 저장은 `IAttendanceRepository` 뒤에 두어, 서버 저장으로 바꿀 때 구현체만 교체한다.
- 수령할 때는 기록을 먼저 저장한 뒤 재화를 지급한다. 중간에 앱이 꺼져도 보상이 중복 지급되지 않는다.
- 저장된 값이 깨졌거나 범위를 벗어나면 맞춰서 읽는다. 값이 없으면 "받은 적 없음"으로 본다.

## 엣지 케이스

| 상황 | 처리 |
| --- | --- |
| 같은 날 두 번 수령 | 두 번째는 실패하고 기록과 재화는 그대로다. |
| 며칠을 빠뜨림 | 일차가 유지되어 다음 일차를 받는다. |
| 7일차 수령 직후(같은 날) | 7칸이 모두 완료로 보인다. |
| 7일차 수령 후 새 날 | 7칸이 비고 1일차를 받을 수 있다. |
| 기기 시계를 과거로 돌림 | 받을 수 없다. |
| 팝업을 연 채 오전 5시를 넘김 | 폴링하지 않는다. 팝업을 열 때와 수령할 때 날짜를 다시 판정한다. |
| 로그인하지 않고 GameScene 실행 | 자동 열기를 하지 않고 LoginScene으로 돌아간다. |

## 구조

`Assets/01_Script` 아래에 둔다.

| 구분 | 클래스 | 역할 |
| --- | --- | --- |
| Domain | `Attendance` | 출석 기록과 수령 규칙(수령 가능 여부, 일차 계산, 7일 순환, 날짜 번호 계산) |
| Domain | `AttendanceReward`, `AttendanceRewardTableSO` | 일차별 보상 기획 값 |
| Domain | `ITimeProvider` | 현재 시각(UTC) 공급 약속 |
| Repository | `IAttendanceRepository`, `PlayerPrefsAttendanceRepository` | 출석 기록 저장과 불러오기 |
| Manager | `AttendanceManager` | 기록 보관, 저장, `OnAttendanceChanged` 이벤트. 재화 지급은 하지 않는다. |
| Manager | `SystemTimeProvider` | 기기 시계 구현체 |
| UseCase | `ClaimAttendanceUseCase` | `CanExecute`, `Execute`. 수령 후 `CurrencyManager.Add`로 보상을 지급한다. |
| UI | `UI_AttendancePopup` | 7칸, 수령 버튼, 안내 글, 닫기 버튼. 출석 변화 이벤트를 구독해 갱신한다. |
| UI | `UI_AttendanceSlot` | 칸 하나의 글, 받을 수 있음 표시, 받음 표시와 연출 |
| UI | `UI_AttendanceButton` | HUD 출석 버튼 클릭 처리와 접속 시 자동 열기 |
| Test | `AttendanceTests` | `Attendance` 규칙 테스트 12개 |

씬에서는 `--- Manager ---` 아래에 `AttendanceManager`를 두고, `UI_AttendancePopup`은 꺼 둔 채 `UI_AttendanceButton`이 연다.

## 비고

- `UI_AttendanceSlot`은 `Day` 글만 바꾼다. 프리팹에서 `Day` 글의 둘째 줄이 `Amount` 글로 이어져 보이는 구조(Linked 오버플로)라서 `Amount` 글을 직접 바꾸면 둘째 줄이 사라진다.
- HUD 출석 버튼의 RedDot은 연결하지 않았다. 요청에 없어서 뺐다.
- 서버 저장으로 바꿀 때는 `IAttendanceRepository`와 `ITimeProvider`의 구현체만 교체한다.
