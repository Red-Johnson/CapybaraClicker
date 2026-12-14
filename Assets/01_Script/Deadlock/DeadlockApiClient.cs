using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Networking;

// Deadlock 에셋 API에서 영웅·아이템 목록과 이미지를 받아 오고, 받은 결과를 기억해 두는 클라이언트
public static class DeadlockApiClient
{
    private const string BaseUrl = "https://api.deadlock-api.com/v1/assets";
    private const string Language = "koreana";

    private static readonly Dictionary<string, List<ItemDTO>> ItemCache = new();
    private static readonly Dictionary<string, Texture2D> TextureCache = new();
    private static readonly Dictionary<int, List<AbilityDTO>> AbilityCache = new();

    // 영웅의 스킬 슬롯 이름. 1~3번은 일반 스킬, 4번은 궁극기이며 이 순서로 보여 준다
    private static readonly string[] AbilitySlots = { "signature1", "signature2", "signature3", "signature4" };
    private static List<HeroDTO> _heroCache;

    // Domain Reload를 끈 에디터에서는 정적 값이 Play 사이에 남으므로, Play를 시작할 때마다 캐시를 비운다
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetCaches()
    {
        ItemCache.Clear();
        TextureCache.Clear();
        AbilityCache.Clear();
        _heroCache = null;
    }

    // 플레이할 수 있는 영웅 목록을 돌려준다. 실패하면 null을 돌려준다
    public static async UniTask<List<HeroDTO>> GetHeroesAsync(CancellationToken token)
    {
        // 이미 받은 목록이 있으면 다시 받지 않는다
        if (_heroCache != null)
        {
            return _heroCache;
        }

        // 서버에서 영웅 JSON을 받아 목록으로 바꾼다
        string json = await GetTextAsync($"{BaseUrl}/heroes?language={Language}&only_active=true", token);
        _heroCache = await ParseAsync<List<HeroDTO>>(json);
        return _heroCache;
    }

    // 슬롯(weapon, spirit, vitality)별로 상점에서 파는 아이템 목록을 돌려준다. 실패하면 null을 돌려준다
    public static async UniTask<List<ItemDTO>> GetItemsAsync(string slotType, CancellationToken token)
    {
        // 이미 받은 슬롯이면 다시 받지 않는다
        if (ItemCache.TryGetValue(slotType, out List<ItemDTO> cached))
        {
            return cached;
        }

        // 서버에서 슬롯별 아이템 JSON을 받아 목록으로 바꾼다
        string json = await GetTextAsync($"{BaseUrl}/items/by-slot-type/{slotType}?language={Language}", token);
        List<ItemDTO> items = await ParseAsync<List<ItemDTO>>(json);

        // 능력·무기처럼 도감에 필요 없는 항목과 상점에서 팔지 않는 항목은 뺀다
        if (items == null)
        {
            return null;
        }

        items.RemoveAll(item => item.Type != "upgrade" || !item.Shopable);
        ItemCache[slotType] = items;
        return items;
    }

    // 영웅의 스킬 4개를 슬롯 순서(일반 3개, 궁극기 1개)대로 돌려준다. 실패하면 null을 돌려준다
    public static async UniTask<List<AbilityDTO>> GetHeroAbilitiesAsync(HeroDTO hero, CancellationToken token)
    {
        // 이미 받은 영웅이면 다시 받지 않는다
        if (AbilityCache.TryGetValue(hero.Id, out List<AbilityDTO> cached))
        {
            return cached;
        }

        // 영웅 한 명의 항목(스킬, 근접 공격)을 받아 목록으로 바꾼다
        string json = await GetTextAsync($"{BaseUrl}/items/by-hero-id/{hero.Id}?language={Language}", token);
        List<AbilityDTO> all = await ParseAsync<List<AbilityDTO>>(json);

        if (all == null)
        {
            return null;
        }

        // 영웅 정보가 가리키는 슬롯 순서대로 스킬을 고른다. 공용 동작과 근접 공격은 빠진다
        List<AbilityDTO> abilities = new();

        foreach (string slot in AbilitySlots)
        {
            if (hero.Items != null && hero.Items.TryGetValue(slot, out string className))
            {
                AbilityDTO ability = all.Find(candidate => candidate.ClassName == className);

                if (ability != null)
                {
                    abilities.Add(ability);
                }
            }
        }

        AbilityCache[hero.Id] = abilities;
        return abilities;
    }

    // 이미지 주소의 텍스처를 돌려준다. 실패하면 null을 돌려준다
    public static async UniTask<Texture2D> LoadTextureAsync(string url, CancellationToken token)
    {
        // 주소가 없거나 이미 받은 이미지면 바로 돌려준다
        if (string.IsNullOrEmpty(url))
        {
            return null;
        }

        // 캐시의 텍스처가 이미 파괴됐으면(Play 종료 등) 쓰지 않고 버려서 다시 받는다
        if (TextureCache.TryGetValue(url, out Texture2D cached))
        {
            if (cached != null)
            {
                return cached;
            }

            TextureCache.Remove(url);
        }

        // 읽기 전용(nonReadable)으로 받아 메모리를 아낀다
        using UnityWebRequest request = UnityWebRequestTexture.GetTexture(url, true);

        try
        {
            await request.SendWebRequest().WithCancellation(token);
        }
        catch (UnityWebRequestException exception)
        {
            Debug.LogWarning($"이미지를 받지 못했습니다: {url}, {exception.Result}, {exception.Error}");
            return null;
        }

        // 같은 주소를 동시에 받았다면 먼저 저장된 텍스처를 쓰고 새로 받은 것은 버린다
        Texture2D texture = DownloadHandlerTexture.GetContent(request);

        if (TextureCache.TryGetValue(url, out Texture2D existing))
        {
            Object.Destroy(texture);
            return existing;
        }

        TextureCache[url] = texture;
        return texture;
    }

    // 주소로 GET 요청을 보내 응답 글자를 돌려준다. 실패하면 null을 돌려준다
    private static async UniTask<string> GetTextAsync(string url, CancellationToken token)
    {
        using UnityWebRequest request = UnityWebRequest.Get(url);

        try
        {
            await request.SendWebRequest().WithCancellation(token);
        }
        catch (UnityWebRequestException exception)
        {
            Debug.LogError($"Deadlock API 요청에 실패했습니다: {url}, {exception.Result}, {exception.Error}");
            return null;
        }

        return request.downloadHandler.text;
    }

    // 큰 JSON을 다른 스레드에서 읽어 화면이 끊기지 않게 한다. 실패하면 null을 돌려준다
    private static async UniTask<T> ParseAsync<T>(string json) where T : class
    {
        if (json == null)
        {
            return null;
        }

        try
        {
            return await UniTask.RunOnThreadPool(() => JsonConvert.DeserializeObject<T>(json));
        }
        catch (JsonException exception)
        {
            Debug.LogError($"Deadlock API 응답을 읽지 못했습니다: {exception.Message}");
            return null;
        }
    }
}
