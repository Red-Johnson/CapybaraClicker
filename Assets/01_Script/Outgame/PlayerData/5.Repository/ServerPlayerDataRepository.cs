using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine;


// 서버에서 받은 플레이어 데이터로 재화 잔액과 업그레이드 레벨을 읽고 쓰는 저장소
public class ServerPlayerDataRepository : ICurrencyRepository, IUpgradeRepository
{
    private PlayerData _data = new PlayerData();

    public async UniTask LoadAsync()
    {
        // 서버에 저장한 진행 데이터를 읽는다.
        ServerResponse response = await ServerApi.GetAsync("/player");

        // 불러오기에 실패하면 게임을 시작하지 않는다.
        if (!response.IsSuccess)
        {
            throw new InvalidOperationException($"진행 데이터를 불러오지 못했습니다. ({response.StatusCode}");
        }

        _data = JsonConvert.DeserializeObject<PlayerData>(response.Body);
    }

    private async UniTask SendAsync()
    {
        string json = JsonConvert.SerializeObject(_data);
        ServerResponse response = await ServerApi.PostAsync("/player", json);
        if (!response.IsSuccess)
        {
            Debug.LogWarning($"진행 데이터를 저장하지 못했습니다. ({response.StatusCode})");
        }
    }

    public double Load(CurrencyType type)
    {
        // 저장된 적 없는 재화는 0으로 본다.
        return _data.currencies.GetValueOrDefault(type);
    }

    public void Save(CurrencyType type, double balance)
    {
        // 재화 잔액을 덮어쓴다.
        _data.currencies[type] = balance;
        SendAsync().Forget();
    }

    public int Load(UpgradeType type)
    {
        // 처음 구매하는 종류는 0레벨부터 시작한다.
        return _data.upgrades.GetValueOrDefault(type);
    }

    public void Save(UpgradeType type, int level)
    {
        // 업그레이드 레벨을 덮어쓴다.
        _data.upgrades[type] = level;
        SendAsync().Forget();
    }
}
