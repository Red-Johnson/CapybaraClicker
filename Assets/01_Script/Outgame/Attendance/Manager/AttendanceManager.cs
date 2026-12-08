using System;
using UnityEngine;
using UnityEngine.SceneManagement;

// 출석 기록을 들고 저장소에 저장하며, 수령과 변화를 알리는 출석 매니저. 보상 지급(재화 추가)은 하지 않는다.
public class AttendanceManager : SingletonBehaviour<AttendanceManager>
{
    [SerializeField] private AttendanceRewardTableSO _rewardTable;

    private Attendance _attendance;
    private IAttendanceRepository _repository;
    private ITimeProvider _timeProvider;

    // 출석을 받아 기록이 바뀔 때 구독자에게 알린다. 매니저는 누가 듣는지 모른다.
    public event Action OnAttendanceChanged;

    // 지금 시각의 날짜 번호 (한국 시간 오전 5시 기준)
    private long Today => Attendance.GetDayNumber(_timeProvider.UtcNow);

    // 오늘 보상을 받을 수 있는지
    public bool CanClaim => _attendance.CanClaim(Today);

    // 지금 받을 보상의 일차 (1~7)
    public int ClaimableDay => _attendance.GetClaimableDay();

    // 화면에 "받음"으로 그릴 칸 수 (0~7)
    public int DisplayedClaimedCount => _attendance.GetDisplayedClaimedCount(Today);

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

        // 3단계: 보상 테이블이 연결돼 있고 7칸이 모두 있는지 확인한다.
        if (_rewardTable == null)
        {
            throw new InvalidOperationException("AttendanceRewardTableSO가 연결되지 않았습니다.");
        }

        if (_rewardTable.Rewards.Count != Attendance.CycleLength)
        {
            throw new InvalidOperationException($"출석 보상은 {Attendance.CycleLength}칸이어야 합니다: {_rewardTable.Rewards.Count}칸");
        }

        // 4단계: 시간 공급자와 로그인한 이메일의 저장소를 만든다.
        _timeProvider = new SystemTimeProvider();
        _repository = new PlayerPrefsAttendanceRepository(email);

        // 5단계: 저장된 기록을 불러온다. 범위를 벗어난 값은 맞춰서 쓴다.
        _repository.Load(out int savedCount, out long savedLastClaimDay);
        _attendance = new Attendance(
            Mathf.Clamp(savedCount, 0, Attendance.CycleLength),
            Math.Max(savedLastClaimDay, Attendance.NeverClaimedDay));
    }

    // 일차(1~7)의 보상을 읽는다.
    public Currency GetReward(int day)
    {
        return _rewardTable.Rewards[day - 1].ToCurrency();
    }

    // 오늘 보상을 받는다. 이미 받았으면 실패한다. 재화 지급은 호출한 쪽이 한다.
    public bool TryClaim(out Currency reward)
    {
        // 1단계: 출석 기록에 오늘 수령을 남긴다. 받을 수 없으면 실패를 돌려준다.
        if (!_attendance.TryClaim(Today, out int claimedDay))
        {
            reward = default;
            return false;
        }

        // 2단계: 기록을 먼저 저장한다. (중간에 꺼져도 보상이 중복 지급되지 않게)
        _repository.Save(_attendance.ClaimedCount, _attendance.LastClaimDay);

        // 3단계: 받은 일차의 보상을 정한다.
        reward = GetReward(claimedDay);

        // 4단계: 변화를 알린다.
        OnAttendanceChanged?.Invoke();
        return true;
    }
}
