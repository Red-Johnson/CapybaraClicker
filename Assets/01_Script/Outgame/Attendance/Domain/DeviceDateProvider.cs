using System;

// 기기 시계의 UTC 시각을 돌려주는 날짜 공급자. 서버 날짜로 바꿀 때 이 구현체만 교체한다.
public class DeviceDateProvider : IDateProvider
{
    // 읽을 때마다 기기 시계의 UTC 시각을 새로 읽어 돌려준다.
    public DateTime UtcNow => DateTime.UtcNow;
}
