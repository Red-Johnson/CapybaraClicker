---
name: tdd-auto-loop
description: TDD 이슈 사이클(시나리오, Red, Green, 완료 조건 검증, Refactor, 커밋)을 사람에게 묻지 않고 끝까지 돌릴 때 쓴다. 사용법 /tdd-auto-loop 2 또는 /tdd-auto-loop 2-5 (이슈 번호나 범위). 각 단계를 서브에이전트로 따로 실행하고, 막히면 STOP하고 issue-{N}.md에 이유를 남긴다. 화면 연결과 Play 확인은 하지 않고, 끝날 때 사람이 Play로 볼 목록을 남긴다.
argument-hint: "2 또는 2-5"
disable-model-invocation: true
---

# tdd-auto-loop

`CLAUDE.md`의 「TDD 이슈 사이클」을 사람의 동의 없이 끝까지 돌린다. 이 세션은 지휘만 하고, 단계마다 서브에이전트를 띄워 일을 시킨 뒤 결과 JSON만 받는다.

`사전 점검 → 시나리오 → Red → Green → 완료 조건 검증 → Refactor → 커밋 → (다음 이슈) → 최종 보고`

입력: 이슈 번호 또는 범위 (`$ARGUMENTS`). `3`은 이슈 3 하나, `2-5`는 이슈 2, 3, 4, 5를 한 이슈씩 차례로 돌린다. 범위에서 한 이슈가 STOP이면 거기서 멈추고 남은 이슈는 돌리지 않는다. 형식이 틀리거나(`5-2`, 빈 값, 숫자가 아닌 값) 이슈 번호가 양의 정수가 아니면 사용법만 알리고 끝낸다.

## 원칙

- 사이클의 4단계(화면 연결과 Play 확인)는 하지 않는다. 씬·프리팹 연결, MonoBehaviour, UI 연결은 만들지 않고 「Play로 확인」 목록으로 남긴다.
- 이 세션은 코드 본문을 읽지 않는다. 코드는 서브에이전트만 본다. 이 세션이 하는 일은 서브에이전트 호출, JSON 판정, `git status`·`git hash-object`·`Grep`으로 하는 점검, `issue-{N}.md`에 STOP 절 쓰기, 보고다.
- 사람에게 묻지 않는다(`AskUserQuestion`을 쓰지 않는다). 모호하면 STOP이다. 추측하지 않는다.
- 서브에이전트는 `Agent` 도구로 띄운다. 단계마다 새 서브에이전트이고, `subagent_type`은 `general-purpose`다(완료 조건 검증만 `ac-verifier`). `fork`는 쓰지 않는다. 앞 단계가 끝나야 다음 단계를 할 수 있으므로 `run_in_background: false`로 기다린다.
- 단계는 건너뛰거나 순서를 바꾸지 않는다. 위 「건너뛰기」에 적힌 경우만 예외다.
- 커밋만 하고 푸시는 하지 않는다. `git checkout`, `git reset`, `git stash`로 작업 트리를 되돌리지 않는다.
- 세션 채팅은 존댓말, 문서는 평서문(`~다`)으로 쓴다.

## 0. 사전 점검 (이슈마다)

STOP이면 서브에이전트를 띄우지 않는다.

1. `docs/features/*/issues.md`를 찾는다. 하나뿐이면 그 기능을 쓰고, 여럿이거나 없으면 STOP이다(어느 기능인지 묻지 않는다).
2. `issues.md`에 `## 이슈 {N}.`이 있고, 그 이슈에 「완료 조건」이 있는지 `Grep`으로 본다. 없으면 STOP이다.
3. `git status --porcelain`이 비어 있어야 한다. 커밋하지 않은 변경이 하나라도 있으면 STOP이다(범위의 두 번째 이슈부터는 앞 이슈 커밋의 `left_out`이 남긴 파일도 여기서 걸린다).

사전 점검 STOP은 `issue-{N}.md`가 있을 때만 STOP 절을 쓴다. 없으면 파일을 새로 만들지 않고 최종 보고에만 적는다.

## 서브에이전트에 거는 공통 요청

모든 서브에이전트 요청의 맨 끝에 아래 블록을 그대로 붙인다.

