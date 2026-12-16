using NUnit.Framework;

// 서버 요청 실패를 다시 시도할지와 다음 시도까지 기다릴 시간을 정하는 RetryPolicy가 규칙대로 움직이는지 확인하는 테스트.
public class RetryPolicyTests
{
    [TestCase(0)]
    [TestCase(408)]
    [TestCase(429)]
    [TestCase(500)]
    [TestCase(502)]
    [TestCase(503)]
    [TestCase(504)]
    public void 연결_실패나_서버_사정이면_다시_시도한다(long statusCode)
    {
        // 실행·확인: 연결 실패(0), 시간 초과(408), 요청 과다(429), 서버 오류(5xx)는 다시 시도해야 한다.
        Assert.That(RetryPolicy.ShouldRetry(statusCode), Is.True);
    }

    [TestCase(400)]
    [TestCase(401)]
    [TestCase(403)]
    [TestCase(404)]
    [TestCase(422)]
    public void 요청이_잘못됐으면_다시_시도하지_않는다(long statusCode)
    {
        // 실행·확인: 같은 요청을 다시 보내도 결과가 같은 4xx는 다시 시도하지 않아야 한다.
        Assert.That(RetryPolicy.ShouldRetry(statusCode), Is.False);
    }

    [TestCase(200)]
    [TestCase(204)]
    public void 성공이면_다시_시도하지_않는다(long statusCode)
    {
        // 실행·확인: 성공 응답은 다시 시도할 이유가 없다.
        Assert.That(RetryPolicy.ShouldRetry(statusCode), Is.False);
    }

    [Test]
    public void 재시도는_최대_세_번이다()
    {
        // 확인: 요구사항대로 재시도 횟수는 3번이어야 한다.
        Assert.That(RetryPolicy.MaxRetryCount, Is.EqualTo(3));
    }

    [TestCase(1, 1f)]
    [TestCase(2, 2f)]
    [TestCase(3, 4f)]
    public void 재시도_횟수가_늘수록_기다리는_시간이_두_배씩_늘어난다(int retryNumber, float expectedSeconds)
    {
        // 실행: 몇 번째 재시도인지 넘겨 기다릴 시간을 구한다.
        float seconds = RetryPolicy.GetDelaySeconds(retryNumber);

        // 확인: 1초, 2초, 4초여야 한다.
        Assert.That(seconds, Is.EqualTo(expectedSeconds));
    }

    [TestCase(0)]
    [TestCase(-1)]
    public void 재시도_횟수가_1보다_작으면_기다리는_시간을_구할_수_없다(int retryNumber)
    {
        // 실행·확인: 재시도는 1번째부터 시작하므로 그보다 작은 값은 예외가 나야 한다.
        Assert.Throws<System.ArgumentOutOfRangeException>(() => RetryPolicy.GetDelaySeconds(retryNumber));
    }

    [Test]
    public void 최대_횟수를_넘긴_재시도는_기다리는_시간을_구할_수_없다()
    {
        // 실행·확인: 4번째 재시도는 없으므로 예외가 나야 한다.
        Assert.Throws<System.ArgumentOutOfRangeException>(
            () => RetryPolicy.GetDelaySeconds(RetryPolicy.MaxRetryCount + 1));
    }
}
