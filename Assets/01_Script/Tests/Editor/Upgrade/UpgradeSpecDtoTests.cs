using System;
using NUnit.Framework;

// 서버가 보낸 업그레이드 한 줄(DTO)을 UpgradeSpec으로 바꾸는 규칙(FromDto)이 정해 둔 대로 움직이는지 확인하는 테스트.
public class UpgradeSpecDtoTests
{
    private static UpgradeSpecDTO CreateDto()
    {
        return new UpgradeSpecDTO
        {
            type = "ClickPercent",
            name = "온천 힐링",
            descriptionFormat = "클릭 데미지 {0}%",
            costCurrency = "Gem",
            baseCost = 100,
            costGrowthRate = 1.2,
            effectPerLevel = 5,
            maxLevel = 50,
        };
    }

    [Test]
    public void 유효한_DTO이면_값이_그대로_UpgradeSpec이_된다()
    {
        // 실행: 유효한 DTO로 UpgradeSpec을 만든다.
        UpgradeSpec spec = UpgradeSpec.FromDto(CreateDto());

        // 확인: 종류, 재화 종류, 숫자가 DTO와 같아야 한다.
        Assert.That(spec.Type, Is.EqualTo(UpgradeType.ClickPercent));
        Assert.That(spec.Name, Is.EqualTo("온천 힐링"));
        Assert.That(spec.DescriptionFormat, Is.EqualTo("클릭 데미지 {0}%"));
        Assert.That(spec.CostCurrencyType, Is.EqualTo(CurrencyType.Gem));
        Assert.That(spec.BaseCost, Is.EqualTo(100));
        Assert.That(spec.CostGrowthRate, Is.EqualTo(1.2));
        Assert.That(spec.EffectPerLevel, Is.EqualTo(5));
        Assert.That(spec.MaxLevel, Is.EqualTo(50));
    }

    [Test]
    public void 종류_이름의_대소문자와_앞뒤_공백은_무시한다()
    {
        // 준비: 종류와 재화 이름을 소문자에 공백을 붙여 만든다.
        UpgradeSpecDTO dto = CreateDto();
        dto.type = " clickflat ";
        dto.costCurrency = " gold ";

        // 실행과 확인: 같은 종류로 읽혀야 한다.
        UpgradeSpec spec = UpgradeSpec.FromDto(dto);
        Assert.That(spec.Type, Is.EqualTo(UpgradeType.ClickFlat));
        Assert.That(spec.CostCurrencyType, Is.EqualTo(CurrencyType.Gold));
    }

    [Test]
    public void DTO가_없으면_예외를_던진다()
    {
        Assert.Throws<InvalidOperationException>(() => UpgradeSpec.FromDto(null));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("Unknown")]
    [TestCase("0")]
    public void 알_수_없는_업그레이드_종류이면_예외를_던진다(string type)
    {
        UpgradeSpecDTO dto = CreateDto();
        dto.type = type;

        Assert.Throws<InvalidOperationException>(() => UpgradeSpec.FromDto(dto));
    }

    [TestCase(null)]
    [TestCase("Unknown")]
    [TestCase("1")]
    [TestCase("Count")]
    public void 알_수_없는_재화_종류이면_예외를_던진다(string currency)
    {
        UpgradeSpecDTO dto = CreateDto();
        dto.costCurrency = currency;

        Assert.Throws<InvalidOperationException>(() => UpgradeSpec.FromDto(dto));
    }
}
