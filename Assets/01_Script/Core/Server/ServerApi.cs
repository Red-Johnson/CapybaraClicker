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

    // GetAsync("/tables/attendance_reward")
    // GetAsync("/add?number1=1&number2=2")
    public static async UniTask<ServerResponse> GetAsync(string path)
    {
        // GET 요청을 보낸다.
        using (UnityWebRequest request = UnityWebRequest.Get(BaseUrl + path))
        {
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
    public static UniTask<ServerResponse> GetAsync(string path, Dictionary<string, string> parameters)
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
        return GetAsync(path);


    }

    // JSON 본문을 실어 POST 요청을 보내고, 답이 오면 상태 코드와 본문을 돌려준다.
    public static async UniTask<ServerResponse> PostAsync(string path, string json)
    {
        // 셋째 값은 본문이 JSON이라는 표시다.
        using (UnityWebRequest request = UnityWebRequest.Post(BaseUrl + path, json, "application/json"))
        {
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