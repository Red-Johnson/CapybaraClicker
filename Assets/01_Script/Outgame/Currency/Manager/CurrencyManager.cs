using System;
using UnityEngine;
using UnityEngine.SceneManagement;

// 종류별 재화 잔액을 Currency 값으로 들고, 저장소에 저장하고 불러오는 재화 매니저
public class CurrencyManager : SingletonBehaviour<CurrencyManager>
{
    private readonly Currency[] _balances = new Currency[(int)CurrencyType.Count];
    private ICurrencyRepository _repository;

    // 재화가 바뀔 때 바뀐 종류를 구독자에게 알린다. 매니저는 누가 듣는지 모른다.
    public event Action<CurrencyType> OnCurrencyChanged;

    protected override void Awake()
    {
        // 1단계: 싱글톤 등록을 먼저 한다.
        base.Awake();

        // 2단계: 로그인한 이메일이 없으면(GameScene을 바로 플레이한 경우) 경고를 남기고 LoginScene을 연다.
        string email = AccountManager.Instance != null ? AccountManager.Instance.Email : null;
        if (email == null)
        {
            Debug.LogWarning("로그인한 이메일이 없어 LoginScene을 엽니다.");
            SceneManager.LoadScene("LoginScene");
            return;
        }

        // 3단계: 로그인한 이메일로 재화 저장소를 만든다.
        _repository = PlayerDataManager.Instance.CurrencyRepository;

        // 4단계: 저장된 잔액을 종류별로 불러온다. 깨진 값은 0으로 본다.
        for (int i = 0; i < (int)CurrencyType.Count; i++)
        {
            CurrencyType type = (CurrencyType)i;
            double saved = _repository.Load(type);
            bool isValid = !double.IsNaN(saved) && !double.IsInfinity(saved) && saved >= 0;
            _balances[i] = new Currency(type, isValid ? saved : 0);
        }
    }

    // 종류의 잔액을 읽는다.
    public Currency Get(CurrencyType type)
    {
        return _balances[(int)type];
    }

    // 재화를 늘린다. 종류는 amount가 정한다.
    public void Add(Currency amount)
    {
        // 1단계: 잔액에 더한다.
        int index = (int)amount.Type;
        _balances[index] += amount;

        // 2단계: 바뀐 잔액을 저장한다.
        _repository.Save(amount.Type, _balances[index].Amount);

        // 3단계: 변화를 알린다.
        OnCurrencyChanged?.Invoke(amount.Type);
    }

    // 재화를 쓴다. 부족하면 실패한다.
    public bool TrySpend(Currency cost)
    {
        // 1단계: 잔액이 모자라면 실패를 돌려준다.
        int index = (int)cost.Type;
        if (_balances[index] < cost)
        {
            return false;
        }

        // 2단계: 잔액을 차감한다.
        _balances[index] -= cost;

        // 3단계: 바뀐 잔액을 저장한다.
        _repository.Save(cost.Type, _balances[index].Amount);

        // 4단계: 변화를 알린다.
        OnCurrencyChanged?.Invoke(cost.Type);
        return true;
    }
}
