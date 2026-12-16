using Cysharp.Threading.Tasks;
using UnityEngine;

public class PlayerDataManager : SingletonBehaviour<PlayerDataManager>
{
    private ServerPlayerDataRepository _repository;

    public ICurrencyRepository CurrencyRepository => _repository;
    public IUpgradeRepository UpgradeRepository => _repository;

    protected override void Awake()
    {
        base.Awake();
        DontDestroyOnLoad(gameObject);
    }

    public async UniTask LoadAsync()
    {
        // 데이터를 모두 읽은 뒤 두 매니저에 같은 저장소를 넘긴다.
        ServerPlayerDataRepository repository = new ServerPlayerDataRepository();
        await repository.LoadAsync();
        _repository = repository;
    }
}
