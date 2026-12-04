using System;
using UnityEngine;

// 업그레이드 한 줄의 기획 값. Inspector에서 넣고 코드에서는 읽기만 한다.
[Serializable]
public class UpgradeSpec
{
    [SerializeField] private UpgradeType _type;
    [SerializeField] private string _name;
    [SerializeField] private string _descriptionFormat;
    [SerializeField] private CurrencyType _costCurrencyType;
    [SerializeField] private double _baseCost;
    [SerializeField] private double _costGrowthRate;
    [SerializeField] private double _effectPerLevel;
    [SerializeField] private int _maxLevel;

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
}
