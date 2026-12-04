using System;

// 재화 종류와 금액을 한 값으로 묶은 불변 값 객체. 종류와 금액이 모두 같으면 같은 값이다.
public readonly struct Currency : IEquatable<Currency>
{
    private readonly CurrencyType _type;
    private readonly double _amount;

    public CurrencyType Type => _type;
    public double Amount => _amount;
    public bool IsZero => _amount == 0;

    // 종류와 금액을 받아 만든다. 잘못된 값이면 예외를 던진다.
    public Currency(CurrencyType type, double amount)
    {
        // 1단계: 정의되지 않은 종류와 Count는 막는다.
        if (!Enum.IsDefined(typeof(CurrencyType), type) || type == CurrencyType.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(type), type, "유효한 재화 종류가 아닙니다.");
        }

        // 2단계: NaN, 무한대, 음수 금액은 막는다.
        if (double.IsNaN(amount) || double.IsInfinity(amount) || amount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), amount, "금액은 0 이상의 유한한 수여야 합니다.");
        }

        // 3단계: -0을 0으로 맞춰 저장한다.
        _type = type;
        _amount = amount + 0.0;
    }

    // 같은 종류끼리 더한다.
    public static Currency operator +(Currency left, Currency right)
    {
        // 1단계: 종류가 같은지 확인한다.
        EnsureSameType(left, right);

        // 2단계: 금액을 더한 새 값을 만든다.
        return new Currency(left._type, left._amount + right._amount);
    }

    // 같은 종류끼리 뺀다. 결과가 음수면 0에서 멈춘다.
    public static Currency operator -(Currency left, Currency right)
    {
        // 1단계: 종류가 같은지 확인한다.
        EnsureSameType(left, right);

        // 2단계: 뺀 결과가 음수가 되지 않게 0에서 멈춘다.
        return new Currency(left._type, Math.Max(0, left._amount - right._amount));
    }

    // 금액에 배율을 곱한 새 값을 만든다. 배율이 음수나 NaN이면 만들 때 예외가 난다.
    public Currency Multiply(double multiplier)
    {
        return new Currency(_type, _amount * multiplier);
    }

    // 같은 종류끼리 크기를 비교한다.
    public static bool operator >(Currency left, Currency right)
    {
        EnsureSameType(left, right);
        return left._amount > right._amount;
    }

    public static bool operator <(Currency left, Currency right)
    {
        EnsureSameType(left, right);
        return left._amount < right._amount;
    }

    public static bool operator >=(Currency left, Currency right)
    {
        EnsureSameType(left, right);
        return left._amount >= right._amount;
    }

    public static bool operator <=(Currency left, Currency right)
    {
        EnsureSameType(left, right);
        return left._amount <= right._amount;
    }

    // 종류와 금액이 모두 같으면 같은 값이다.
    public static bool operator ==(Currency left, Currency right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(Currency left, Currency right)
    {
        return !left.Equals(right);
    }

    public bool Equals(Currency other)
    {
        return _type == other._type && _amount == other._amount;
    }

    public override bool Equals(object obj)
    {
        return obj is Currency other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(_type, _amount);
    }

    // 화면에 적는 글자. 1.50K처럼 줄여 적는 형식 하나만 쓴다.
    public string ToFormattedString()
    {
        return _amount.ToFormattedString();
    }

    public override string ToString()
    {
        return ToFormattedString();
    }

    // 종류가 다르면 InvalidOperationException을 던진다.
    private static void EnsureSameType(Currency left, Currency right)
    {
        if (left._type != right._type)
        {
            throw new InvalidOperationException($"재화 종류가 다릅니다: {left._type}, {right._type}");
        }
    }
}
