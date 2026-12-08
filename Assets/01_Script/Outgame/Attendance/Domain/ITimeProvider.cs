using System;

// 지금 시각(UTC)을 알려 주는 약속. 테스트에서는 시각을 바꿔 끼우고, 서버 시간으로 바꿀 때는 구현체만 교체한다.
public interface ITimeProvider
{
    DateTime UtcNow { get; }
}
