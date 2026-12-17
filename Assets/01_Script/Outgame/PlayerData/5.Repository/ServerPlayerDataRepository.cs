using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;

// 서버에서 받은 플레이어 데이터로 재화 잔액과 업그레이드 레벨을 읽고 쓰는 저장소. 서버로 보내는 시점은 정하지 않는다.
public class ServerPlayerDataRepository : ICurrencyRepository, IUpgradeRepository
{
    private readonly string _accessToken;
    protected PlayerData _data = new PlayerData();

    // 로그인한 계정의 토큰을 받아 두었다가 요청마다 서버에 보낸다.
    public ServerPlayerDataRepository(string accessToken)
    {
        _accessToken = accessToken;
    }

    // 값이 바뀌었다고 알린다. 인자는 바로 저장해야 하는 급한 변경인지 여부다.
    public event Action<bool> OnChanged;

    public virtual async UniTask LoadAsync()
    {
        // 1단계: 서버에 저장한 진행 데이터를 읽는다.
        ServerResponse response = await ServerApi.GetAsync("/player", _accessToken);

        // 2단계: 404는 저장된 적 없는 신규 유저이므로 기본 데이터로 시작한다.
        if (response.StatusCode == 404)
        {
            _data = new PlayerData();
            return;
        }

        // 3단계: 그 밖의 실패는 상태 코드를 담아 던진다. 불러오기에 실패하면 게임을 시작하지 않는다.
        if (!response.IsSuccess)
        {
            throw new ServerRequestException($"진행 데이터를 불러오지 못했습니다. ({response.StatusCode})", response.StatusCode);
        }

        // 4단계: 본문을 읽는다. 빈 본문은 기본 데이터가 되고, 읽을 수 없으면 예외가 난다.
        _data = PlayerData.FromJson(response.Body);
    }

    // 지금의 데이터를 통째로 서버에 보내고 응답을 돌려준다. 보내는 순간의 값으로 JSON을 만들어 둔다.
    public virtual async UniTask<ServerResponse> SaveToServerAsync()
    {
        string json = _data.ToJson();
        return await ServerApi.PostAsync("/player", json, _accessToken);
    }

    public double Load(CurrencyType type)
    {
        // 저장된 적 없는 재화는 0으로 본다.
        return _data.currencies.GetValueOrDefault(type);
    }

    public void Save(CurrencyType type, double balance)
    {
        // 1단계: 재화 잔액을 덮어쓴다.
        _data.currencies[type] = balance;

        // 2단계: 젬 같은 유료 재화는 잃으면 안 되므로 바로 저장해야 한다고 알린다.
        OnChanged?.Invoke(type == CurrencyType.Gem);
    }

    public int Load(UpgradeType type)
    {
        // 처음 구매하는 종류는 0레벨부터 시작한다.
        return _data.upgrades.GetValueOrDefault(type);
    }

    public void Save(UpgradeType type, int level)
    {
        // 1단계: 업그레이드 레벨을 덮어쓴다.
        _data.upgrades[type] = level;

        // 2단계: 일반 변경으로 알린다.
        OnChanged?.Invoke(false);
    }
}
