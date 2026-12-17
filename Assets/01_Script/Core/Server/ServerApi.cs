using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

// 게임 API 서버에 요청을 보내고 응답을 반환하는 정적 클래스
public static class ServerApi
{
    // 서버의 주소
    private const string BaseUrl = "http://127.0.0.1:8000";

    // 응답이 이 시간(초) 안에 오지 않으면 실패로 본다. 서버가 멈춰도 화면이 영원히 기다리지 않게 한다.
    private const int TimeoutSeconds = 10;

    // GetAsync("/tables/attendance_reward")
    // GetAsync("/add?number1=1&number2=2")
    public static async UniTask<ServerResponse> GetAsync(string path, string accessToken = null)
    {
        // GET 요청을 보낸다.
        using (UnityWebRequest request = UnityWebRequest.Get(BaseUrl + path))
        {
            request.timeout = TimeoutSeconds;

            // 토큰이 있으면 요청을 보내기 전에 Authorization 헤더에 담는다.
            if (!string.IsNullOrEmpty(accessToken))
            {
                request.SetRequestHeader("Authorization", "Bearer " + accessToken);
            }

            try
            {
                // 요청을 보낸다.
                await request.SendWebRequest();
            }
            catch (UnityWebRequestException exception)
            {
                Debug.LogError($"서버 요청에 실패했습니다.: {path}, {exception.Error}");
            }

            return new ServerResponse(request.responseCode, request.downloadHandler.text);
        }
    }

    // GetAsync("/add", parameters) → /add?number1=1&number2=2
    public static UniTask<ServerResponse> GetAsync(
        string path, Dictionary<string, string> parameters, string accessToken = null)
    {
        foreach (var pair in parameters)
        {
            // 첫 값 앞에는 ?를 붙이고, 그 다음부터는 &로 잇는다.
            string separator = path.Contains("?") ? "&" : "?";
            string key = UnityWebRequest.EscapeURL(pair.Key);
            string value = UnityWebRequest.EscapeURL(pair.Value);
            path += $"{separator}{key}={value}";
        }

        // 완성한 주소로 위의 GetAsync를 호출한다.
        return GetAsync(path, accessToken);


    }

    // JSON 본문을 실어 POST 요청을 보내고, 답이 오면 상태 코드와 본문을 돌려준다.
    public static async UniTask<ServerResponse> PostAsync(string path, string json, string accessToken = null)
    {
        // 셋째 값은 본문이 JSON이라는 표시다.
        using (UnityWebRequest request = UnityWebRequest.Post(BaseUrl + path, json, "application/json"))
        {
            request.timeout = TimeoutSeconds;

            // 토큰이 있으면 요청을 보내기 전에 Authorization 헤더에 담는다.
            if (!string.IsNullOrEmpty(accessToken))
            {
                request.SetRequestHeader("Authorization", "Bearer " + accessToken);
            }

            try
            {
                await request.SendWebRequest();
            }
            catch (UnityWebRequestException exception)
            {
                Debug.LogError($"서버 요청에 실패했습니다: {path}, {exception.Error}");
            }

            return new ServerResponse(request.responseCode, request.downloadHandler.text);
        }
    }
}