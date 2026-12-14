using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

// 서버의 사칙연산 API에 두 수를 쿼리 매개변수로 보내는 연습 스크립트.
public class CalcRequestPractice : MonoBehaviour
{
    [SerializeField] private string _baseUrl = "http://127.0.0.1:8000";
    [SerializeField] private string _operation = "add";
    [SerializeField] private int _number1 = 1;
    [SerializeField] private int _number2 = 2;

    private void Start()
    {
        StartCoroutine(GetResult());
    }

    private IEnumerator GetResult()
    {
        // 경로 뒤에 ?이름=값&이름=값으로 두 수를 붙인다.
        string url = $"{_baseUrl}/{_operation}?number1={_number1}&number2={_number2}";

        // 주소로 GET 요청을 만들고, 응답이 올 때까지 기다린다.
        using UnityWebRequest request = UnityWebRequest.Get(url);
        yield return request.SendWebRequest();

        // 실패했으면 상태 코드와 서버가 보낸 본문을 남기고 끝낸다.
        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError($"계산하지 못했습니다: {request.responseCode}, {request.downloadHandler.text}");
            yield break;
        }

        Debug.Log($"{url} -> {request.downloadHandler.text}");
    }
}
