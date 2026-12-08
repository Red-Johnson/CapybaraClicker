using System;
using NUnit.Framework;

// Attendance 엔티티가 정해 둔 출석 규칙대로 움직이는지 확인하는 테스트.
public class AttendanceTests
{
    // 한국 시간 2026-01-10 오전 5시 = UTC 2026-01-09 20시. 이 시각부터 "1월 10일" 날짜다.
    private static readonly DateTime DayStartUtc = new DateTime(2026, 1, 9, 20, 0, 0, DateTimeKind.Utc);

    private static long DayNumberAfter(int days)
    {
        return Attendance.GetDayNumber(DayStartUtc.AddDays(days));
    }

    [Test]
    public void 한국_시간_오전_5시_직전까지는_전날이다()
    {
        // 확인: 5시 1초 전과 5시 정각의 날짜 번호가 하루 차이여야 한다.
        long before = Attendance.GetDayNumber(DayStartUtc.AddSeconds(-1));
        long start = Attendance.GetDayNumber(DayStartUtc);
        Assert.That(start, Is.EqualTo(before + 1));
    }

    [Test]
    public void 같은_날_안에서는_날짜_번호가_같다()
    {
        // 확인: 오전 5시와 다음 날 오전 4시 59분 59초는 같은 날이다.
        long start = Attendance.GetDayNumber(DayStartUtc);
        long end = Attendance.GetDayNumber(DayStartUtc.AddDays(1).AddSeconds(-1));
        Assert.That(end, Is.EqualTo(start));
    }

    [Test]
    public void 처음에는_받을_수_있고_1일차다()
    {
        // 준비: 새 계정의 출석 기록을 만든다.
        Attendance attendance = new Attendance();

        // 확인: 오늘 받을 수 있고, 받을 일차는 1이다.
        Assert.That(attendance.CanClaim(DayNumberAfter(0)), Is.True);
        Assert.That(attendance.GetClaimableDay(), Is.EqualTo(1));
    }

    [Test]
    public void 받으면_같은_날에는_다시_받을_수_없다()
    {
        // 준비: 오늘 한 번 받는다.
        Attendance attendance = new Attendance();
        long today = DayNumberAfter(0);
        attendance.TryClaim(today, out _);

        // 확인: 같은 날 다시 받을 수 없고 기록이 그대로여야 한다.
        Assert.That(attendance.CanClaim(today), Is.False);
        Assert.That(attendance.TryClaim(today, out int claimedDay), Is.False);
        Assert.That(claimedDay, Is.EqualTo(0));
        Assert.That(attendance.ClaimedCount, Is.EqualTo(1));
    }

    [Test]
    public void 다음_날이_되면_다음_일차를_받는다()
    {
        // 준비: 첫날 받는다.
        Attendance attendance = new Attendance();
        attendance.TryClaim(DayNumberAfter(0), out _);

        // 실행: 다음 날 받는다.
        bool result = attendance.TryClaim(DayNumberAfter(1), out int claimedDay);

        // 확인: 2일차를 받는다.
        Assert.That(result, Is.True);
        Assert.That(claimedDay, Is.EqualTo(2));
        Assert.That(attendance.ClaimedCount, Is.EqualTo(2));
    }

    [Test]
    public void 며칠을_빠뜨려도_진행_일수는_유지된다()
    {
        // 준비: 첫날 받고 5일을 건너뛴다.
        Attendance attendance = new Attendance();
        attendance.TryClaim(DayNumberAfter(0), out _);

        // 실행: 6일 뒤에 받는다.
        attendance.TryClaim(DayNumberAfter(6), out int claimedDay);

        // 확인: 1일로 돌아가지 않고 2일차를 받는다.
        Assert.That(claimedDay, Is.EqualTo(2));
    }

