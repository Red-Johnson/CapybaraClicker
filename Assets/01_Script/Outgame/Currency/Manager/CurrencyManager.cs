using System;

// 종류별 재화 잔액을 배열 하나로 들고 있는 재화 매니저
public class CurrencyManager : SingletonBehaviour<CurrencyManager>
{
    private readonly double[] _balances = new double[(int)CurrencyType.Count];

    // 재화가 바뀔 때 바뀐 종류를 구독자에게 알린다. 매니저는 누가 듣는지 모른다.
    public event Action<CurrencyType> OnCurrencyChanged;

    // 종류의 잔액을 읽는다.
    public double Get(CurrencyType type)
    {
        return _balances[(int)type];
    }

    // 종류의 재화를 늘린다.
    public void Add(CurrencyType type, double amount)
    {
        // 1단계: 잔액을 더한다.
        _balances[(int)type] += amount;

        // 2단계: 변화를 알린다.
        OnCurrencyChanged?.Invoke(type);
    }

    // 종류의 재화를 쓴다. 부족하면 실패한다.
    public bool TrySpend(CurrencyType type, double amount)
    {
        // 1단계: 잔액이 모자라면 실패를 돌려준다.
        if (_balances[(int)type] < amount)
        {
            return false;
        }

        // 2단계: 잔액을 차감한다.
        _balances[(int)type] -= amount;

        // 3단계: 변화를 알린다.
        OnCurrencyChanged?.Invoke(type);
        return true;
    }
}
