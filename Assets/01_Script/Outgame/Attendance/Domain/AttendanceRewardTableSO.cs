using System;
using System.Collections.Generic;
using UnityEngine;

// 1~7일차 출석 보상 목록을 들고 있는 기획 값 테이블. Create 메뉴에서 에셋을 만든다.
[CreateAssetMenu(fileName = "AttendanceRewardTable", menuName = "Capybara/Attendance Reward Table")]
public class AttendanceRewardTableSO : ScriptableObject
{
    // 순서대로 1일차, 2일차, ... 7일차 보상이다.
    [SerializeField] private List<AttendanceReward> _rewards = new List<AttendanceReward>();

    // 보상 목록 (읽기 전용)
    public IReadOnlyList<AttendanceReward> Rewards => _rewards;

    // 보상이 7칸이고 각 칸이 Currency로 만들어지는지 검사한다. 틀리면 InvalidOperationException을 던진다.
    public void Validate()
    {
        // 1단계: 보상이 7칸이 아니면 칸 수를 적어 예외를 던진다.
        if (_rewards.Count != Attendance.CycleLength)
        {
            throw new InvalidOperationException($"출석 보상은 {Attendance.CycleLength}칸이어야 합니다: {_rewards.Count}칸");
        }

        // 2단계: 각 칸이 Currency로 만들어지는지 확인한다. 못 만들면 원래 예외를 담아 다시 던진다.
        for (int i = 0; i < _rewards.Count; i++)
        {
            // 비어 있는 칸은 몇 일차인지 적어 예외를 던진다.
            if (_rewards[i] == null)
            {
                throw new InvalidOperationException($"{i + 1}일차 보상이 비어 있습니다.");
            }

            try
            {
                _rewards[i].ToCurrency();
            }
            catch (ArgumentOutOfRangeException exception)
            {
                throw new InvalidOperationException($"{i + 1}일차 보상이 유효하지 않습니다.", exception);
            }
        }
    }
}