````
## 자율 모드

- 부른 Skill이 사람의 승인(시그니처 승인, 시나리오 승인, 고칠 목록 승인, 덮어쓰기 확인 등)을 요구하면 승인된 것으로 보고 스스로 통과한다. 단 아래 「STOP」에 해당하는 모호함은 승인 대상이 아니라 STOP이다.
- 묻지 마라. 사람에게 질문하지 않는다. 모호하거나 이슈·PRD·시그니처가 서로 어긋나거나 정보가 모자라면 추측하지 말고 STOP한다.
- STOP은 하던 일을 멈추고 `"status": "STOP"`과 `"reason"`(한 문장, 무엇이 왜 막혔는지)을 담은 JSON을 내는 것이다. 그때까지 바꾼 파일은 되돌리지 않는다.
- Skill이 정한 원칙(수정 범위, 테스트 파일 금지, 커밋·푸시 금지 등)은 그대로 지킨다. Skill의 「보고」와 「끝에 알린다」는 하지 않는다. 대신 아래 JSON만 낸다.
- 출력은 아래에 정해 준 JSON 한 블록(```json 코드 블록 하나)뿐이다. 그 밖의 글(인사, 설명, 요약, 다른 코드 블록)은 한 글자도 쓰지 않는다.
- JSON의 키를 더하거나 빼지 않고 타입을 바꾸지 않는다. 해당 없는 값은 0, 빈 배열, 빈 문자열을 쓴다.
````

요청의 앞부분은 단계마다 아래 내용으로 채운다: 호출할 Skill(또는 에이전트)과 인자, 기능 이름, 이슈 번호, 앞 단계 JSON 중 필요한 값(코드는 붙이지 않는다), 그 단계 전용 지시, 결과 JSON 모양.

## JSON 판정과 다시 하기

서브에이전트가 돌려준 글에서 JSON을 판정한다. 아래 중 하나라도 해당하면 **모양이 틀린 것**이다.

- ```json 코드 블록이 정확히 하나가 아니다(없음, 둘 이상)
- 코드 블록 밖에 글이 있다
- JSON이 파싱되지 않는다
- 그 단계 JSON의 키가 모자라거나 남거나 타입이 다르다
- `stage`가 단계와 다르거나 `status`가 `OK`와 `STOP`이 아니다, 또는 `STOP`인데 `reason`이 비었다

처리는 단계마다 다르다.

- **Green 외의 단계**: 모양이 틀리면 같은 요청을 새 서브에이전트로 **한 번만** 다시 한다. 다시 하는 요청에는 어떤 점이 틀렸는지와 「직전 시도가 작업 트리를 이미 바꿨을 수 있으니 `git status`로 현재 상태를 먼저 보고, 이미 끝낸 일은 되풀이하지 말고 결과 JSON만 정확히 내라」를 덧붙인다. 또 틀리면 STOP이다.
- **Green**: 모양이 틀린 것도 실패 한 번으로 센다. 아래 Green 절을 따른다.
- 모양이 맞고 `status`가 `STOP`이면 다시 하지 않고(Green은 아래 예외) 그 단계의 STOP이다.
- 모양은 맞는데 값이 아래 「STOP 조건」에 걸리면 그 단계의 STOP이다.

## 1. 시나리오

`Agent`(general-purpose)에게 `Skill`로 `test-scenarios`를 이슈 번호 N으로 부르게 한다.

단계 전용 지시:

- `docs/features/{기능}/issue-{N}.md`가 이미 있으면 덮어쓰지 말고 STOP한다(`reason`에 "issue-N.md가 이미 있음"). 같은 이슈를 처음부터 다시 하려면 사람이 그 파일을 지워야 한다.
- 시그니처 승인(게이트 1)과 시나리오 승인(게이트 2)은 스스로 통과한다. 단 `TODO`가 하나라도 남거나, 이슈와 PRD가 어긋나거나, 완료 조건을 지키려면 시그니처에 없는 멤버가 필요하면 STOP이다.
- 기존 코드를 읽어 보고 **이미 그 동작을 지키는 것이 코드에서 확실한 시나리오**에만 줄 끝에 ` [이미 동작]`을 붙인다. 확실하지 않으면 붙이지 않는다. 이 표시는 테스트 이름과 내용에 넣지 않는다.
- `issues.md`의 EditMode 완료 조건 개수를 세어 `editmode_criteria`에, 시나리오로 못 옮긴 조건 개수를 `unmapped_criteria`에 담는다. 「Play로 확인」 조건은 `issue-{N}.md` 맨 아래 문장 그대로 `play_conditions`에 담는다(없으면 빈 배열).

결과 JSON:

```json
{
  "stage": "scenario",
  "status": "OK",
  "reason": "",
  "feature": "attendance",
  "issue_file": "docs/features/attendance/issue-1.md",
  "editmode_criteria": 1,
  "unmapped_criteria": 0,
  "scenarios": { "normal": 1, "boundary": 6, "exception": 10, "total": 17 },
  "already_working": 1,
  "todo_left": 0,
  "play_conditions": [
    "1. Given 로그인한 계정으로 GameScene에 들어왔을 때, When HUD 출석 버튼을 누르면, Then 팝업이 열리고 7칸이 보인다."
  ]
}
```

STOP 조건:

- 사전 점검 STOP과 `issue-{N}.md`가 이미 있음
- `todo_left`가 0이 아니다
- `editmode_criteria`가 1 이상인데 `scenarios.total`이 5보다 적다
- `unmapped_criteria`가 0이 아니다
- `editmode_criteria`가 0인데 `scenarios.total`이 0이 아니다(이슈와 시그니처가 어긋남, 모호하므로 STOP)
- `scenarios`의 `normal + boundary + exception`이 `total`과 다르다
- `already_working`이 `total`보다 크다

### 건너뛰기

`editmode_criteria`가 0이고 `scenarios.total`도 0이면 EditMode로 확인할 것이 없는 이슈다. Red, Green, 검증, Refactor를 건너뛰고, `play_conditions`를 「Play로 확인」 목록에 남기고, 바로 커밋(`issue-{N}.md`만 커밋)으로 간다. 진행 줄은 `[Red] 건너뜀(EditMode 완료 조건 없음)`처럼 쓴다.

## 2. Red

`Agent`(general-purpose)에게 `Skill`로 `tdd-red`를 이슈 번호 N으로 부르게 한다.

단계 전용 지시:

- `issue-{N}.md`의 줄 끝 ` [이미 동작]` 표시는 테스트 이름에 넣지 않는다.
- 새 테스트의 결과와 실패 이유를 세 갈래로 센다. `fail_no_impl`(구현이 없어서, `NotImplementedException`), `fail_not_yet`(있는 코드가 아직 그 일을 하지 않아서, 단언이 기대 값과 달라서 실패), `fail_other`(컴파일 오류, 테스트 준비 코드의 예외, 잘못된 단언 등 그 밖). Skill이 시키는 대로 테스트 쪽 문제를 먼저 고쳐 보고, 그래도 남은 것을 센다.
- 처음부터 통과한 테스트는 `[이미 동작]` 표시가 있으면 `pass_marked`에 개수로, 표시가 없으면 `pass_unmarked`에 테스트 이름으로 담는다.
- `existing_total`은 이번 이슈 전부터 있던 EditMode 테스트 개수, `existing_passed`는 Red 이후 그중 통과한 개수다.
- `test_files`와 `stub_files`에 만들거나 바꾼 파일을 `Assets/…` 상대 경로로 담는다(`.meta`는 뺀다).

결과 JSON:

```json
{
  "stage": "red",
  "status": "OK",
  "reason": "",
  "new_tests": 17,
  "fail_no_impl": 16,
  "fail_not_yet": 0,
  "fail_other": 0,
  "pass_marked": 1,
  "pass_unmarked": [],
  "existing_total": 25,
  "existing_passed": 25,
  "compile_errors": 0,
  "test_files": ["Assets/01_Script/Tests/Editor/Attendance/AttendanceRewardTableTests.cs"],
  "stub_files": ["Assets/01_Script/Outgame/Attendance/Domain/AttendanceRewardTableSO.cs"]
}
```

STOP 조건:

- `fail_other`가 1 이상이다. 앞의 둘(`fail_no_impl`, `fail_not_yet`)은 정상이다
- `pass_unmarked`가 비어 있지 않다(표시하지 않았는데 처음부터 통과함)
- `pass_marked`가 시나리오 단계의 `already_working`보다 크다
- `compile_errors`가 0이 아니다
- `fail_no_impl + fail_not_yet + fail_other + pass_marked + 길이(pass_unmarked)`가 `new_tests`와 다르다(모양 오류로 보고 한 번 다시 한 뒤에도 같으면 STOP)
- `new_tests`가 시나리오 단계의 `scenarios.total`과 다르다(시나리오 한 줄이 테스트 하나다)
- `existing_passed`가 `existing_total`보다 적다
- Unity Editor에 연결되지 않아 테스트를 돌리지 못했다

Red가 OK이면 `test_files`의 각 파일을 `git hash-object`로 해시해 **기준 해시**로 적어 둔다.

## 3. Green

`Agent`(general-purpose)에게 `Skill`로 `tdd-green`을 이슈 번호 N으로 부르게 한다. **최대 3번** 한다. 시도마다 새 서브에이전트다.

단계 전용 지시:

- 테스트 파일은 고치지 않는다. 테스트가 틀려 보이거나 테스트를 고쳐야만 통과하면 더 시도하지 말고 STOP한다(`reason`에 어느 테스트가 왜 틀려 보이는지).
- 시도 2번과 3번의 요청에는 앞 시도의 `reason`과 아직 실패하는 테스트 이름을 덧붙인다. 앞 시도가 남긴 구현은 되돌리지 않고 이어서 고친다.
- `attempt`에 이번이 몇 번째 시도인지 쓴다. `tests_modified`는 테스트 파일을 한 줄이라도 고쳤는지다.
- `changed_files`에 구현으로 바꾸거나 만든 파일을 `Assets/…` 상대 경로로 담는다(`.meta` 제외, 테스트 파일 제외).
- `left_for_later`에 Green이 만들지 않고 남긴 일(매니저 호출, UI 연결 등)을 한 줄씩 담는다.

결과 JSON:

```json
{
  "stage": "green",
  "status": "OK",
  "reason": "",
  "attempt": 1,
  "failed_before": 16,
  "failed_after": 0,
  "total_tests": 42,
  "passed_tests": 42,
  "existing_still_passing": true,
  "tests_modified": false,
  "checked_scenarios": 17,
  "unchecked_scenarios": 0,
  "changed_files": ["Assets/01_Script/Outgame/Attendance/Domain/AttendanceRewardTableSO.cs"],
  "left_for_later": ["AttendanceManager.Awake가 Validate()를 부르게 하는 일"]
}
```

**성공 조건**(모두 만족해야 Green OK): `status`가 `OK`, `failed_after`가 0, `passed_tests`가 `total_tests`와 같다, `existing_still_passing`이 `true`, `tests_modified`가 `false`, `unchecked_scenarios`가 0, 그리고 아래 해시 점검 통과.

**해시 점검**: Green 뒤 Red에서 적어 둔 `test_files`를 다시 해시해 기준 해시와 비교한다. 하나라도 다르면 `tests_modified`를 뭐라고 보고했든 즉시 STOP이다(재시도하지 않는다. `reason`: "Green이 테스트 파일을 고침").

**다시 하기**: 성공 조건을 만족하지 못하면 실패 한 번이다. 모양이 틀린 것도 한 번이다. 서브에이전트가 `status: "STOP"`을 낸 경우는 이유가 「테스트를 고쳐야 통과한다」이거나 「테스트가 틀려 보인다」이면 재시도 없이 즉시 STOP이고, 그 밖의 이유(구현 한도 초과, 컴파일 오류 등)는 실패 한 번으로 세고 다시 한다. 진행 줄은 시도마다 `[Green] 실패(1/3), 다시 한다`를 쓰고, 3번 모두 실패하면 `[Green] STOP(3번 실패)`다. 마지막 시도의 `reason`을 STOP 절에 적는다.

Green이 OK이면 `stub_files`, `changed_files`, `issue_file`을 모아 이 이슈의 **변경 파일 목록**에 더한다(시나리오 단계의 `issue_file`, Red의 `test_files`·`stub_files`, Green의 `changed_files`).

## 4. 완료 조건 검증

`Agent`에게 `subagent_type: "ac-verifier"`를 쓴다. Green을 한 서브에이전트와 반드시 다른 서브에이전트여야 한다(Green 서브에이전트에게 검증을 시키지 않는다).

단계 전용 지시:

- 입력은 기능 이름과 이슈 번호, 그리고 Green이 보고한 테스트 결과(`total_tests`, `passed_tests`)다. 테스트를 직접 돌릴 수 없으므로 이 값을 그대로 믿고 쓰며, 직접 확인한 값이 아니라는 점은 `reason`에 적지 않아도 된다.
- 에이전트의 기본 출력 형식(마크다운 목록)은 쓰지 않고 아래 JSON 한 블록만 낸다. 판정 기준은 에이전트의 정의를 그대로 따른다.
- 판정 값은 `pass`(✅), `partial`(⚠️), `fail`(❌)이다. `evidence`에는 테스트 이름과 `파일:줄`을 적는다. 근거 없이 `pass`를 주지 않는다.
- 「Play로 확인」 조건은 `code`에 `present`(코드 있음), `missing`(없거나 어긋남), `editor`(씬·프리팹 연결에 달림) 중 하나를 쓰고, `location`에 `파일:줄`(없으면 빈 문자열), `watch`에 사람이 Play에서 볼 것을 한두 줄로 적는다.
- 빠진 곳을 메울 시나리오 제안은 `suggested_scenarios`에 `test-scenarios` 형식 한 줄씩 담는다(없으면 빈 배열). 문서나 코드는 고치지 않는다.
- `status`는 검증을 끝냈는지만 뜻한다(`OK`). 충족 여부는 `summary`로 판정한다.

결과 JSON:

```json
{
  "stage": "verify",
  "status": "OK",
  "reason": "",
  "editmode": [
    {
      "no": 1,
      "verdict": "pass",
      "evidence": "테스트 `AttendanceRewardTableTests.유효한_보상_7개이면_예외가_나지_않는다` (AttendanceRewardTableTests.cs:70), 구현 AttendanceRewardTableSO.cs:20"
    }
  ],
  "play": [
    {
      "no": 1,
      "code": "present",
      "location": "UI_AttendancePopup.cs:30",
      "watch": "HUD 출석 버튼을 누르면 팝업이 열리고 7칸에 일차와 보상이 보이는지 본다"
    }
  ],
  "summary": {
    "editmode_total": 1,
    "pass": 1,
    "partial": 0,
    "fail": 0,
    "play_total": 5,
    "play_present": 2,
    "play_missing": 1,
    "play_editor": 2
  },
  "suggested_scenarios": []
}
```

STOP 조건:

- `summary.partial + summary.fail`이 1 이상이다. 완료 조건이 충족되지 않았으니 STOP이다. `reason`에 어느 조건 번호가 왜 모자라는지 쓰고, `suggested_scenarios`가 있으면 STOP 절에 함께 옮겨 적는다(사람이 `/tdd-red`부터 다시 할 때 쓴다)
- `summary.editmode_total`이 시나리오 단계의 `editmode_criteria`와 다르다
- `editmode` 배열 길이가 `editmode_total`과 다르거나 `play` 배열 길이가 `play_total`과 다르다
- `summary.pass + partial + fail`이 `editmode_total`과 다르다

`play`의 `missing`과 `editor`는 STOP이 아니다. 화면 연결(사이클 4단계)을 하지 않았으므로 정상이고, 최종 보고의 「Play로 확인」 목록에 그대로 올린다.

## 5. Refactor

`Agent`(general-purpose)에게 `Skill`로 `tdd-refactor`를 이슈 번호 N으로 부르게 한다.

단계 전용 지시:

- 고칠 목록의 승인(Skill의 5단계 멈춤)은 스스로 통과한다. 단 다음은 고치지 않고 「알림」으로만 둔다: 동작이 바뀌는 것, 테스트가 쓰는 이름, 씬·프리팹이 참조하는 이름, 이슈 밖 코드, 승인된 ADR로 정한 구조, 그리고 **EditMode 테스트가 지켜 주지 않는 코드(MonoBehaviour, UI)의 항목**(Play 확인 없이는 동작이 그대로인지 알 수 없으므로).
- 고칠 것이 없으면 `fixed`가 0이어도 `OK`다. 억지로 만들지 않는다.
- 테스트 파일은 고치지 않는다.
- `tests_before`는 시작할 때 통과한 개수, `tests_after`는 끝났을 때 통과한 개수다. `gave_up`은 되돌리고 포기한 항목, `notices`는 알림 개수다.

결과 JSON:

```json
{
  "stage": "refactor",
  "status": "OK",
  "reason": "",
  "tests_before": 42,
  "tests_after": 42,
  "fixed": 2,
  "gave_up": 0,
  "notices": 1,
  "compile_errors": 0,
  "format_checked": true,
  "changed_files": ["Assets/01_Script/Outgame/Attendance/Domain/AttendanceRewardTableSO.cs"]
}
```

STOP 조건:

- `tests_after`가 `tests_before`와 다르다(테스트가 깨지거나 개수가 줄었다)
- `tests_before`가 Green의 `total_tests`와 다르다
- `compile_errors`가 0이 아니다
- 해시 점검 실패: `test_files`를 다시 해시해 기준 해시와 다르면 STOP이다
- `status`가 `STOP`이다

`format_checked`가 `false`인 것은 STOP이 아니다(커밋의 pre-commit이 다시 검사한다). 최종 보고에 적는다. Refactor가 OK이면 `changed_files`를 변경 파일 목록에 더한다(이미 있는 파일은 한 번만 둔다).

## 6. 커밋

`Agent`(general-purpose)에게 아래 일을 시킨다. `Skill`은 쓰지 않는다. 커밋은 이슈 하나에 한 번이다.

단계 전용 지시:

- 입력으로 변경 파일 목록(위에서 모은 `Assets/…` 경로)과 기능 이름, 이슈 번호를 준다.
- `git status --short`로 바뀐 파일을 본다. **변경 파일 목록에 있는 파일과 그 `.meta`만** 경로를 하나씩 적어 `git add`한다. `git add -A`나 `git add .`를 쓰지 않는다. 목록에 없는데 바뀐 파일(Unity가 건드린 설정 등)은 올리지 않고 `left_out`에 경로를 담는다. 비밀 값이 든 파일(`.env`, `credentials.json` 등)은 올리지 않는다.
- 메시지는 `feat: {기능 이름} 이슈 {N} {한국어 요약 한 줄}` 꼴이다. 기능 이름은 `issues.md` 제목에서 따온 짧은 한국어 이름이다(예: `feat: 출석 이슈 1 보상 표 검사 추가`). 건너뛰기로 문서만 커밋하면 접두사를 `chore:`로 쓴다. 메시지 끝에 이 세션이 안내받은 `Co-Authored-By` 줄이 있으면 붙인다.
- husky pre-commit이 서식(`Tools/Lint`)에서 막으면 `--no-verify` 같은 우회를 하지 않는다. 이번 이슈 파일의 서식만 고쳐(들여쓰기 4칸, 인터페이스 멤버에 접근성 한정자 없음) 다시 `git add`하고 **한 번만** 다시 커밋한다. 또 막히면 STOP한다.
- 푸시하지 않는다.

결과 JSON:

```json
{
  "stage": "commit",
  "status": "OK",
  "reason": "",
  "commit": "a1b2c3d",
  "message": "feat: 출석 이슈 1 보상 표 검사 추가",
  "files": ["Assets/01_Script/Outgame/Attendance/Domain/AttendanceRewardTableSO.cs"],
  "left_out": [],
  "lint_passed": true
}
```

STOP 조건:

- `status`가 `STOP`이다(서식 두 번 실패 등)
- `commit`이 비었다
- `message`가 `feat: ` 또는 `chore: `로 시작하지 않는다

커밋이 끝난 뒤 `git status --porcelain`을 한 번 더 본다. 비어 있지 않으면 최종 보고의 비고에 남은 파일을 적는다(`left_out`과 같은 것이다). 이것이 범위의 다음 이슈 사전 점검에서 STOP을 만든다.

## STOP 처리

어느 단계든 STOP이면 이 이슈는 거기서 끝이다. 범위라면 남은 이슈도 돌리지 않는다.

1. `docs/features/{기능}/issue-{N}.md`가 있으면 맨 끝에 `## 자율 루프 STOP` 절을 쓴다. 이미 있으면 그 절 안에 아래 묶음을 아래로 더한다. 파일이 없으면 만들지 않는다.

```
## 자율 루프 STOP

- 단계: Green
- 이유: 3번 모두 실패했다. 마지막 실패: `Validate`가 null 칸에서 NullReferenceException을 던진다.
- 시도: 3/3
- 작업 트리: 되돌리지 않았고 커밋하지 않았다. 바뀐 파일은 `git status`로 본다.
```

   - 검증 STOP이면 `suggested_scenarios`를 이 절 아래 목록으로 더한다.
   - 이유는 서브에이전트가 낸 `reason`을 그대로 쓴다. 이 세션이 지어내지 않는다.
2. 진행 줄을 `[단계] STOP(이유 짧게)` 한 줄로 쓴다.
3. 사람에게 묻지 않고 최종 보고로 간다.

## 진행 줄

단계가 끝날 때마다 한 줄만 쓴다. 범위일 때는 앞에 `이슈 N `을 붙인다.

```
[사전 점검] OK
[시나리오] OK
[Red] OK
[Green] 실패(1/3), 다시 한다
[Green] OK
[검증] OK
[Refactor] OK
[커밋] OK
[Green] STOP(3번 실패)
```

서브에이전트의 JSON과 내용을 채팅에 그대로 붙여 넣지 않는다.

## 최종 보고

끝나면(모든 이슈가 커밋됐거나 어느 이슈에서 STOP이 났을 때) 아래를 쓴다.

1. 이슈마다 **단계별 결과 표**를 쓴다. 건너뛴 단계는 `건너뜀`, 돌리지 못한 단계는 `-`로 쓴다.

| 단계 | 결과 | 비고 |
| --- | --- | --- |
| 사전 점검 | OK | |
| 시나리오 | OK | 시나리오 17개(정상 1, 경계 6, 예외 10), 이미 동작 1 |
| Red | OK | 새 테스트 17개, 실패 16(구현 없음 16, 아직 안 함 0, 그 밖 0), 통과 1(표시됨) |
| Green | OK | 1번째 시도, 통과 42/42 |
| 검증 | OK | EditMode 1개 중 ✅ 1, ⚠️ 0, ❌ 0 |
| Refactor | OK | 고침 2, 포기 0, 알림 1, 통과 42 유지 |
| 커밋 | OK | `a1b2c3d feat: 출석 이슈 1 보상 표 검사 추가` |

2. STOP이 난 이슈는 단계, 이유, `issue-{N}.md`의 STOP 절 위치, 사람이 다음에 할 일(예: 테스트를 고친 뒤 `/tdd-green N`부터)을 쓴다. 범위에서 돌리지 못한 이슈는 `이슈 N: 앞 이슈 STOP으로 돌리지 않음`으로 쓴다.
3. 사람이 Play로 볼 **「Play로 확인」 완료 조건 목록**을 이슈마다 쓴다. 검증 단계가 있었으면 `play` 값을 쓰고, 없었으면(건너뛰기, 검증 전 STOP) 시나리오 단계의 `play_conditions`를 쓴다.

```
### 이슈 1 — Play로 확인
1. Given …, When …, Then …. — 코드 있음(UI_AttendancePopup.cs:30). Play에서: HUD 출석 버튼을 누르면 …
2. Given …. — 코드 없음. 화면 연결 단계에서 만들어야 한다.
3. Given …. — 씬·프리팹 연결에 달림(Editor에서 연결한 뒤 확인).
```

4. 맨 끝에 다음을 한 줄씩 적는다. 화면 연결(씬·프리팹, UI 연결)과 Play 확인은 하지 않았다는 것, `left_for_later` 중 사람이 할 일, `format_checked`가 `false`였거나 `left_out`이 있었던 곳, 푸시는 하지 않았다는 것.
