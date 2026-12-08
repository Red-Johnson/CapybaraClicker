using System;
using NUnit.Framework;

// DeviceDateProvider가 기기 시계의 UTC 시각을 돌려주는지 확인하는 테스트.
public class DeviceDateProviderTests
{
    [Test]
    public void 읽은_값은_읽기_직전과_직후의_UtcNow_사이에_있다()
    {
        // 준비: 기기 날짜 공급자를 만든다.
        DeviceDateProvider provider = new DeviceDateProvider();

        // 실행: 읽기 직전과 직후의 시각 사이에서 값을 읽는다.
        DateTime before = DateTime.UtcNow;
        DateTime value = provider.UtcNow;
        DateTime after = DateTime.UtcNow;

        // 확인: 읽은 값이 두 시각 사이에 있어야 한다.
        Assert.That(value, Is.GreaterThanOrEqualTo(before));
        Assert.That(value, Is.LessThanOrEqualTo(after));
    }

    [Test]
    public void 읽은_값의_Kind는_Utc이다()
    {
        // 준비: 기기 날짜 공급자를 만든다.
        DeviceDateProvider provider = new DeviceDateProvider();

        // 실행: 시각을 읽는다.
        DateTime value = provider.UtcNow;

        // 확인: Kind가 Utc여야 한다.
        Assert.That(value.Kind, Is.EqualTo(DateTimeKind.Utc));
    }
}
