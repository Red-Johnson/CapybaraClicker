using System;
using System.Collections.Generic;
using UnityEngine;

// 하루 횟수와 룰렛 6칸의 보상·가중치, 재화 종류별 아이콘을 들고 있는 기획 값 테이블. Create 메뉴에서 에셋을 만든다.
[CreateAssetMenu(fileName = "RouletteRewardTable", menuName = "Capybara/Roulette Reward Table")]
public class RouletteRewardTableSO : ScriptableObject
{
    // 룰렛 칸 수. 프리팹의 휠이 6칸이라 칸 수를 바꾸려면 프리팹도 함께 고친다.
    public const int SlotCount = 6;

    [SerializeField] private int _dailySpinLimit = 3;

    // 순서대로 프리팹의 Amount0, Amount1, ... Amount5 칸 보상이다.
    [SerializeField] private List<RouletteReward> _rewards = new List<RouletteReward>();
    [SerializeField] private List<RouletteCurrencyIcon> _icons = new List<RouletteCurrencyIcon>();

    // 하루에 돌릴 수 있는 횟수
    public int DailySpinLimit => _dailySpinLimit;

    // 칸별 보상 목록 (읽기 전용)
    public IReadOnlyList<RouletteReward> Rewards => _rewards;

    // 재화 종류의 아이콘을 돌려준다. 없으면 null이다.
    public Sprite GetIcon(CurrencyType type)
    {
        // 1단계: 아이콘 목록에서 같은 종류의 항목을 찾아 스프라이트를 돌려준다.
        foreach (RouletteCurrencyIcon icon in _icons)
        {
            if (icon != null && icon.Type == type)
            {
                return icon.Sprite;
            }
        }

        // 2단계: 항목이 없으면 null이다.
        return null;
    }

    // 0 이상 1 미만의 값으로 가중치에 따라 칸(0~5)을 뽑는다. 난수는 호출한 쪽이 넘긴다. 검사를 통과한 표여야 한다.
    public int PickSlot(double roll)
    {
        // 1단계: 가중치 합을 구하고, 값을 합에 곱해 누적 가중치와 견줄 위치로 바꾼다.
        double total = 0;
        foreach (RouletteReward reward in _rewards)
        {
            total += reward.Weight;
        }

        double target = roll * total;

        // 2단계: 가중치를 누적해 위치가 처음으로 누적보다 작아지는 칸을 고른다. 가중치 0인 칸은 건너뛴다.
        double cumulative = 0;
        int lastPositive = -1;
        for (int i = 0; i < _rewards.Count; i++)
        {
            double weight = _rewards[i].Weight;
            if (weight <= 0)
            {
                continue;
            }

            cumulative += weight;
            lastPositive = i;
            if (target < cumulative)
            {
                return i;
            }
        }

        // 3단계: 값이 1 이상이면 마지막으로 가중치가 0보다 큰 칸을 돌려준다.
        return lastPositive;
    }

    // 표가 규칙에 맞는지 검사한다. 틀리면 InvalidOperationException을 던진다.
    public void Validate()
    {
        // 1단계: 하루 횟수가 1 이상인지 확인한다.
        if (_dailySpinLimit < 1)
        {
            throw new InvalidOperationException($"룰렛 하루 횟수는 1 이상이어야 합니다: {_dailySpinLimit}");
        }

        // 2단계: 보상이 6칸이 아니면 칸 수를 적어 예외를 던진다.
        if (_rewards == null || _rewards.Count != SlotCount)
        {
            int count = _rewards == null ? 0 : _rewards.Count;
            throw new InvalidOperationException($"룰렛 보상은 {SlotCount}칸이어야 합니다: {count}칸");
        }

        // 3단계: 칸마다 보상, 금액, 가중치, 아이콘이 유효한지 확인하며 가중치 합을 모은다.
        double weightSum = 0;
        for (int i = 0; i < _rewards.Count; i++)
        {
            weightSum += ValidateSlot(i);
        }

        // 4단계: 가중치 합이 0이면 어느 칸도 뽑을 수 없으므로 막는다.
        if (weightSum <= 0)
        {
            throw new InvalidOperationException("룰렛 가중치의 합은 0보다 커야 합니다.");
        }
    }

    // 칸 하나를 검사하고 그 칸의 가중치를 돌려준다. 틀리면 몇 번째 칸인지 적어 예외를 던진다.
    private double ValidateSlot(int index)
    {
        // 1단계: 비어 있는 칸은 막는다.
        int slotNumber = index + 1;
        RouletteReward reward = _rewards[index];
        if (reward == null)
        {
            throw new InvalidOperationException($"{slotNumber}번 칸 보상이 비어 있습니다.");
        }

        // 2단계: Currency로 만들어지는지 확인한다. 못 만들면 원래 예외를 담아 다시 던진다.
        Currency currency;
        try
        {
            currency = reward.ToCurrency();
        }
        catch (ArgumentOutOfRangeException exception)
        {
            throw new InvalidOperationException($"{slotNumber}번 칸 보상이 유효하지 않습니다.", exception);
        }

        // 3단계: Currency는 0을 허용하지만 룰렛 보상은 0보다 커야 한다.
        if (currency.IsZero)
        {
            throw new InvalidOperationException($"{slotNumber}번 칸 보상 금액은 0보다 커야 합니다.");
        }

        // 4단계: 가중치가 유한하고 0 이상인지 확인한다.
        double weight = reward.Weight;
        if (double.IsNaN(weight) || double.IsInfinity(weight) || weight < 0)
        {
            throw new InvalidOperationException($"{slotNumber}번 칸 가중치가 유효하지 않습니다: {weight}");
        }

        // 5단계: 쓰는 재화 종류의 아이콘이 있는지 확인한다.
        if (GetIcon(currency.Type) == null)
        {
            throw new InvalidOperationException($"{slotNumber}번 칸 보상 종류({currency.Type})의 아이콘이 없습니다.");
        }

        return weight;
    }
}
