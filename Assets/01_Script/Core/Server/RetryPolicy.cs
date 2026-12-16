using System;

// 서버 요청 실패를 다시 시도할지와 다음 시도까지 기다릴 시간을 정하는 정적 클래스
public static class RetryPolicy
{
    // 처음 시도 뒤에 더 시도하는 최대 횟수
    public const int MaxRetryCount = 3;

    // 첫 재시도 전에 기다리는 시간(초). 이후 두 배씩 늘어난다.
    private const float BaseDelaySeconds = 1f;

    // 상태 코드를 보고 다시 시도할 만한 실패인지 답한다.
    public static bool ShouldRetry(long statusCode)
    {
        // 1단계: 연결이 끊겨 응답을 못 받은 경우(0)는 다시 시도한다.
        if (statusCode == 0)
        {
            return true;
        }

        // 2단계: 시간 초과(408)와 요청 과다(429)는 잠시 뒤 다시 시도한다.
        if (statusCode == 408 || statusCode == 429)
        {
            return true;
        }

        // 3단계: 서버 오류(5xx)는 다시 시도한다. 성공이나 나머지 4xx는 다시 보내도 결과가 같다.
        return 500 <= statusCode && statusCode < 600;
    }

    // n번째 재시도 전에 기다릴 시간(초)을 구한다.
    public static float GetDelaySeconds(int retryNumber)
    {
        // 1단계: 재시도는 1번째부터 최대 횟수까지만 있다.
        if (retryNumber < 1 || retryNumber > MaxRetryCount)
        {
            throw new ArgumentOutOfRangeException(nameof(retryNumber));
        }

        // 2단계: 1초, 2초, 4초처럼 횟수마다 두 배로 늘린다.
        return BaseDelaySeconds * (1 << (retryNumber - 1));
    }
}
