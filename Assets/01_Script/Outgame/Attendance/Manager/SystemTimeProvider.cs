using System;

// 기기 시계의 UTC 시각을 돌려주는 시간 공급자. 서버 시간으로 바꿀 때 이 구현체만 교체한다.
public class SystemTimeProvider : ITimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
}
