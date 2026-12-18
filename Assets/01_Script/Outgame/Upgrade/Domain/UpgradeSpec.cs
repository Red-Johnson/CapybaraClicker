using System;

// 업그레이드 한 줄의 기획 값. 서버(Supabase)가 보낸 값으로 만들고 코드에서는 읽기만 한다.
public class UpgradeSpec
{
    private readonly UpgradeType _type;
    private readonly string _name;
    private readonly string _descriptionFormat;
    private readonly CurrencyType _costCurrencyType;
    private readonly double _baseCost;
    private readonly double _costGrowthRate;
    private readonly double _effectPerLevel;
    private readonly int _maxLevel;

    public UpgradeSpec(
        UpgradeType type,
        string name,
        string descriptionFormat,
        CurrencyType costCurrencyType,
        double baseCost,
        double costGrowthRate,
        double effectPerLevel,
        int maxLevel)
    {
        _type = type;
        _name = name;
        _descriptionFormat = descriptionFormat;
        _costCurrencyType = costCurrencyType;
        _baseCost = baseCost;
        _costGrowthRate = costGrowthRate;
        _effectPerLevel = effectPerLevel;
        _maxLevel = maxLevel;
    }

    // 업그레이드 종류
    public UpgradeType Type => _type;

    // 화면에 보이는 이름
    public string Name => _name;

    // 설명 형식 (예: "클릭 파워 +{0}")
    public string DescriptionFormat => _descriptionFormat;

    // 비용으로 쓰는 재화 종류
    public CurrencyType CostCurrencyType => _costCurrencyType;

    // 레벨 0에서 첫 구매에 드는 기본 비용
    public double BaseCost => _baseCost;

    // 레벨이 오를 때마다 비용에 곱하는 증가율
    public double CostGrowthRate => _costGrowthRate;

    // 레벨 하나당 늘어나는 효과 값
    public double EffectPerLevel => _effectPerLevel;

    // 올릴 수 있는 최대 레벨
    public int MaxLevel => _maxLevel;

    // 서버가 보낸 한 줄(DTO)로 만든다. 종류나 재화 이름을 모르면 InvalidOperationException을 던진다. 숫자 범위는 Upgrade가 검사한다.
    public static UpgradeSpec FromDto(UpgradeSpecDTO dto)
    {
        // 1단계: 줄이 비어 있으면 예외를 던진다.
        if (dto == null)
        {
            throw new InvalidOperationException("업그레이드 스펙 한 줄이 비어 있습니다.");
        }

        // 2단계: 종류와 재화 이름을 enum으로 바꾼다. 재화 Count는 종류가 아니므로 거부한다.
        UpgradeType type = ParseName<UpgradeType>(dto.type, "업그레이드 종류");
        CurrencyType currency = ParseName<CurrencyType>(dto.costCurrency, $"[{type}] 비용 재화 종류");
        if (currency == CurrencyType.Count)
        {
            throw new InvalidOperationException($"[{type}] 비용 재화 종류를 알 수 없습니다: {dto.costCurrency}");
        }

        // 3단계: 나머지 값은 그대로 옮긴다.
        return new UpgradeSpec(type, dto.name, dto.descriptionFormat, currency, dto.baseCost, dto.costGrowthRate, dto.effectPerLevel, dto.maxLevel);
    }

    // 이름이 enum 이름과 같을 때만 값을 돌려준다. (대소문자와 앞뒤 공백은 무시, 숫자는 거부)
    private static T ParseName<T>(string name, string label) where T : struct, Enum
    {
        string trimmed = name == null ? string.Empty : name.Trim();
        if (!Enum.TryParse(trimmed, true, out T value)
            || !string.Equals(value.ToString(), trimmed, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"{label}을(를) 알 수 없습니다: {name}");
        }

        return value;
    }
}
