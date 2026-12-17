using System;
using Cysharp.Threading.Tasks;
using UnityEngine;

// 서버의 진행 데이터를 재시도하며 불러오고, 바뀐 값을 알맞은 때에 모아서 서버에 저장하는 싱글톤 매니저
public class PlayerDataManager : SingletonBehaviour<PlayerDataManager>
{
    // 저장이 이만큼 연달아 실패하면 저장이 밀리고 있다고 알린다.
    private const int DelayedFailureCount = 2;

    // 재시도 대기 시간에 최대 이 비율만큼 무작위로 더한다. 여러 기기가 같은 순간에 몰리지 않게 한다.
    private const float RetryJitterRatio = 0.2f;

    private readonly SaveScheduler _scheduler = new SaveScheduler();

    // 불러오기에 성공한 뒤에만 값이 있다. 이 값이 null이면 저장하지 않는다.
    private ServerPlayerDataRepository _repository;
    private bool _isLoading;
    private bool _isSaveDelayed;

    public ICurrencyRepository CurrencyRepository => _repository;
    public IUpgradeRepository UpgradeRepository => _repository;

    // 저장이 연달아 실패해 밀리고 있으면 true다.
    public bool IsSaveDelayed => _isSaveDelayed;

    // 진행 데이터를 불러오는 데 실패해 다시 시도할 때 알린다. 인자는 몇 번째 재시도인지와 최대 횟수다.
    public event Action<int, int> OnLoadRetrying;

    // 저장이 밀리기 시작하거나 다시 정상이 될 때 알린다. true면 저장이 밀리고 있다.
    public event Action<bool> OnSaveDelayedChanged;

    protected override void Awake()
    {
        base.Awake();
        DontDestroyOnLoad(gameObject);
    }

    private void Update()
    {
        // 불러오기 전에는 저장하지 않는다. 빈 데이터가 서버의 진짜 데이터를 덮어쓰지 않게 한다.
        if (_repository == null)
        {
            return;
        }

        // 저장할 때가 되면 보낸다. 시간은 timeScale에 영향을 받지 않는 시계로 센다.
        if (_scheduler.ShouldSave(Time.unscaledTimeAsDouble))
        {
            SaveAsync().Forget();
        }
    }

    private void OnApplicationPause(bool pause)
    {
        // 모바일에서 앱이 백그라운드로 가면 곧 꺼질 수 있으니 바로 저장한다.
        if (pause)
        {
            Flush();
        }
    }

    private void OnApplicationFocus(bool focus)
    {
        // 창이 포커스를 잃을 때도 바로 저장한다.
        if (!focus)
        {
            Flush();
        }
    }

    private void OnApplicationQuit()
    {
        // 끝나기 전에 마지막으로 보내 본다. 응답을 기다릴 수는 없다.
        Flush();
    }

    public async UniTask LoadAsync()
    {
        // 1단계: 이미 불러오는 중이면 두 번 불러오지 않는다.
        if (_isLoading)
        {
            throw new InvalidOperationException("이미 진행 데이터를 불러오는 중입니다.");
        }

        _isLoading = true;
        try
        {
            // 2단계: 이전 계정의 데이터가 남아 있으면 못 보낸 변경을 한 번 보내고 비운다.
            await ClearAsync();

            // 3단계: 로그인 토큰과 계정 ID를 담은 Supabase 저장소로 불러온다. 연결 문제나 서버 오류면 기다렸다가 최대 횟수까지 다시 시도한다.
            ServerPlayerDataRepository repository = new SupabasePlayerDataRepository(AccountManager.Instance.AccessToken, AccountManager.Instance.UserId);
            for (int retry = 0; ; retry++)
            {
                try
                {
                    await repository.LoadAsync();
                    break;
                }
                catch (InvalidOperationException exception) when (retry < RetryPolicy.MaxRetryCount && IsRetryable(exception))
                {
                    int retryNumber = retry + 1;
                    Debug.LogWarning($"{exception.Message} 다시 시도합니다. ({retryNumber}/{RetryPolicy.MaxRetryCount})");
                    OnLoadRetrying?.Invoke(retryNumber, RetryPolicy.MaxRetryCount);

                    float delay = RetryPolicy.GetDelaySeconds(retryNumber) * (1f + UnityEngine.Random.Range(0f, RetryJitterRatio));
                    await UniTask.Delay(TimeSpan.FromSeconds(delay), ignoreTimeScale: true, cancellationToken: this.GetCancellationTokenOnDestroy());
                }
            }

            // 4단계: 성공하면 저장소를 열고 값이 바뀔 때마다 저장 시점을 정하게 한다.
            repository.OnChanged += OnRepositoryChanged;
            _scheduler.Reset();
            _repository = repository;
        }
        finally
        {
            _isLoading = false;
        }
    }

