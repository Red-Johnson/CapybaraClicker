using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.SceneManagement;

// 서버(Supabase)에서 받은 기획 값 테이블로 종류별 Upgrade를 만들어 들고, 레벨업을 알리는 업그레이드 매니저. 구매(재화 차감)는 하지 않는다.
public class UpgradeManager : SingletonBehaviour<UpgradeManager>
{
    // 업그레이드 스펙 테이블을 읽는 경로
    private const string SpecTablePath = "/rest/v1/upgrade_specs?select=*";

    private readonly Dictionary<UpgradeType, Upgrade> _upgrades = new Dictionary<UpgradeType, Upgrade>();
    private IUpgradeRepository _repository;

    // 레벨이 오를 때 오른 종류를 구독자에게 알린다. 매니저는 누가 듣는지 모른다.
    public event Action<UpgradeType> OnUpgradeChanged;

    // 서버에서 받은 스펙 테이블이 준비되면 알린다. 받기 전에는 업그레이드를 알 수 없다.
    public event Action OnSpecTableLoaded;

    // 스펙 테이블을 서버에서 받아 적용했는지
    public bool IsLoaded { get; private set; }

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

        // 3단계: 로그인한 이메일로 업그레이드 저장소를 만든다.
        _repository = PlayerDataManager.Instance.UpgradeRepository;

        // 4단계: 스펙 테이블을 서버에서 받아 온다. 끝나면 OnSpecTableLoaded로 알린다.
        LoadSpecTableAsync().Forget();
    }

    // 서버에서 스펙 테이블을 받아 검사한 뒤 적용한다. 실패하면 오류를 남기고 업그레이드 없이 둔다.
    private async UniTaskVoid LoadSpecTableAsync()
    {
        // 1단계: 서버에 요청한다. 실패하면 상태 코드를 남기고 멈춘다.
        ServerResponse response = await SupabaseApi.GetAsync(SpecTablePath, AccountManager.Instance.AccessToken);

        // 매니저가 요청 중에 사라졌으면 멈춘다.
        if (this == null)
        {
            return;
        }

        if (!response.IsSuccess)
        {
            Debug.LogError($"업그레이드 스펙을 받지 못했습니다: {response.StatusCode}");
            return;
        }

        // 2단계: 응답을 읽고 검사해 Upgrade를 만든다. 틀리면 오류를 남기고 멈춘다.
        Dictionary<UpgradeType, Upgrade> upgrades;
        try
        {
            upgrades = BuildUpgrades(JsonConvert.DeserializeObject<List<UpgradeSpecDTO>>(response.Body));
        }
        catch (Exception exception) when (exception is JsonException || exception is InvalidOperationException || exception is ArgumentException)
        {
            Debug.LogError($"업그레이드 스펙이 올바르지 않습니다: {exception.Message}");
            return;
        }

        // 3단계: 모두 맞을 때만 적용하고 준비됐음을 알린다.
        foreach (KeyValuePair<UpgradeType, Upgrade> pair in upgrades)
        {
            _upgrades.Add(pair.Key, pair.Value);
        }

        IsLoaded = true;
        OnSpecTableLoaded?.Invoke();
    }

    // 줄마다 저장된 레벨로 Upgrade를 만든다. 같은 종류가 겹치거나 종류가 빠지면 예외를 던진다.
    private Dictionary<UpgradeType, Upgrade> BuildUpgrades(List<UpgradeSpecDTO> dtos)
    {
        // 1단계: 스펙 목록이 없으면 예외를 던진다.
        if (dtos == null)
        {
            throw new InvalidOperationException("업그레이드 스펙 목록이 없습니다.");
        }

        // 2단계: 줄마다 저장된 레벨로 Upgrade를 만든다.
        Dictionary<UpgradeType, Upgrade> upgrades = new Dictionary<UpgradeType, Upgrade>();
        foreach (UpgradeSpecDTO dto in dtos)
        {
            UpgradeSpec spec = UpgradeSpec.FromDto(dto);

            // 저장된 레벨이 범위를 벗어나면(기획 값이 바뀐 경우 등) 0~최대 레벨로 맞춘다.
            int savedLevel = Mathf.Clamp(_repository.Load(spec.Type), 0, spec.MaxLevel);
            Upgrade upgrade = new Upgrade(spec, savedLevel);
            if (!upgrades.TryAdd(upgrade.Type, upgrade))
            {
                throw new InvalidOperationException($"업그레이드 종류가 겹칩니다: {upgrade.Type}");
            }
        }

        // 3단계: 다섯 종류가 모두 있는지 확인한다. 빠진 종류를 모아서 알린다.
        List<UpgradeType> missing = new List<UpgradeType>();
        foreach (UpgradeType type in Enum.GetValues(typeof(UpgradeType)))
        {
            if (!upgrades.ContainsKey(type))
            {
                missing.Add(type);
            }
        }

        if (missing.Count > 0)
        {
            throw new InvalidOperationException($"업그레이드 종류가 빠졌습니다: {string.Join(", ", missing)}");
        }

        return upgrades;
    }

    // 종류의 Upgrade를 돌려준다. 스펙 테이블을 받기 전에는 부르지 않는다.
    public Upgrade Get(UpgradeType type)
    {
        return _upgrades[type];
    }

    // 종류의 지금 효과를 돌려준다. 스펙 테이블을 받기 전이면 효과가 없으므로 0이다.
    public double GetEffect(UpgradeType type)
    {
        return _upgrades.TryGetValue(type, out Upgrade upgrade) ? upgrade.Effect : 0d;
    }

    // 종류의 레벨을 하나 올린다. 스펙 테이블을 받기 전이거나 최대 레벨이면 실패한다.
    public bool TryLevelUp(UpgradeType type)
    {
        // 1단계: 레벨을 올린다. 받기 전이거나 최대 레벨이면 실패를 돌려준다.
        if (!_upgrades.TryGetValue(type, out Upgrade upgrade) || !upgrade.TryLevelUp())
        {
            return false;
        }

        // 2단계: 오른 레벨을 저장한다.
        _repository.Save(type, upgrade.Level);

        // 3단계: 변화를 알린다.
        OnUpgradeChanged?.Invoke(type);
        return true;
    }
}
