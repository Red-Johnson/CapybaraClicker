using System.Collections.Generic;
using UnityEngine;

public class ServerApiTest : MonoBehaviour
{
    private async void Start()
    {
        // 1. 두 수를 쿼리 매개변수로 보낸다.
        Dictionary<string, string> parameters = new Dictionary<string, string>
        {
            { "number1", "1" },
            { "number2", "2" }
        };

        ServerResponse sum = await ServerApi.GetAsync("/add", parameters);
        if (sum.IsSuccess)
        {
            Debug.Log($"덧셈 결과: {sum.Body}");
        }

        // 2. 출석 보상표는 경로만 보낸다.
        ServerResponse response = await ServerApi.GetAsync("/tables/attendance_reward");
        if (!response.IsSuccess)
        {
            Debug.LogWarning($"출석 보상 테이블을 받지 못했습니다: {response.StatusCode}");
            return;
        }

        AttendanceRewardTableDTO table = JsonUtility.FromJson<AttendanceRewardTableDTO>(response.Body);

        double gem = 0;
        foreach (AttendanceRewardDTO reward in table.rewards)
        {
            if (reward.type == "Gem")
            {
                gem += reward.amount;
            }
        }

        Debug.Log($"출석 보상 테이블을 받았습니다. 7일 동안 받는 젬: {gem}");
    }

}