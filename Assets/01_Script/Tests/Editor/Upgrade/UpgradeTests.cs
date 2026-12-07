using System;
using System.Reflection;
using NUnit.Framework;

// Upgrade 엔티티가 정해 둔 규칙대로 움직이는지 확인하는 테스트.
public class UpgradeTests
{
    private const double BaseCost = 10;
    private const double CostGrowthRate = 2;
    private const double EffectPerLevel = 3;
    private const int MaxLevel = 5;

    // UpgradeSpec은 값을 Inspector로만 받으므로 리플렉션으로 테스트용 기획 값을 채운다.
    private static UpgradeSpec CreateSpec()
    {
        UpgradeSpec spec = new UpgradeSpec();
        SetField(spec, "_type", UpgradeType.ClickFlat);
        SetField(spec, "_name", "테스트");
        SetField(spec, "_descriptionFormat", "{0}");
        SetField(spec, "_costCurrencyType", CurrencyType.Gold);
        SetField(spec, "_baseCost", BaseCost);
        SetField(spec, "_costGrowthRate", CostGrowthRate);
        SetField(spec, "_effectPerLevel", EffectPerLevel);
        SetField(spec, "_maxLevel", MaxLevel);
        return spec;
    }

    private static void SetField(UpgradeSpec spec, string fieldName, object value)
    {
        typeof(UpgradeSpec).GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(spec, value);
    }

    [Test]
    public void 레벨이_0이면_비용은_기본_비용이다()
    {
        // 준비: 레벨 0 업그레이드를 만든다.
        Upgrade upgrade = new Upgrade(CreateSpec(), 0);

        // 확인: 비용이 기본 비용이어야 한다.
        Assert.That(upgrade.Cost.Amount, Is.EqualTo(BaseCost));
    }

    [Test]
    public void 레벨이_하나_오르면_비용에_비용_증가율이_곱해진다()
    {
        // 준비: 레벨 0 업그레이드를 만들고 올리기 전 비용을 적어 둔다.
        Upgrade upgrade = new Upgrade(CreateSpec(), 0);
        double before = upgrade.Cost.Amount;

        // 실행: 레벨을 하나 올린다.
        upgrade.TryLevelUp();

        // 확인: 비용이 이전 비용 × 비용 증가율이어야 한다.
        Assert.That(upgrade.Cost.Amount, Is.EqualTo(before * CostGrowthRate));
    }

    [Test]
    public void 레벨이_3이면_효과는_레벨당_효과의_3배이다()
    {
        // 준비: 레벨 3 업그레이드를 만든다.
        Upgrade upgrade = new Upgrade(CreateSpec(), 3);

        // 확인: 효과가 레벨당 효과 × 3이어야 한다.
        Assert.That(upgrade.Effect, Is.EqualTo(EffectPerLevel * 3));
    }

    [Test]
    public void 레벨이_0이면_효과는_0이다()
    {
        // 준비: 레벨 0 업그레이드를 만든다.
        Upgrade upgrade = new Upgrade(CreateSpec(), 0);

        // 확인: 효과가 0이어야 한다.
        Assert.That(upgrade.Effect, Is.EqualTo(0));
    }

    [Test]
    public void 최대_레벨이면_레벨업은_실패한다()
    {
        // 준비: 최대 레벨 업그레이드를 만든다.
        Upgrade upgrade = new Upgrade(CreateSpec(), MaxLevel);

        // 실행: 레벨을 올려 본다.
        bool result = upgrade.TryLevelUp();

        // 확인: 실패해야 한다.
        Assert.That(result, Is.False);
    }

    [Test]
    public void 최대_레벨이면_레벨이_오르지_않는다()
    {
        // 준비: 최대 레벨 업그레이드를 만든다.
        Upgrade upgrade = new Upgrade(CreateSpec(), MaxLevel);

        // 실행: 레벨을 올려 본다.
        upgrade.TryLevelUp();

        // 확인: 레벨이 그대로여야 한다.
        Assert.That(upgrade.Level, Is.EqualTo(MaxLevel));
    }

    [Test]
    public void 최대_레벨보다_낮으면_레벨업은_성공한다()
    {
        // 준비: 최대 레벨 바로 아래 업그레이드를 만든다.
        Upgrade upgrade = new Upgrade(CreateSpec(), MaxLevel - 1);

        // 실행: 레벨을 올린다.
        bool result = upgrade.TryLevelUp();

        // 확인: 성공해야 한다.
        Assert.That(result, Is.True);
    }

    [Test]
    public void 레벨이_0보다_작으면_만들_수_없다()
    {
        // 실행·확인: 레벨 -1로 만들면 예외가 나야 한다.
        Assert.Throws<ArgumentOutOfRangeException>(() => new Upgrade(CreateSpec(), -1));
    }

    [Test]
    public void 레벨이_최대_레벨보다_크면_만들_수_없다()
    {
        // 실행·확인: 최대 레벨보다 하나 큰 레벨로 만들면 예외가 나야 한다.
        Assert.Throws<ArgumentOutOfRangeException>(() => new Upgrade(CreateSpec(), MaxLevel + 1));
    }
}
