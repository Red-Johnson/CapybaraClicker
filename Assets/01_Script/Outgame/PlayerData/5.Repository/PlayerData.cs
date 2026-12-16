using System;
using System.Collections.Generic;
using Newtonsoft.Json;

// 서버에 저장하는 플레이어 진행 데이터(재화 잔액과 업그레이드 레벨)
public class PlayerData
{
    public Dictionary<CurrencyType, double> currencies = new Dictionary<CurrencyType, double>();
    public Dictionary<UpgradeType, int> upgrades = new Dictionary<UpgradeType, int>();

    // 서버가 준 본문을 PlayerData로 바꾼다. 저장된 적 없는 빈 본문은 기본 데이터가 되고, 읽을 수 없는 본문은 예외를 낸다.
    public static PlayerData FromJson(string body)
    {
        // 1단계: 빈 본문은 저장된 적 없는 유저로 보고 기본 데이터를 돌려준다.
        if (string.IsNullOrWhiteSpace(body))
        {
            return new PlayerData();
        }

        // 2단계: JSON을 읽는다. 깨진 JSON이나 형식이 틀린 값은 다시 보내도 같으므로 하나의 예외로 바꾼다.
        PlayerData data;
        try
        {
            data = JsonConvert.DeserializeObject<PlayerData>(body);
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException("진행 데이터를 읽을 수 없습니다.", exception);
        }

        // 3단계: 본문이 null이거나 한쪽 목록이 빠졌거나 null이면 빈 목록으로 채운다.
        data ??= new PlayerData();
        data.currencies ??= new Dictionary<CurrencyType, double>();
        data.upgrades ??= new Dictionary<UpgradeType, int>();
        return data;
    }

    // 서버에 보낼 JSON을 만든다. 서버는 부분 저장을 지우므로 두 목록을 항상 모두 담는다.
    public string ToJson()
    {
        return JsonConvert.SerializeObject(this);
    }
}
