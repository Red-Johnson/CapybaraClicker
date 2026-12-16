using System;
using NUnit.Framework;

// 서버가 준 JSON을 PlayerData로 바꾸는 규칙(빈 값은 기본 데이터, 깨진 값은 오류)을 확인하는 테스트.
public class PlayerDataJsonTests
{
    [TestCase("")]
    [TestCase("   ")]
    [TestCase("{}")]
    [TestCase("null")]
    public void 저장된_적_없는_본문은_기본_데이터가_된다(string body)
    {
        // 실행: 서버가 신규 유저에게 주는 빈 본문을 읽는다.
        PlayerData data = PlayerData.FromJson(body);

        // 확인: 재화와 업그레이드가 비어 있는 데이터여야 한다.
        Assert.That(data, Is.Not.Null);
        Assert.That(data.currencies, Is.Empty);
        Assert.That(data.upgrades, Is.Empty);
    }

    [Test]
    public void 본문이_null이어도_기본_데이터가_된다()
    {
        // 실행: 본문 자체가 null이다.
        PlayerData data = PlayerData.FromJson(null);

        // 확인: 기본 데이터여야 한다.
        Assert.That(data.currencies, Is.Empty);
        Assert.That(data.upgrades, Is.Empty);
    }

    [Test]
    public void 한쪽이_빠지거나_null이어도_빈_목록으로_채운다()
    {
        // 실행: 재화만 있거나 업그레이드가 null인 본문을 읽는다.
        PlayerData onlyCurrencies = PlayerData.FromJson("{\"currencies\":{\"Gold\":5}}");
        PlayerData nullUpgrades = PlayerData.FromJson("{\"currencies\":{\"Gold\":5},\"upgrades\":null}");

        // 확인: 없는 쪽은 null이 아니라 빈 목록이어야 한다.
        Assert.That(onlyCurrencies.upgrades, Is.Not.Null.And.Empty);
        Assert.That(nullUpgrades.upgrades, Is.Not.Null.And.Empty);
        Assert.That(nullUpgrades.currencies[CurrencyType.Gold], Is.EqualTo(5));
    }

    [Test]
    public void 저장된_재화와_업그레이드를_읽는다()
    {
        // 실행: 값이 들어 있는 본문을 읽는다.
        PlayerData data = PlayerData.FromJson(
            "{\"currencies\":{\"Gold\":120.5,\"Gem\":7},\"upgrades\":{\"ClickFlat\":3,\"AutoPercent\":1}}");

        // 확인: 값이 그대로 들어와야 한다.
        Assert.That(data.currencies[CurrencyType.Gold], Is.EqualTo(120.5));
        Assert.That(data.currencies[CurrencyType.Gem], Is.EqualTo(7));
        Assert.That(data.upgrades[UpgradeType.ClickFlat], Is.EqualTo(3));
        Assert.That(data.upgrades[UpgradeType.AutoPercent], Is.EqualTo(1));
    }

    [Test]
    public void 모르는_필드는_무시한다()
    {
        // 실행: 서버가 걸러 주지 않은 모르는 필드가 섞인 본문을 읽는다.
        PlayerData data = PlayerData.FromJson("{\"foo\":1,\"currencies\":{\"Gold\":5}}");

        // 확인: 아는 값만 읽어야 한다.
        Assert.That(data.currencies[CurrencyType.Gold], Is.EqualTo(5));
    }

    [TestCase("{깨진 JSON")]
    [TestCase("[1,2,3]")]
    [TestCase("{\"currencies\":{\"Gold\":\"abc\"}}")]
    public void 읽을_수_없는_본문은_오류가_난다(string body)
    {
        // 실행·확인: 깨진 JSON, 객체가 아닌 JSON, 값 형식이 틀린 JSON은 InvalidOperationException이어야 한다.
        Assert.Throws<InvalidOperationException>(() => PlayerData.FromJson(body));
    }

    [Test]
    public void JSON으로_바꿨다가_다시_읽으면_같은_값이다()
    {
        // 준비: 값이 든 데이터를 만든다.
        PlayerData original = new PlayerData();
        original.currencies[CurrencyType.Gold] = 42.5;
        original.upgrades[UpgradeType.AllPercent] = 2;

        // 실행: JSON으로 바꿨다가 다시 읽는다.
        PlayerData restored = PlayerData.FromJson(original.ToJson());

        // 확인: 값이 같아야 한다.
        Assert.That(restored.currencies[CurrencyType.Gold], Is.EqualTo(42.5));
        Assert.That(restored.upgrades[UpgradeType.AllPercent], Is.EqualTo(2));
    }

    [Test]
    public void JSON에는_재화와_업그레이드_두_키가_항상_들어간다()
    {
        // 실행: 비어 있는 데이터를 JSON으로 바꾼다.
        string json = new PlayerData().ToJson();

        // 확인: 서버가 부분 저장을 지우지 않도록 두 키가 모두 있어야 한다.
        Assert.That(json, Does.Contain("\"currencies\""));
        Assert.That(json, Does.Contain("\"upgrades\""));
    }
}