    // 로그아웃할 때 들고 있던 데이터를 비운다. 못 보낸 변경이 있으면 마지막으로 한 번 보내 본다.
    public void Clear()
    {
        ClearAsync().Forget();
    }

    // 상태 코드를 보고 다시 시도할 만한 실패인지 답한다. 읽을 수 없는 본문처럼 상태 코드가 없는 오류는 다시 시도하지 않는다.
    private static bool IsRetryable(InvalidOperationException exception)
    {
        return exception is ServerRequestException requestException && RetryPolicy.ShouldRetry(requestException.StatusCode);
    }

    // 값이 바뀌었다는 알림을 저장 스케줄러에 넘긴다.
    private void OnRepositoryChanged(bool urgent)
    {
        _scheduler.MarkDirty(Time.unscaledTimeAsDouble, urgent);
    }

    // 바뀐 것이 있으면 기다림 없이 지금 보낸다.
    private void Flush()
    {
        if (_repository == null)
        {
            return;
        }

        _scheduler.RequestFlush();
        if (_scheduler.ShouldSave(Time.unscaledTimeAsDouble))
        {
            SaveAsync().Forget();
        }
    }

    // 지금의 데이터를 서버에 보내고 결과를 스케줄러에 알린다.
    private async UniTask SaveAsync()
    {
        // 1단계: 보내는 동안 저장소가 바뀌어도 알아챌 수 있게 지금 저장소를 들고 시작한다.
        ServerPlayerDataRepository repository = _repository;
        _scheduler.BeginSave();

        // 2단계: 보내고 성공 여부를 받는다. 예외가 나도 저장 중 상태에 갇히지 않게 실패로 본다.
        bool success = false;
        try
        {
            ServerResponse response = await repository.SaveToServerAsync();
            success = response.IsSuccess;
            if (!success)
            {
                Debug.LogWarning($"진행 데이터를 저장하지 못했습니다. ({response.StatusCode})");
            }
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }

        // 3단계: 기다리는 사이 로그아웃했거나 저장소가 바뀌었으면 결과를 반영하지 않는다.
        if (this == null || repository != _repository)
        {
            return;
        }

        // 4단계: 결과를 스케줄러에 알리고, 저장이 밀리는 상태가 바뀌었으면 알린다.
        _scheduler.EndSave(success, Time.unscaledTimeAsDouble);
        SetSaveDelayed(_scheduler.FailureCount >= DelayedFailureCount);
    }

    private async UniTask ClearAsync()
    {
        // 1단계: 비울 데이터가 없으면 끝낸다.
        ServerPlayerDataRepository old = _repository;
        if (old == null)
        {
            return;
        }

        // 2단계: 새 변경이 들어오지 않도록 저장소를 떼고 스케줄러를 비운다.
        bool hadChanges = _scheduler.IsDirty || _scheduler.IsSaving;
        old.OnChanged -= OnRepositoryChanged;
        _repository = null;
        _scheduler.Reset();
        SetSaveDelayed(false);

        // 3단계: 못 보낸 변경이 있었으면 마지막으로 한 번 보낸다. 실패해도 더 하지 않는다.
        if (hadChanges)
        {
            await old.SaveToServerAsync();
        }
    }

    private void SetSaveDelayed(bool isDelayed)
    {
        if (_isSaveDelayed == isDelayed)
        {
            return;
        }

        _isSaveDelayed = isDelayed;
        OnSaveDelayedChanged?.Invoke(isDelayed);
    }
}
