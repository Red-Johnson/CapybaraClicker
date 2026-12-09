using System;
using System.Globalization;
using UnityEngine;

// PlayerPrefs에 룰렛 기록(남은 횟수, 초기화 날짜, 지급 전 당첨 칸)을 저장하고 불러오는 저장소
public class PlayerPrefsRouletteRepository : IRouletteRepository
{
    private const string RemainingCountKey = "Roulette_RemainingCount";
    private const string ResetDayKey = "Roulette_ResetDay";
    private const string PendingSlotKey = "Roulette_PendingSlot";

    // 계정마다 따로 저장하려고 모든 키 앞에 이메일을 붙인다. (예: a@b.com_Roulette_RemainingCount)
    private readonly string _emailPrefix;

    public PlayerPrefsRouletteRepository(string email)
    {
        // 1단계: 이메일이 없으면 어느 계정의 저장소인지 알 수 없으므로 막는다.
        if (string.IsNullOrEmpty(email))
        {
            throw new ArgumentException("이메일이 비어 있습니다.", nameof(email));
        }

        // 2단계: 키 앞에 붙일 말을 만든다.
        _emailPrefix = email + "_";
    }

    // 룰렛 기록을 한 번에 저장한다.
    public void Save(int remainingCount, long resetDay, int pendingSlot)
    {
        // 1단계: PlayerPrefs는 long을 못 받으므로 날짜 번호는 문자열로 바꿔 저장한다.
        PlayerPrefs.SetInt(_emailPrefix + RemainingCountKey, remainingCount);
        PlayerPrefs.SetString(_emailPrefix + ResetDayKey, resetDay.ToString(CultureInfo.InvariantCulture));
        PlayerPrefs.SetInt(_emailPrefix + PendingSlotKey, pendingSlot);

        // 2단계: 디스크에 쓴다.
        PlayerPrefs.Save();
    }

    // 룰렛 기록을 불러온다. 저장된 값이 없거나 깨졌으면 "초기화한 적 없음"과 "당첨 없음"으로 돌려준다.
    public void Load(out int remainingCount, out long resetDay, out int pendingSlot)
    {
        // 1단계: 남은 횟수를 읽는다. 없으면 0이다.
        remainingCount = PlayerPrefs.GetInt(_emailPrefix + RemainingCountKey, 0);

        // 2단계: 초기화 날짜 번호를 읽는다. 없거나 숫자로 읽을 수 없으면 초기화한 적 없음이다.
        string value = PlayerPrefs.GetString(_emailPrefix + ResetDayKey, string.Empty);
        if (!long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out resetDay))
        {
            resetDay = Roulette.NeverResetDay;
        }

        // 3단계: 지급 전 당첨 칸을 읽는다. 없으면 당첨 없음이다.
        pendingSlot = PlayerPrefs.GetInt(_emailPrefix + PendingSlotKey, Roulette.NoPendingSlot);
    }
}
