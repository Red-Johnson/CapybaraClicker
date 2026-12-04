using System;

// 기획 값(UpgradeSpec) 하나와 지금 레벨을 들고 있는 업그레이드 엔티티. 종류(Type)로 서로를 구별한다.
public class Upgrade : IEquatable<Upgrade>
{
    private readonly UpgradeSpec _spec;
    private int _level;

    public UpgradeType Type => _spec.Type;
    public string Name => _spec.Name;
    public string DescriptionFormat => _spec.DescriptionFormat;
    public int Level => _level;
    public int MaxLevel => _spec.MaxLevel;
    public bool IsMaxLevel => _level >= _spec.MaxLevel;

    // 지금 레벨에서 다음 레벨로 올리는 비용: 기본 비용 × 비용 증가율^레벨
    public Currency Cost => new Currency(_spec.CostCurrencyType, _spec.BaseCost * Math.Pow(_spec.CostGrowthRate, _level));

    // 지금 레벨의 효과: 레벨당 효과 × 레벨
    public double Effect => _spec.EffectPerLevel * _level;

    // 기획 값과 시작 레벨을 받아 만든다. 값이 말이 안 되면 어떤 값이 잘못됐는지 적은 예외를 던진다.
    public Upgrade(UpgradeSpec spec, int level = 0)
    {
        // 1단계: 기획 값이 비어 있는지 확인한다.
        if (spec == null)
        {
            throw new ArgumentNullException(nameof(spec), "기획 값(UpgradeSpec)이 비어 있습니다.");
        }

        // 2단계: 종류와 비용 재화 종류가 정의된 값인지 확인한다.
        if (!Enum.IsDefined(typeof(UpgradeType), spec.Type))
        {
            throw new ArgumentOutOfRangeException(nameof(spec), spec.Type, "유효한 업그레이드 종류가 아닙니다.");
        }

        if (!Enum.IsDefined(typeof(CurrencyType), spec.CostCurrencyType) || spec.CostCurrencyType == CurrencyType.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(spec), spec.CostCurrencyType, $"[{spec.Type}] 비용 재화 종류가 유효하지 않습니다.");
        }

        // 3단계: 숫자 값의 범위를 확인한다. NaN도 걸러지도록 "맞는 경우"로 검사한다.
        if (!(spec.BaseCost > 0) || double.IsInfinity(spec.BaseCost))
        {
            throw new ArgumentOutOfRangeException(nameof(spec), spec.BaseCost, $"[{spec.Type}] 기본 비용은 0보다 큰 유한한 수여야 합니다.");
        }

        if (!(spec.CostGrowthRate > 1) || double.IsInfinity(spec.CostGrowthRate))
        {
            throw new ArgumentOutOfRangeException(nameof(spec), spec.CostGrowthRate, $"[{spec.Type}] 비용 증가율은 1보다 큰 유한한 수여야 합니다.");
        }

        if (!(spec.EffectPerLevel > 0) || double.IsInfinity(spec.EffectPerLevel))
        {
            throw new ArgumentOutOfRangeException(nameof(spec), spec.EffectPerLevel, $"[{spec.Type}] 레벨당 효과는 0보다 큰 유한한 수여야 합니다.");
        }

        if (spec.MaxLevel <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(spec), spec.MaxLevel, $"[{spec.Type}] 최대 레벨은 0보다 커야 합니다.");
        }

        // 4단계: 레벨이 0부터 최대 레벨 사이인지 확인한다.
        if (level < 0 || level > spec.MaxLevel)
        {
            throw new ArgumentOutOfRangeException(nameof(level), level, $"[{spec.Type}] 레벨은 0부터 최대 레벨 {spec.MaxLevel}까지여야 합니다.");
        }

        _spec = spec;
        _level = level;
    }

    // 레벨을 하나 올린다. 최대 레벨이면 올리지 않고 false를 돌려준다.
    public bool TryLevelUp()
    {
        // 1단계: 최대 레벨이면 실패한다.
        if (IsMaxLevel)
        {
            return false;
        }

        // 2단계: 레벨을 올린다.
        _level++;
        return true;
    }

    // 종류가 같으면 같은 업그레이드다.
    public bool Equals(Upgrade other)
    {
        return other != null && Type == other.Type;
    }

    public override bool Equals(object obj)
    {
        return Equals(obj as Upgrade);
    }

    public override int GetHashCode()
    {
        return Type.GetHashCode();
    }
}
