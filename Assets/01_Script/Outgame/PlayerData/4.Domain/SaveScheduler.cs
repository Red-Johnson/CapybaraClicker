using System;

// 언제 서버에 저장할지 정하는 클래스. 시간은 바깥에서 숫자(초)로 받아서 Unity 없이도 확인할 수 있다.
public class SaveScheduler
{
    // 마지막 변경으로부터 이만큼 지나면 저장한다.
    public const double DebounceSeconds = 3;

    // 변경이 계속돼도 처음 변경으로부터 이만큼 지나면 저장한다.
    public const double MaxWaitSeconds = 10;

    // 일반 저장이 실패했을 때 첫 재시도 대기 시간과 상한
    private const double RetryBaseSeconds = 3;
    private const double RetryMaxSeconds = 30;

    // 급한 저장(젬)이 실패했을 때 첫 재시도 대기 시간과 상한
    private const double UrgentRetryBaseSeconds = 1;
    private const double UrgentRetryMaxSeconds = 8;

    private bool _isDirty;
    private bool _isSaving;
    private bool _isUrgent;
    private bool _inFlightUrgent;
    private double _dirtySince;
    private double _lastChange;
    private double _inFlightSince;
    private double _retryAt;

    // 아직 서버에 보내지 못한 변경이 있으면 true다.
    public bool IsDirty => _isDirty;

    // 서버의 응답을 기다리는 중이면 true다.
    public bool IsSaving => _isSaving;

    // 연달아 실패한 횟수. 저장이 성공하면 0이 된다.
    public int FailureCount { get; private set; }

    // 값이 바뀌었다고 알린다. urgent가 true면(젬 같은 값) 기다리지 않고 바로 저장한다.
    public void MarkDirty(double now, bool urgent)
    {
        // 1단계: 처음 바뀐 순간을 적어 둔다. 최대 대기 시간을 이 순간부터 센다.
        if (!_isDirty)
        {
            _isDirty = true;
            _dirtySince = now;
        }

        // 2단계: 마지막으로 바뀐 순간을 갱신한다. 3초 기다림을 이 순간부터 센다.
        _lastChange = now;

        // 3단계: 급한 변경이면 바로 저장하게 하고, 실패로 기다리는 중이어도 기다리지 않는다.
        if (urgent)
        {
            _isUrgent = true;
            _retryAt = 0;
        }
    }

    // 앱을 닫거나 멈출 때처럼 지금 바로 저장해야 할 때 부른다. 바뀐 것이 있을 때만 통한다.
    public void RequestFlush()
    {
        // 바뀐 것이 있으면 기다림도, 실패 뒤 대기 시간도 건너뛴다.
        if (_isDirty)
        {
            _isUrgent = true;
            _retryAt = 0;
        }
    }

    // 지금 저장을 시작해도 되는지 답한다.
    public bool ShouldSave(double now)
    {
        // 1단계: 바뀐 것이 없거나 이미 보내는 중이면 보내지 않는다.
        if (!_isDirty || _isSaving)
        {
            return false;
        }

        // 2단계: 실패 뒤 기다리는 중이면 보내지 않는다.
        if (now < _retryAt)
        {
            return false;
        }

        // 3단계: 급하면 바로, 아니면 마지막 변경 3초 뒤나 처음 변경 10초 뒤에 보낸다.
        if (_isUrgent)
        {
            return true;
        }

        return now - _lastChange >= DebounceSeconds || now - _dirtySince >= MaxWaitSeconds;
    }

    // 저장을 시작한다. 이 순간까지의 변경을 보내는 것으로 본다.
    public void BeginSave()
    {
        // 1단계: 보낼 것이 없거나 이미 보내는 중이면 예외를 낸다.
        if (!_isDirty || _isSaving)
        {
            throw new InvalidOperationException("저장할 변경이 없거나 이미 저장하는 중입니다.");
        }

        // 2단계: 보내는 동안 생기는 변경과 구분하도록 지금의 변경 상태를 옮겨 적는다.
        _isSaving = true;
        _isDirty = false;
        _inFlightSince = _dirtySince;
        _inFlightUrgent = _isUrgent;
        _isUrgent = false;
    }

    // 저장이 끝났다고 알린다. 실패하면 변경을 다시 들고 기다렸다가 재시도한다.
    public void EndSave(bool success, double now)
    {
        _isSaving = false;

        // 1단계: 성공하면 실패 횟수를 지운다. 보내는 중에 생긴 변경은 그대로 남는다.
        if (success)
        {
            FailureCount = 0;
            _retryAt = 0;
            return;
        }

        // 2단계: 실패하면 보내려던 변경을 되살리고, 가장 오래된 변경 순간을 지킨다.
        FailureCount++;
        _dirtySince = _isDirty ? Math.Min(_dirtySince, _inFlightSince) : _inFlightSince;
        _isDirty = true;
        _isUrgent |= _inFlightUrgent;

        // 3단계: 실패 횟수만큼 늘린 대기 시간 뒤에 다시 보낸다.
        _retryAt = now + GetRetryDelaySeconds(FailureCount, _isUrgent);
    }

    // 로그아웃처럼 처음부터 다시 시작할 때 모든 상태를 비운다.
    public void Reset()
    {
        _isDirty = false;
        _isSaving = false;
        _isUrgent = false;
        _inFlightUrgent = false;
        _dirtySince = 0;
        _lastChange = 0;
        _inFlightSince = 0;
        _retryAt = 0;
        FailureCount = 0;
    }

    // 연달아 실패한 횟수에 따른 재시도 대기 시간(초)을 구한다. 횟수마다 두 배로 늘고 상한에서 멈춘다.
    public static double GetRetryDelaySeconds(int failureCount, bool urgent)
    {
        // 1단계: 실패한 적이 없으면 재시도 시간도 없다.
        if (failureCount < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(failureCount));
        }

        // 2단계: 급한 저장은 짧게, 일반 저장은 길게 잡는다.
        double baseSeconds = urgent ? UrgentRetryBaseSeconds : RetryBaseSeconds;
        double maxSeconds = urgent ? UrgentRetryMaxSeconds : RetryMaxSeconds;

        // 3단계: 두 배씩 늘리되 상한을 넘기지 않는다. 지수가 너무 커지지 않게 먼저 자른다.
        int exponent = Math.Min(failureCount - 1, 10);
        return Math.Min(baseSeconds * Math.Pow(2, exponent), maxSeconds);
    }
}
