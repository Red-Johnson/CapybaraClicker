using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

public class RewardRequestTest : MonoBehaviour
{
    [SerializeField] private string _url = "http://127.0.0.1:8000/tables/attendance_reward";

    private async void Start()
    {
        using UnityWebRequest request = UnityWebRequest.Get(_url);

        try
        {
            await request.SendWebRequest();
        }
        catch (UnityWebRequestException exception)
        {
            Debug.LogError($"출석 보상 테이블을 받지 못했습니다: {exception.Result}, {exception.Error}");
            return;
        }

        // 요청에 성공하면 응답 본문을 출석 보상 테이블로 바꾼다.
        string json = request.downloadHandler.text;
        AttendanceRewardTableDTO table = JsonUtility.FromJson<AttendanceRewardTableDTO>(json);

        foreach (AttendanceRewardDTO reward in table.rewards)
        {
            Debug.Log($"{reward.day}일차 보상: {reward.type} {reward.amount}");
        }
    }
}
