#!/usr/bin/env bash
# Stop 훅: 4.Domain 폴더를 고쳤으면 컴파일하고 EditMode 테스트를 돌려, 실패하면 종료 코드 2로 막는다.

# 1단계: stdin의 훅 입력을 읽고, 이미 훅 때문에 이어진 턴이면 같은 실패로 계속 막지 않게 바로 끝낸다.
input=""
if [ ! -t 0 ]; then
    input=$(cat)
fi
if printf '%s' "$input" | grep -Eq '"stop_hook_active"[[:space:]]*:[[:space:]]*true'; then
    exit 0
fi

# 2단계: 프로젝트 루트로 이동한다.
cd "${CLAUDE_PROJECT_DIR:-$(dirname "$0")/../..}" || exit 0

# 3단계: 커밋하지 않은 변경에 Assets/01_Script 아래 4.Domain 폴더의 파일이 없으면 아무것도 하지 않고 끝낸다.
if ! git -c core.quotepath=off status --porcelain -uall 2>/dev/null | grep -Eq 'Assets/01_Script/.*/4\. ?Domain/'; then
    exit 0
fi

# 4단계: 컴파일한다. 오류가 있으면 오류 내용을 적고 막는다.
compile_output=$(unity recompile --json --no-banner 2>&1)
compile_status=$?
if [ "$compile_status" -ne 0 ] || printf '%s' "$compile_output" | grep -Eq '"(failed|compilationFailed)":[[:space:]]*true'; then
    {
        echo "컴파일 오류가 있습니다."
        printf '%s\n' "$compile_output" | grep -E '"(message|file|line)"|error' | head -30
        echo "테스트를 고치지 말고 어떤 테스트가 왜 실패했는지 알린다."
    } >&2
    exit 2
fi

# 5단계: EditMode 테스트를 돌린다. 결과는 테스트마다 JSON 한 줄로 나온다.
test_output=$(unity command test run --mode editor --json --no-banner 2>&1)
test_status=$?

# 6단계: 실패한 테스트의 이름과 메시지를 모은다.
failed_lines=$(printf '%s\n' "$test_output" | grep -E '"status"[[:space:]]*:[[:space:]]*"(Failed|Error)"')
if [ -n "$failed_lines" ]; then
    {
        echo "실패한 EditMode 테스트가 있습니다."
        printf '%s\n' "$failed_lines" | sed -E 's/.*"fullName":"([^"]*)".*"message":(null|"([^"]*)").*/- \1: \3/'
        echo "테스트를 고치지 말고 어떤 테스트가 왜 실패했는지 알린다."
    } >&2
    exit 2
fi

# 7단계: 테스트 결과가 하나도 없고 명령이 실패했으면 돌리지 못한 것이므로 막는다.
if [ "$test_status" -ne 0 ] && ! printf '%s' "$test_output" | grep -q '"status"[[:space:]]*:[[:space:]]*"Passed"'; then
    {
        echo "EditMode 테스트를 돌리지 못했습니다."
        printf '%s\n' "$test_output" | head -20
        echo "테스트를 고치지 말고 어떤 테스트가 왜 실패했는지 알린다."
    } >&2
    exit 2
fi

exit 0