    [Test]
    public void 일곱_일을_받은_다음_수령은_1일차부터_다시_시작한다()
    {
        // 준비: 7일을 연달아 받는다.
        Attendance attendance = new Attendance();
        for (int i = 0; i < Attendance.CycleLength; i++)
        {
            attendance.TryClaim(DayNumberAfter(i), out _);
        }

        // 실행: 다음 날 받는다.
        attendance.TryClaim(DayNumberAfter(Attendance.CycleLength), out int claimedDay);

        // 확인: 1일차를 받고 받은 칸 수가 1이어야 한다.
        Assert.That(claimedDay, Is.EqualTo(1));
        Assert.That(attendance.ClaimedCount, Is.EqualTo(1));
    }

    [Test]
    public void 일곱_일을_받은_날에는_일곱_칸이_모두_받음이다()
    {
        // 준비: 7일을 연달아 받는다.
        Attendance attendance = new Attendance();
        for (int i = 0; i < Attendance.CycleLength; i++)
        {
            attendance.TryClaim(DayNumberAfter(i), out _);
        }

        // 확인: 7일차를 받은 날에는 7칸이 모두 받음이다.
        Assert.That(attendance.GetDisplayedClaimedCount(DayNumberAfter(Attendance.CycleLength - 1)), Is.EqualTo(Attendance.CycleLength));
    }

    [Test]
    public void 일곱_일을_받은_뒤_새_날이_되면_화면은_빈_칸으로_시작한다()
    {
        // 준비: 7일을 연달아 받는다.
        Attendance attendance = new Attendance();
        for (int i = 0; i < Attendance.CycleLength; i++)
        {
            attendance.TryClaim(DayNumberAfter(i), out _);
        }

        // 확인: 다음 날에는 0칸이 받음이고 받을 일차는 1이다.
        long nextDay = DayNumberAfter(Attendance.CycleLength);
        Assert.That(attendance.GetDisplayedClaimedCount(nextDay), Is.EqualTo(0));
        Assert.That(attendance.GetClaimableDay(), Is.EqualTo(1));
    }

    [Test]
    public void 기기_시계를_과거로_돌리면_받을_수_없다()
    {
        // 준비: 둘째 날에 한 번 받는다.
        Attendance attendance = new Attendance();
        attendance.TryClaim(DayNumberAfter(1), out _);

        // 확인: 첫날로 시계를 돌려도 받을 수 없다.
        Assert.That(attendance.CanClaim(DayNumberAfter(0)), Is.False);
    }

