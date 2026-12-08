using System;

// 한 계정의 출석 기록(이번 순환에서 받은 칸 수, 마지막으로 받은 날짜 번호)과 수령 규칙을 가진 엔티티
public class Attendance
{
    // 보상 칸 수. 7일을 받으면 다음 수령부터 1일차로 돌아간다.
    public const int CycleLength = 7;

    // 한 번도 받지 않았을 때의 날짜 번호. 실제 날짜 번호는 항상 이보다 크다.
    public const long NeverClaimedDay = -1;

    // 날짜가 바뀌는 기준: 한국 시간(UTC+9) 오전 5시. UTC로는 오전 20시이므로 UTC에 4시간을 더한 날짜로 센다.
    private const int KstOffsetHours = 9;
    private const int ResetHour = 5;

    private int _claimedCount;
    private long _lastClaimDay;

    // 이번 순환에서 받은 칸 수 (0~7)
    public int ClaimedCount => _claimedCount;

    // 마지막으로 받은 날짜 번호. 받은 적이 없으면 NeverClaimedDay다.
    public long LastClaimDay => _lastClaimDay;

    // 저장된 값으로 만든다. 범위를 벗어난 값이면 예외를 던진다.
    public Attendance(int claimedCount = 0, long lastClaimDay = NeverClaimedDay)
    {
        // 1단계: 받은 칸 수가 0~7인지 확인한다.
        if (claimedCount < 0 || claimedCount > CycleLength)
        {
            throw new ArgumentOutOfRangeException(nameof(claimedCount), claimedCount, $"받은 칸 수는 0부터 {CycleLength}까지여야 합니다.");
        }

        // 2단계: 날짜 번호가 유효한지 확인한다.
        if (lastClaimDay < NeverClaimedDay)
        {
            throw new ArgumentOutOfRangeException(nameof(lastClaimDay), lastClaimDay, "날짜 번호가 유효하지 않습니다.");
        }

        _claimedCount = claimedCount;
        _lastClaimDay = lastClaimDay;
    }

    // 시각(UTC)을 한국 시간 오전 5시 기준 날짜 번호로 바꾼다. 같은 날이면 같은 번호다.
    public static long GetDayNumber(DateTime utcNow)
    {
        return utcNow.AddHours(KstOffsetHours - ResetHour).Ticks / TimeSpan.TicksPerDay;
    }

    // 오늘 받을 수 있는지 답한다. 마지막으로 받은 날보다 뒤여야 하므로, 기기 시계를 과거로 돌려도 받을 수 없다.
    public bool CanClaim(long today)
    {
        return today > _lastClaimDay;
    }

    // 지금 받을 보상의 일차(1~7)를 돌려준다. 7일을 모두 받았으면 1일차다.
    public int GetClaimableDay()
    {
        return _claimedCount >= CycleLength ? 1 : _claimedCount + 1;
    }

    // 화면에 "받음"으로 그릴 칸 수를 돌려준다. 7일을 받은 뒤 새 날이 되면 새 순환이므로 0칸이다.
    public int GetDisplayedClaimedCount(long today)
    {
        return _claimedCount >= CycleLength && CanClaim(today) ? 0 : _claimedCount;
    }

    // 오늘 보상을 받는다. 이미 받았으면 바꾸지 않고 false를 돌려준다.
    public bool TryClaim(long today, out int claimedDay)
    {
        // 1단계: 오늘 받을 수 없으면 실패한다.
        if (!CanClaim(today))
        {
            claimedDay = 0;
            return false;
        }

        // 2단계: 7일을 모두 받은 상태면 새 순환을 시작한다.
        claimedDay = GetClaimableDay();
        if (_claimedCount >= CycleLength)
        {
            _claimedCount = 0;
        }

        // 3단계: 칸 수와 받은 날짜를 기록한다.
        _claimedCount++;
        _lastClaimDay = today;
        return true;
    }
}
