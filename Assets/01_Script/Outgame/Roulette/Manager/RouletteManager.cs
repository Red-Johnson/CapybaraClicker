using System;
using UnityEngine;
using UnityEngine.SceneManagement;

// 룰렛 기록을 들고 돌리기와 당첨 지움을 처리하며 변화를 알리는 룰렛 매니저. 재화 지급은 하지 않는다.
public class RouletteManager : SingletonBehaviour<RouletteManager>
{
    [SerializeField] private RouletteRewardTableSO _rewardTable;

    private Roulette _roulette;
    private IDateProvider _dateProvider;
    private IRouletteRepository _repository;

    // 돌리기, 당첨 지움, 새 날 초기화로 기록이 바뀔 때와 앱에 돌아올 때 구독자에게 알린다. 매니저는 누가 듣는지 모른다.
    public event Action OnRouletteChanged;

    // 하루에 돌릴 수 있는 횟수
    public int DailySpinLimit => _rewardTable.DailySpinLimit;

    // 룰렛 칸 수
    public int SlotCount => RouletteRewardTableSO.SlotCount;

    // 남은 돌리기 횟수
    public int RemainingCount => _roulette.RemainingCount;

    // 지금 돌릴 수 있는지
    public bool CanSpin => _roulette.CanSpin;

    // 오늘 기준으로 돌릴 수 있는지. 새 날이면 팝업을 열 때 채워지므로 참이다. 읽기만 하고 기록은 바꾸지 않는다.
    public bool CanSpinToday => _roulette.CanSpinOn(Today);

    // 지금 시각의 날짜 번호 (한국 시간 오전 5시 기준, 출석의 계산을 그대로 쓴다)
    private long Today => Attendance.GetDayNumber(_dateProvider.UtcNow);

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

        // 3단계: 보상 표가 연결돼 있는지 확인하고, 6칸과 각 칸의 값이 맞는지 표에 검사시킨다.
        if (_rewardTable == null)
        {
            throw new InvalidOperationException("RouletteRewardTableSO가 연결되지 않았습니다.");
        }

        _rewardTable.Validate();

        // 4단계: 날짜 공급자와 로그인한 이메일의 저장소를 만든다.
        _dateProvider = new DeviceDateProvider();
        _repository = new PlayerPrefsRouletteRepository(email);

        // 5단계: 저장된 기록을 불러온다. 범위를 벗어난 값은 맞춰서 쓴다.
        _repository.Load(out int savedCount, out long savedResetDay, out int savedPendingSlot);
        int pendingSlot = savedPendingSlot >= 0 && savedPendingSlot < SlotCount ? savedPendingSlot : Roulette.NoPendingSlot;
        _roulette = new Roulette(
            Mathf.Clamp(savedCount, 0, DailySpinLimit),
            pendingSlot,
            Math.Max(savedResetDay, Roulette.NeverResetDay));
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        // 앱에 돌아올 때마다 날짜가 바뀌었을 수 있으므로 알린다. 로그인하지 않아 기록이 없으면 알리지 않는다.
        if (hasFocus && _roulette != null)
        {
            OnRouletteChanged?.Invoke();
        }
    }

    // 지금 기록을 저장소에 한 번에 저장한다.
    private void Save()
    {
        _repository.Save(_roulette.RemainingCount, _roulette.ResetDay, _roulette.PendingSlot);
    }

    // 새 날이면 남은 횟수를 하루 횟수로 채운다. 바뀌었을 때만 알린다. 팝업을 열 때만 부른다.
    public bool ResetIfNewDay()
    {
        // 1단계: 오늘 날짜 번호로 초기화를 시도한다. 새 날이 아니면 아무것도 하지 않는다.
        if (!_roulette.TryReset(Today, DailySpinLimit))
        {
            return false;
        }

        // 2단계: 바뀐 기록을 저장한다.
        Save();

        // 3단계: 변화를 알린다.
        OnRouletteChanged?.Invoke();
        return true;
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

    // 가중치로 당첨 칸을 뽑아 돌린다. 돌릴 수 없으면 실패한다. 재화 지급은 멈춘 뒤 호출한 쪽이 한다.
    public bool TrySpin(out int slot)
    {
        // 1단계: 돌릴 수 없으면 뽑지 않고 실패를 돌려준다.
        if (!_roulette.CanSpin)
        {
            slot = Roulette.NoPendingSlot;
            return false;
        }

        // 2단계: 난수를 한 번 읽어 가중치 표에서 당첨 칸을 뽑는다.
        slot = _rewardTable.PickSlot(UnityEngine.Random.value);

        // 3단계: 기록에 횟수 차감과 당첨 칸을 남긴다.
        _roulette.TrySpin(slot);

        // 4단계: 차감과 당첨 칸을 한 번의 저장으로 남긴다. (도는 중에 꺼져도 횟수와 당첨이 어긋나지 않게)
        Save();

        // 5단계: 변화를 알린다.
        OnRouletteChanged?.Invoke();
        return true;
    }

    // 지급 전 당첨을 지우고 그 칸의 보상을 돌려준다. 당첨이 없으면 실패한다. 재화 지급은 호출한 쪽이 한다.
    public bool TryClaimPending(out Currency reward)
    {
        // 1단계: 지급 전 당첨을 지운다. 없으면 실패를 돌려준다.
        if (!_roulette.TryClaimPending(out int slot))
        {
            reward = default;
            return false;
        }

        // 2단계: 당첨을 지운 기록을 먼저 저장한다. 지급은 호출한 쪽이 이 뒤에 하므로 같은 당첨이 두 번 지급되지 않는다.
        Save();

        // 3단계: 당첨 칸의 보상을 정한다.
        reward = GetReward(slot);

        // 4단계: 변화를 알린다.
        OnRouletteChanged?.Invoke();
        return true;
    }
}
