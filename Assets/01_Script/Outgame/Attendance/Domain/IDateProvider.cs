using System;

// 오늘 날짜의 바탕이 되는 시각(UTC)을 알려 주는 약속. 서버 날짜로 바꿀 때는 구현체만 교체한다.
public interface IDateProvider
{
    DateTime UtcNow { get; }
}
