using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

// Supabase(Auth, 테이블)에 요청을 보내고 상태 코드와 본문을 돌려주는 정적 클래스
public static class SupabaseApi
{
    // 응답이 이 시간(초) 안에 오지 않으면 실패로 본다.
    private const int TimeoutSeconds = 10;

    // 경로(/auth/v1/...)에 JSON 본문을 POST한다. 토큰이 있으면 로그인한 사용자로 보낸다.
    public static UniTask<ServerResponse> PostAsync(string path, string json, string accessToken = null)
    {
        return SendAsync(path, json, accessToken, false);
    }

    // 같은 키의 행이 있으면 덮어쓰도록 표시해 POST한다. 경로에 on_conflict가 있어야 한다.
    public static UniTask<ServerResponse> UpsertAsync(string path, string json, string accessToken)
    {
        return SendAsync(path, json, accessToken, true);
    }

    // 경로(/rest/v1/...)를 GET한다. 토큰으로 로그인한 사용자의 행만 보인다.
    public static async UniTask<ServerResponse> GetAsync(string path, string accessToken)
    {
        using (UnityWebRequest request = UnityWebRequest.Get(SupabaseConfig.Url + path))
        {
            return await SendAsync(request, path, accessToken);
        }
    }

    private static async UniTask<ServerResponse> SendAsync(string path, string json, string accessToken, bool merge)
    {
        using (UnityWebRequest request = UnityWebRequest.Post(SupabaseConfig.Url + path, json, "application/json"))
        {
            // 같은 키의 행은 새 값으로 합쳐 쓰라고 알린다.
            if (merge)
            {
                request.SetRequestHeader("Prefer", "resolution=merge-duplicates");
            }

            return await SendAsync(request, path, accessToken);
        }
    }

    private static async UniTask<ServerResponse> SendAsync(UnityWebRequest request, string path, string accessToken)
    {
        request.timeout = TimeoutSeconds;

        // 1단계: 모든 요청에 공개 키를 싣는다.
        request.SetRequestHeader("apikey", SupabaseConfig.PublishableKey);

        // 2단계: 로그인한 뒤의 요청에는 사용자 토큰을 싣는다. 공개 키는 JWT가 아니라 Bearer로는 보내지 않는다.
        if (!string.IsNullOrEmpty(accessToken))
        {
            request.SetRequestHeader("Authorization", "Bearer " + accessToken);
        }

        // 3단계: 보내고, 실패해도 상태 코드와 본문을 돌려준다.
        try
        {
            await request.SendWebRequest();
        }
        catch (UnityWebRequestException exception)
        {
            Debug.LogError($"Supabase 요청에 실패했습니다: {path}, {exception.Error}");
        }

        return new ServerResponse(request.responseCode, request.downloadHandler.text);
    }
}
