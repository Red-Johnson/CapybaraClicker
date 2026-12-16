using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// 기획 값 테이블로 종류별 Upgrade를 만들어 들고, 레벨업을 알리는 업그레이드 매니저. 구매(재화 차감)는 하지 않는다.
public class UpgradeManager : SingletonBehaviour<UpgradeManager>
{
    [SerializeField] private UpgradeSpecTableSO _specTable;

    private readonly Dictionary<UpgradeType, Upgrade> _upgrades = new Dictionary<UpgradeType, Upgrade>();
    private IUpgradeRepository _repository;

    // 레벨이 오를 때 오른 종류를 구독자에게 알린다. 매니저는 누가 듣는지 모른다.
    public event Action<UpgradeType> OnUpgradeChanged;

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

        // 3단계: 테이블이 연결돼 있는지 확인한다.
        if (_specTable == null)
        {
            throw new InvalidOperationException("UpgradeSpecTableSO가 연결되지 않았습니다.");
        }

        // 4단계: 로그인한 이메일로 업그레이드 저장소를 만든다.
        _repository = PlayerDataManager.Instance.UpgradeRepository;

        // 5단계: 테이블의 줄마다 저장된 레벨로 Upgrade를 만든다. 같은 종류가 겹치면 예외를 던진다.
        foreach (UpgradeSpec spec in _specTable.Specs)
        {
            // 저장된 레벨이 범위를 벗어나면(기획 값이 바뀐 경우 등) 0~최대 레벨로 맞춘다.
            int savedLevel = Mathf.Clamp(_repository.Load(spec.Type), 0, spec.MaxLevel);
            Upgrade upgrade = new Upgrade(spec, savedLevel);
            if (!_upgrades.TryAdd(upgrade.Type, upgrade))
            {
                throw new InvalidOperationException($"업그레이드 종류가 겹칩니다: {upgrade.Type}");
            }
        }

        // 6단계: 다섯 종류가 모두 있는지 확인한다. 빠진 종류를 모아서 알린다.
        List<UpgradeType> missing = new List<UpgradeType>();
        foreach (UpgradeType type in Enum.GetValues(typeof(UpgradeType)))
        {
            if (!_upgrades.ContainsKey(type))
            {
                missing.Add(type);
            }
        }

        if (missing.Count > 0)
        {
            throw new InvalidOperationException($"업그레이드 종류가 빠졌습니다: {string.Join(", ", missing)}");
        }
    }

    // 종류의 Upgrade를 돌려준다.
    public Upgrade Get(UpgradeType type)
    {
        return _upgrades[type];
    }

    // 종류의 레벨을 하나 올린다. 최대 레벨이면 실패한다.
    public bool TryLevelUp(UpgradeType type)
    {
        // 1단계: 레벨을 올린다. 최대 레벨이면 실패를 돌려준다.
        if (!_upgrades[type].TryLevelUp())
        {
            return false;
        }

        // 2단계: 오른 레벨을 저장한다.
        _repository.Save(type, _upgrades[type].Level);

        // 3단계: 변화를 알린다.
        OnUpgradeChanged?.Invoke(type);
        return true;
    }
}
