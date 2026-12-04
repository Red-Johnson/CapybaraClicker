using System;

// 골드와 젬 잔액을 들고 있는 재화 매니저
public class CurrencyManager : SingletonBehaviour<CurrencyManager>
{
    private double _gold;
    private double _gem;

    public double Gold => _gold;
    public double Gem => _gem;

    // 골드나 젬이 바뀔 때 구독자에게 알린다. 매니저는 누가 듣는지 모른다.
    public event Action OnCurrencyChanged;

    // 골드를 늘린다.
    public void AddGold(double amount)
    {
        // 1단계: 골드를 더한다.
        _gold += amount;

        // 2단계: 변화를 알린다.
        OnCurrencyChanged?.Invoke();
    }

    // 골드를 쓴다. 부족하면 실패한다.
    public bool TrySpendGold(double amount)
    {
        // 1단계: 잔액이 모자라면 실패를 돌려준다.
        if (_gold < amount)
        {
            return false;
        }

        // 2단계: 골드를 차감한다.
        _gold -= amount;

        // 3단계: 변화를 알린다.
        OnCurrencyChanged?.Invoke();
        return true;
    }

    // 젬을 늘린다.
    public void AddGem(double amount)
    {
        // 1단계: 젬을 더한다.
        _gem += amount;

        // 2단계: 변화를 알린다.
        OnCurrencyChanged?.Invoke();
    }

    // 젬을 쓴다. 부족하면 실패한다.
    public bool TrySpendGem(double amount)
    {
        // 1단계: 잔액이 모자라면 실패를 돌려준다.
        if (_gem < amount)
        {
            return false;
        }

        // 2단계: 젬을 차감한다.
        _gem -= amount;

        // 3단계: 변화를 알린다.
        OnCurrencyChanged?.Invoke();
        return true;
    }
}
