using System;
using UnityEngine;

// 룰렛 칸 하나의 보상(재화 종류, 금액)과 뽑힐 가중치를 Inspector로 받는 기획 값
[Serializable]
public class RouletteReward
{
    [SerializeField] private CurrencyType _currencyType;
    [SerializeField] private double _amount;
    [SerializeField] private double _weight = 1;

    // 뽑힐 가중치. 확률은 가중치를 가중치 합으로 나눈 값이다.
    public double Weight => _weight;

    // 기획 값을 Currency로 만든다. 잘못된 값이면 Currency가 예외를 던진다.
    public Currency ToCurrency()
    {
        return new Currency(_currencyType, _amount);
    }
}
