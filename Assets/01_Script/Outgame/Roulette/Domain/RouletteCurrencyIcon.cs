using System;
using UnityEngine;

// 재화 종류 하나에 대응하는 룰렛 칸 아이콘을 Inspector로 받는 기획 값
[Serializable]
public class RouletteCurrencyIcon
{
    [SerializeField] private CurrencyType _currencyType;
    [SerializeField] private Sprite _sprite;

    // 아이콘이 가리키는 재화 종류
    public CurrencyType Type => _currencyType;

    // 칸에 그릴 스프라이트
    public Sprite Sprite => _sprite;
}