    [Test]
    public void 범위를_벗어난_받은_칸_수는_만들_때_예외가_난다()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Attendance(-1, Attendance.NeverClaimedDay));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Attendance(Attendance.CycleLength + 1, Attendance.NeverClaimedDay));
    }

    [Test]
    public void 받은_칸_수_0과_7로_만들면_예외_없이_그_값이_된다()
    {
        // 실행: 경계 값 0과 7로 만든다.
        Attendance zero = new Attendance(0, Attendance.NeverClaimedDay);
        Attendance seven = new Attendance(7, Attendance.NeverClaimedDay);

        // 확인: 받은 칸 수가 각각 0과 7이다.
        Assert.That(zero.ClaimedCount, Is.EqualTo(0));
        Assert.That(seven.ClaimedCount, Is.EqualTo(7));
    }

    [Test]
    public void 받은_칸_수_음수_1로_만들면_범위_예외가_난다()
    {
        // 실행·확인: ArgumentOutOfRangeException이 나야 한다.
        Assert.Throws<ArgumentOutOfRangeException>(() => new Attendance(-1, Attendance.NeverClaimedDay));
    }

    [Test]
    public void 받은_칸_수_8로_만들면_범위_예외가_난다()
    {
        // 실행·확인: ArgumentOutOfRangeException이 나야 한다.
        Assert.Throws<ArgumentOutOfRangeException>(() => new Attendance(8, Attendance.NeverClaimedDay));
    }

    [Test]
    public void 유효하지_않은_날짜_번호는_만들_때_예외가_난다()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Attendance(0, Attendance.NeverClaimedDay - 1));
    }

    [Test]
    public void 받은_적_없는_기록에_오늘_날짜_번호를_주면_받을_수_있다()
    {
        // 준비: 받은 적 없는 기록을 만든다.
        Attendance attendance = new Attendance();

        // 확인: 오늘 받을 수 있어야 한다.
        Assert.That(attendance.CanClaim(DayNumberAfter(0)), Is.True);
    }

    [Test]
    public void 받은_적_없는_기록이면_받을_일차는_1이다()
    {
        // 준비: 받은 적 없는 기록을 만든다.
        Attendance attendance = new Attendance();

        // 확인: 받을 일차는 1이다.
        Assert.That(attendance.GetClaimableDay(), Is.EqualTo(1));
    }

    [Test]
    public void 받은_적_없는_기록이_오늘_수령하면_성공하고_일차는_1이다()
    {
        // 준비: 받은 적 없는 기록을 만든다.
        Attendance attendance = new Attendance();

        // 실행: 오늘 수령한다.
        bool result = attendance.TryClaim(DayNumberAfter(0), out int claimedDay);

        // 확인: 성공하고 1일차를 받는다.
        Assert.That(result, Is.True);
        Assert.That(claimedDay, Is.EqualTo(1));
    }

    [Test]
    public void 받은_적_없는_기록이_오늘_수령하면_받은_칸_수는_1이고_마지막_수령일은_오늘이다()
    {
        // 준비: 받은 적 없는 기록을 만든다.
        Attendance attendance = new Attendance();
        long today = DayNumberAfter(0);

        // 실행: 오늘 수령한다.
        attendance.TryClaim(today, out _);

        // 확인: 받은 칸 수는 1, 마지막 수령일은 오늘 날짜 번호다.
        Assert.That(attendance.ClaimedCount, Is.EqualTo(1));
        Assert.That(attendance.LastClaimDay, Is.EqualTo(today));
    }

    [Test]
    public void 한국_시간_4시_59분_59초와_5시_정각이면_5시_정각의_번호가_하루_크다()
    {
        // 실행: 한국 시간 4시 59분 59초(UTC 20시 1초 전)와 5시 정각의 번호를 구한다.
        long beforeFive = Attendance.GetDayNumber(DayStartUtc.AddSeconds(-1));
        long five = Attendance.GetDayNumber(DayStartUtc);

        // 확인: 5시 정각의 번호가 하루 큰 값이다.
        Assert.That(five, Is.EqualTo(beforeFive + 1));
    }

    [Test]
    public void 한국_시간_오전_5시와_다음_날_오전_4시_59분_59초이면_두_번호가_같다()
    {
        // 실행: 오전 5시와 다음 날 오전 4시 59분 59초의 번호를 구한다.
        long five = Attendance.GetDayNumber(DayStartUtc);
        long nextDayBeforeFive = Attendance.GetDayNumber(DayStartUtc.AddDays(1).AddSeconds(-1));

        // 확인: 두 번호가 같아야 한다.
        Assert.That(nextDayBeforeFive, Is.EqualTo(five));
    }

    [Test]
    public void 마지막_수령일이_10이고_오늘이_10이면_받을_수_없다()
    {
        // 준비: 마지막 수령일이 10인 기록을 만든다.
        Attendance attendance = new Attendance(1, 10);

        // 확인: 같은 날이므로 받을 수 없다.
        Assert.That(attendance.CanClaim(10), Is.False);
    }

    [Test]
    public void 마지막_수령일이_10이고_오늘이_11이면_받을_수_있다()
    {
        // 준비: 마지막 수령일이 10인 기록을 만든다.
        Attendance attendance = new Attendance(1, 10);

        // 확인: 하루 뒤이므로 받을 수 있다.
        Assert.That(attendance.CanClaim(11), Is.True);
    }

    [Test]
    public void 오늘_이미_수령한_기록이_같은_날_다시_수령하면_실패하고_일차는_0이다()
    {
        // 준비: 오늘 한 번 수령한다.
        Attendance attendance = new Attendance();
        long today = DayNumberAfter(0);
        attendance.TryClaim(today, out _);

        // 실행: 같은 날 다시 수령한다.
        bool result = attendance.TryClaim(today, out int claimedDay);

        // 확인: 실패하고 일차는 0이다.
        Assert.That(result, Is.False);
        Assert.That(claimedDay, Is.EqualTo(0));
    }

    [Test]
    public void 오늘_이미_수령한_기록이_같은_날_다시_수령해도_받은_칸_수는_1_그대로다()
    {
        // 준비: 오늘 한 번 수령한다.
        Attendance attendance = new Attendance();
        long today = DayNumberAfter(0);
        attendance.TryClaim(today, out _);

        // 실행: 같은 날 다시 수령한다.
        attendance.TryClaim(today, out _);

        // 확인: 받은 칸 수는 1 그대로다.
        Assert.That(attendance.ClaimedCount, Is.EqualTo(1));
    }

    [Test]
    public void 마지막_수령일이_11이고_오늘이_10이면_받을_수_없다()
    {
        // 준비: 마지막 수령일이 11인 기록을 만든다.
        Attendance attendance = new Attendance(1, 11);

        // 확인: 기기 시계를 과거로 돌린 상태이므로 받을 수 없다.
        Assert.That(attendance.CanClaim(10), Is.False);
    }

    [Test]
    public void 마지막_수령일이_11이고_오늘이_10이면_수령은_실패하고_기록은_그대로다()
    {
        // 준비: 마지막 수령일이 11인 기록을 만든다.
        Attendance attendance = new Attendance(1, 11);

        // 실행: 하루 전 날짜로 수령한다.
        bool result = attendance.TryClaim(10, out int claimedDay);

        // 확인: 실패하고 받은 칸 수와 마지막 수령일은 그대로다.
        Assert.That(result, Is.False);
        Assert.That(claimedDay, Is.EqualTo(0));
        Assert.That(attendance.ClaimedCount, Is.EqualTo(1));
        Assert.That(attendance.LastClaimDay, Is.EqualTo(11));
    }

    [Test]
    public void 마지막_수령일이_10이고_받은_칸_수가_1인_기록이_날짜_번호_11로_수령하면_성공하고_2일차와_칸_수_2다()
    {
        // 준비: 마지막 수령일 10, 받은 칸 수 1인 기록을 만든다.
        Attendance attendance = new Attendance(1, 10);

        // 실행: 날짜 번호 11로 수령한다.
        bool result = attendance.TryClaim(11, out int claimedDay);

        // 확인: 성공하고 2일차, 받은 칸 수 2다.
        Assert.That(result, Is.True);
        Assert.That(claimedDay, Is.EqualTo(2));
        Assert.That(attendance.ClaimedCount, Is.EqualTo(2));
    }

    [Test]
    public void 받은_칸_수가_3이면_받을_일차는_4다()
    {
        // 준비: 받은 칸 수 3인 기록을 만든다.
        Attendance attendance = new Attendance(3, 10);

        // 확인: 받을 일차는 4다.
        Assert.That(attendance.GetClaimableDay(), Is.EqualTo(4));
    }

    [Test]
    public void 받은_칸_수가_2이고_마지막_수령일이_10일_때_오늘이_11이면_화면_칸_수는_2다()
    {
        // 준비: 받은 칸 수 2, 마지막 수령일 10인 기록을 만든다.
        Attendance attendance = new Attendance(2, 10);

        // 확인: 화면 칸 수는 2다.
        Assert.That(attendance.GetDisplayedClaimedCount(11), Is.EqualTo(2));
    }

    [Test]
    public void 일곱_일을_연달아_수령한_기록이_다음_날_수령하면_1일차이고_칸_수는_1이다()
    {
        // 준비: 마지막 수령일 16, 받은 칸 수 7인 기록(날짜 번호 10~16 연속 수령)을 만든다.
        Attendance attendance = new Attendance(7, 16);

        // 실행: 다음 날 수령한다.
        bool result = attendance.TryClaim(17, out int claimedDay);

        // 확인: 성공하고 1일차, 받은 칸 수 1이다.
        Assert.That(result, Is.True);
        Assert.That(claimedDay, Is.EqualTo(1));
        Assert.That(attendance.ClaimedCount, Is.EqualTo(1));
    }

    [Test]
    public void 마지막_수령일이_10이고_받은_칸_수가_1인_기록이_6일_뒤인_16으로_수령하면_2일차다()
    {
        // 준비: 마지막 수령일 10, 받은 칸 수 1인 기록을 만든다.
        Attendance attendance = new Attendance(1, 10);

        // 실행: 6일 뒤인 16으로 수령한다.
        attendance.TryClaim(16, out int claimedDay);

        // 확인: 2일차를 받는다.
        Assert.That(claimedDay, Is.EqualTo(2));
    }

    [Test]
    public void 받은_칸_수가_6이고_마지막_수령일이_10인_기록이_11로_수령하면_7일차이고_칸_수는_7이다()
    {
        // 준비: 받은 칸 수 6, 마지막 수령일 10인 기록을 만든다.
        Attendance attendance = new Attendance(6, 10);

        // 실행: 11로 수령한다.
        attendance.TryClaim(11, out int claimedDay);

        // 확인: 7일차이고 받은 칸 수는 7이다.
        Assert.That(claimedDay, Is.EqualTo(7));
        Assert.That(attendance.ClaimedCount, Is.EqualTo(7));
    }

    [Test]
    public void 받은_칸_수가_7이면_받을_일차는_1이다()
    {
        // 준비: 받은 칸 수 7인 기록을 만든다.
        Attendance attendance = new Attendance(7, 10);

        // 확인: 받을 일차는 1이다.
        Assert.That(attendance.GetClaimableDay(), Is.EqualTo(1));
    }

    [Test]
    public void 받은_칸_수가_7이고_마지막_수령일이_10일_때_오늘이_10이면_화면_칸_수는_7이다()
    {
        // 준비: 받은 칸 수 7, 마지막 수령일 10인 기록을 만든다.
        Attendance attendance = new Attendance(7, 10);

        // 확인: 화면 칸 수는 7이다.
        Assert.That(attendance.GetDisplayedClaimedCount(10), Is.EqualTo(7));
    }

    [Test]
    public void 받은_칸_수가_7이고_마지막_수령일이_10일_때_오늘이_11이면_화면_칸_수는_0이다()
    {
        // 준비: 받은 칸 수 7, 마지막 수령일 10인 기록을 만든다.
        Attendance attendance = new Attendance(7, 10);

        // 확인: 화면 칸 수는 0이다.
        Assert.That(attendance.GetDisplayedClaimedCount(11), Is.EqualTo(0));
    }

    [Test]
    public void 받은_칸_수가_6이고_마지막_수령일이_10일_때_오늘이_11이면_화면_칸_수는_6이다()
    {
        // 준비: 받은 칸 수 6, 마지막 수령일 10인 기록을 만든다.
        Attendance attendance = new Attendance(6, 10);

        // 확인: 화면 칸 수는 6이다.
        Assert.That(attendance.GetDisplayedClaimedCount(11), Is.EqualTo(6));
    }

    [Test]
    public void 받은_칸_수가_7이고_마지막_수령일이_11일_때_오늘이_10이면_화면_칸_수는_7이다()
    {
        // 준비: 받은 칸 수 7, 마지막 수령일 11인 기록을 만든다.
        Attendance attendance = new Attendance(7, 11);

        // 확인: 시계를 과거로 돌렸어도 화면 칸 수는 7이다.
        Assert.That(attendance.GetDisplayedClaimedCount(10), Is.EqualTo(7));
    }

    [Test]
    public void 받은_칸_수가_7이고_마지막_수령일이_10인_기록이_같은_날_10으로_수령하면_실패하고_칸_수는_7_그대로다()
    {
        // 준비: 받은 칸 수 7, 마지막 수령일 10인 기록을 만든다.
        Attendance attendance = new Attendance(7, 10);

        // 실행: 같은 날 10으로 수령한다.
        bool result = attendance.TryClaim(10, out _);

        // 확인: 실패하고 받은 칸 수는 7 그대로다.
        Assert.That(result, Is.False);
        Assert.That(attendance.ClaimedCount, Is.EqualTo(7));
    }
}
