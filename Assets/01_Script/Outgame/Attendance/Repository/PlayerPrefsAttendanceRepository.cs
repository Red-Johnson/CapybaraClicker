using System.Globalization;
using UnityEngine;

// PlayerPrefs에 출석 기록(받은 칸 수, 마지막으로 받은 날짜 번호)을 저장하고 불러오는 저장소
public class PlayerPrefsAttendanceRepository : IAttendanceRepository
{
    private const string ClaimedCountKey = "Attendance_ClaimedCount";
    private const string LastClaimDayKey = "Attendance_LastClaimDay";

    // 계정마다 따로 저장하려고 모든 키 앞에 이메일을 붙인다. (예: a@b.com_Attendance_ClaimedCount)
    private readonly string _emailPrefix;

    public PlayerPrefsAttendanceRepository(string email)
    {
        // 1단계: 이메일이 없으면 어느 계정의 저장소인지 알 수 없으므로 막는다.
        if (string.IsNullOrEmpty(email))
        {
            throw new System.ArgumentException("이메일이 비어 있습니다.", nameof(email));
        }

        // 2단계: 키 앞에 붙일 말을 만든다.
        _emailPrefix = email + "_";
    }

    // 출석 기록을 저장한다.
    public void Save(int claimedCount, long lastClaimDay)
    {
        // 1단계: PlayerPrefs는 long을 못 받으므로 날짜 번호는 문자열로 바꿔 저장한다.
        PlayerPrefs.SetInt(_emailPrefix + ClaimedCountKey, claimedCount);
        PlayerPrefs.SetString(_emailPrefix + LastClaimDayKey, lastClaimDay.ToString(CultureInfo.InvariantCulture));

        // 2단계: 디스크에 쓴다.
        PlayerPrefs.Save();
    }

    // 출석 기록을 불러온다. 저장된 값이 없거나 깨졌으면 "받은 적 없음"으로 돌려준다.
    public void Load(out int claimedCount, out long lastClaimDay)
    {
        // 1단계: 받은 칸 수를 읽는다. 없으면 0이다.
        claimedCount = PlayerPrefs.GetInt(_emailPrefix + ClaimedCountKey, 0);

        // 2단계: 마지막으로 받은 날짜 번호를 읽는다. 없거나 숫자로 읽을 수 없으면 받은 적 없음이다.
        string value = PlayerPrefs.GetString(_emailPrefix + LastClaimDayKey, string.Empty);
        if (!long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out lastClaimDay))
        {
            lastClaimDay = Attendance.NeverClaimedDay;
        }
    }
}
