using System;
using UnityEngine;

public class GameManager : SingletonBehaviour<GameManager>
{
    [SerializeField] private double _clickPower = 1f;
    [SerializeField] private double _autoPower = 1f;

    private double _gold;
    private double _gem;

    public double Gold => _gold;
    public double Gem => _gem;
    public double ClickPower => _clickPower;
    public double AutoPower => _autoPower;

    // 골드를 늘린다.
    public void AddGold(double amount)
    {
        _gold += amount;

        Debug.Log($"Gold: {_gold}");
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
        return true;
    }

    // 젬을 늘린다.
    public void AddGem(double amount)
    {
        _gem += amount;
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
        return true;
    }
}
