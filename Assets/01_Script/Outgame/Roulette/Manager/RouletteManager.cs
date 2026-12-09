using System;
using UnityEngine;
using UnityEngine.SceneManagement;

// 룰렛 보상 표를 들고 칸별 보상과 아이콘을 알려 주는 룰렛 매니저. 재화 지급은 하지 않는다.
public class RouletteManager : SingletonBehaviour<RouletteManager>
{
    [SerializeField] private RouletteRewardTableSO _rewardTable;

    // 하루에 돌릴 수 있는 횟수
    public int DailySpinLimit => _rewardTable.DailySpinLimit;

    // 룰렛 칸 수
    public int SlotCount => RouletteRewardTableSO.SlotCount;

    protected override void Awake()
    {
        // 1단계: 싱글톤 등록을 먼저 한다. 중복 인스턴스면 여기서 멈춘다.
        base.Awake();
        if (Instance != this)
        {
            return;
        }

        // 2단계: 로그인한 이메일이 없으면(GameScene을 바로 플레이한 경우) 경고를 남기고 LoginScene을 연다.
        string email = AccountManager.Instance != null ? AccountManager.Instance.Email : null;
        if (email == null)
        {
            Debug.LogWarning("로그인한 이메일이 없어 LoginScene을 엽니다.");
            SceneManager.LoadScene("LoginScene");
            return;
        }

        // 3단계: 보상 표가 연결돼 있는지 확인하고, 6칸과 각 칸의 값이 맞는지 표에 검사시킨다.
        if (_rewardTable == null)
        {
            throw new InvalidOperationException("RouletteRewardTableSO가 연결되지 않았습니다.");
        }

        _rewardTable.Validate();
    }

    // 칸(0~5)의 보상을 읽는다.
    public Currency GetReward(int slot)
    {
        return _rewardTable.Rewards[slot].ToCurrency();
    }

    // 재화 종류의 칸 아이콘을 읽는다.
    public Sprite GetIcon(CurrencyType type)
    {
        return _rewardTable.GetIcon(type);
    }
}
