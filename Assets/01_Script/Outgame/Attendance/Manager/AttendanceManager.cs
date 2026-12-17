using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;

// 출석 기록을 들고 저장소에 저장하며, 수령과 변화를 알리는 출석 매니저. 보상 지급(재화 추가)은 하지 않는다.
public class AttendanceManager : SingletonBehaviour<AttendanceManager>
{
    // 서버가 출석 보상표를 JSON으로 내려주는 주소
    [SerializeField] private string _rewardTableUrl = "http://127.0.0.1:8000/tables/attendance_reward";

    private AttendanceRewardTable _rewardTable;
    private Attendance _attendance;
    private IAttendanceRepository _repository;
    private ITimeProvider _timeProvider;

    // 출석을 받아 기록이 바뀔 때 구독자에게 알린다. 매니저는 누가 듣는지 모른다.
    public event Action OnAttendanceChanged;

    // 서버에서 받은 보상표가 준비되면 알린다. 받기 전에는 보상을 알 수 없다.
    public event Action OnRewardTableLoaded;

    // 보상표를 서버에서 받아 적용했는지
    public bool IsRewardTableLoaded => _rewardTable != null;

    // 지금 시각의 날짜 번호 (한국 시간 오전 5시 기준)
    private long Today => Attendance.GetDayNumber(_timeProvider.UtcNow);

    // 오늘 보상을 받을 수 있는지. 보상표를 받기 전에는 받을 수 없다.
    public bool CanClaim => IsRewardTableLoaded && _attendance.CanClaim(Today);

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

        // 2단계: 로그인하지 않았으면(GameScene을 바로 플레이한 경우) 경고를 남기고 LoginScene을 연다.
        if (AccountManager.Instance == null || !AccountManager.Instance.IsLoggedIn)
        {
            Debug.LogWarning("로그인이 필요해 LoginScene을 엽니다.");
            SceneManager.LoadScene("LoginScene");
            return;
        }

        // 기기에 계정별로 저장하므로 로그인한 이메일을 쓴다.
        string email = AccountManager.Instance.Email;

        // 3단계: 시간 공급자와 로그인한 이메일의 저장소를 만든다.
        _timeProvider = new SystemTimeProvider();
        _repository = new PlayerPrefsAttendanceRepository(email);

        // 4단계: 저장된 기록을 불러온다. 범위를 벗어난 값은 맞춰서 쓴다.
        _repository.Load(out int savedCount, out long savedLastClaimDay);
        _attendance = new Attendance(
            Mathf.Clamp(savedCount, 0, Attendance.CycleLength),
            Math.Max(savedLastClaimDay, Attendance.NeverClaimedDay));

        // 5단계: 보상표를 서버에서 받아 온다. 끝나면 OnRewardTableLoaded로 알린다.
        LoadRewardTableAsync().Forget();
    }

    // 서버에서 출석 보상표를 받아 검사한 뒤 적용한다. 실패하면 오류를 남기고 보상표 없이 둔다.
    private async UniTaskVoid LoadRewardTableAsync()
    {
        // 1단계: 매니저가 사라지면 요청도 멈추도록 취소 토큰을 만든다.
        CancellationToken token = this.GetCancellationTokenOnDestroy();
        using UnityWebRequest request = UnityWebRequest.Get(_rewardTableUrl);

        // 2단계: 서버에 요청한다. 연결이나 응답이 실패하면 오류를 남기고 멈춘다.
        try
        {
            await request.SendWebRequest().WithCancellation(token);
        }
        catch (UnityWebRequestException exception)
        {
            Debug.LogError($"출석 보상표를 받지 못했습니다: {exception.Result}, {exception.Error}");
            return;
        }

        // 3단계: 응답 JSON을 DTO로 읽고 검사해 테이블로 만든다. 형식이 틀리면 오류를 남기고 멈춘다.
        try
        {
            AttendanceRewardTableDTO dto = JsonUtility.FromJson<AttendanceRewardTableDTO>(request.downloadHandler.text);
            _rewardTable = AttendanceRewardTable.FromDto(dto);
        }
        catch (Exception exception) when (exception is ArgumentException || exception is InvalidOperationException)
        {
            Debug.LogError($"출석 보상표가 올바르지 않습니다: {exception.Message}");
            return;
        }

        // 4단계: 보상표가 준비됐음을 알린다.
        OnRewardTableLoaded?.Invoke();
    }

    // 일차(1~7)의 보상을 읽는다. 보상표를 받기 전에는 부르지 않는다.
    public Currency GetReward(int day)
    {
        return _rewardTable.Get(day);
    }

    // 오늘 보상을 받는다. 이미 받았으면 실패한다. 재화 지급은 호출한 쪽이 한다.
    public bool TryClaim(out Currency reward)
    {
        // 1단계: 보상표를 받기 전이거나 오늘 수령을 남길 수 없으면 실패를 돌려준다.
        if (!IsRewardTableLoaded || !_attendance.TryClaim(Today, out int claimedDay))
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
