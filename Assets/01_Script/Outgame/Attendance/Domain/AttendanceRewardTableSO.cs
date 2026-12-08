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
}
