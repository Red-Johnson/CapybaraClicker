using System;
using UnityEngine;

// 출석 칸 하나의 보상(재화 종류와 금액)을 Inspector로 받아 Currency로 바꿔 주는 기획 값
[Serializable]
public class AttendanceReward
{
    [SerializeField] private CurrencyType _currencyType;
    [SerializeField] private double _amount;

    public CurrencyType CurrencyType => _currencyType;
    public double Amount => _amount;

    // 기획 값을 Currency로 만든다. 잘못된 값이면 Currency가 예외를 던진다.
    public Currency ToCurrency()
    {
        return new Currency(_currencyType, _amount);
    }
}
