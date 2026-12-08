using System;
using NUnit.Framework;
using UnityEngine;

// PlayerPrefsAttendanceRepository가 이메일별로 출석 기록을 저장하고 불러오는지 확인하는 테스트.
public class PlayerPrefsAttendanceRepositoryTests
{
    private const string EmailA = "tdd_a@test.com";
    private const string EmailB = "tdd_b@test.com";
    private const string EmailNever = "tdd_never@test.com";
    private const string ClaimedCountKeySuffix = "_Attendance_ClaimedCount";
    private const string LastClaimDayKeySuffix = "_Attendance_LastClaimDay";

    private static readonly string[] TestEmails = { EmailA, EmailB, EmailNever };

    [SetUp]
    public void SetUp()
    {
        // 준비: 테스트용 이메일의 저장 값을 지운다.
        DeleteTestKeys();
    }

    [TearDown]
    public void TearDown()
    {
        // 정리: 테스트가 남긴 저장 값을 지운다.
        DeleteTestKeys();
    }

    // 테스트용 이메일의 키를 모두 지운다.
    private static void DeleteTestKeys()
    {
        foreach (string email in TestEmails)
        {
            PlayerPrefs.DeleteKey(email + ClaimedCountKeySuffix);
            PlayerPrefs.DeleteKey(email + LastClaimDayKeySuffix);
        }
    }

    [Test]
    public void 저장한_이메일로_불러오면_저장한_값이_나온다()
    {
        // 준비: 3과 12345를 저장한다.
        PlayerPrefsAttendanceRepository repository = new PlayerPrefsAttendanceRepository(EmailA);
        repository.Save(3, 12345);

        // 실행: 같은 이메일로 불러온다.
        repository.Load(out int claimedCount, out long lastClaimDay);

        // 확인: 저장한 값이 나와야 한다.
        Assert.That(claimedCount, Is.EqualTo(3));
        Assert.That(lastClaimDay, Is.EqualTo(12345));
    }

    [Test]
    public void 이메일이_다르면_저장한_값이_섞이지_않는다()
    {
        // 준비: 두 이메일에 서로 다른 값을 저장한다.
        PlayerPrefsAttendanceRepository repositoryA = new PlayerPrefsAttendanceRepository(EmailA);
        PlayerPrefsAttendanceRepository repositoryB = new PlayerPrefsAttendanceRepository(EmailB);
        repositoryA.Save(2, 100);
        repositoryB.Save(5, 200);

        // 실행: 각각 불러온다.
        repositoryA.Load(out int countA, out long dayA);
        repositoryB.Load(out int countB, out long dayB);

        // 확인: 각자 저장한 값이 나와야 한다.
        Assert.That(countA, Is.EqualTo(2));
        Assert.That(dayA, Is.EqualTo(100));
        Assert.That(countB, Is.EqualTo(5));
        Assert.That(dayB, Is.EqualTo(200));
    }

    [Test]
    public void 같은_이메일에_다시_저장하면_나중_값이_나온다()
    {
        // 준비: 같은 이메일에 두 번 저장한다.
        PlayerPrefsAttendanceRepository repository = new PlayerPrefsAttendanceRepository(EmailA);
        repository.Save(1, 10);
        repository.Save(2, 11);

        // 실행: 불러온다.
        repository.Load(out int claimedCount, out long lastClaimDay);

        // 확인: 나중 값이 나와야 한다.
        Assert.That(claimedCount, Is.EqualTo(2));
        Assert.That(lastClaimDay, Is.EqualTo(11));
    }

    [Test]
    public void 받은_칸_수_0과_받은_적_없음_날짜를_저장하고_불러오면_같은_값이_나온다()
    {
        // 준비: 0과 NeverClaimedDay를 저장한다.
        PlayerPrefsAttendanceRepository repository = new PlayerPrefsAttendanceRepository(EmailA);
        repository.Save(0, Attendance.NeverClaimedDay);

        // 실행: 불러온다.
        repository.Load(out int claimedCount, out long lastClaimDay);

        // 확인: 저장한 값이 나와야 한다.
        Assert.That(claimedCount, Is.EqualTo(0));
        Assert.That(lastClaimDay, Is.EqualTo(Attendance.NeverClaimedDay));
    }

    [Test]
    public void 받은_칸_수_7을_저장하고_불러오면_7이_나온다()
    {
        // 준비: 7을 저장한다.
        PlayerPrefsAttendanceRepository repository = new PlayerPrefsAttendanceRepository(EmailA);
        repository.Save(7, 10);

        // 실행: 불러온다.
        repository.Load(out int claimedCount, out _);

        // 확인: 7이 나와야 한다.
        Assert.That(claimedCount, Is.EqualTo(7));
    }

    [Test]
    public void int_범위를_넘는_날짜_번호를_저장하고_불러오면_같은_값이_나온다()
    {
        // 준비: int 범위를 넘는 날짜 번호를 저장한다.
        const long bigDay = 3000000000;
        PlayerPrefsAttendanceRepository repository = new PlayerPrefsAttendanceRepository(EmailA);
        repository.Save(1, bigDay);

        // 실행: 불러온다.
        repository.Load(out _, out long lastClaimDay);

        // 확인: 같은 값이 나와야 한다.
        Assert.That(lastClaimDay, Is.EqualTo(bigDay));
    }

    [Test]
    public void 이메일이_null이면_저장소를_만들_때_예외가_난다()
    {
        // 실행·확인: ArgumentException이 나야 한다.
        Assert.Throws<ArgumentException>(() => new PlayerPrefsAttendanceRepository(null));
    }

    [Test]
    public void 이메일이_빈_문자열이면_저장소를_만들_때_예외가_난다()
    {
        // 실행·확인: ArgumentException이 나야 한다.
        Assert.Throws<ArgumentException>(() => new PlayerPrefsAttendanceRepository(string.Empty));
    }

    [Test]
    public void 저장한_적_없는_이메일로_불러오면_0과_받은_적_없음이_나온다()
    {
        // 준비: 저장한 적 없는 이메일의 저장소를 만든다.
        PlayerPrefsAttendanceRepository repository = new PlayerPrefsAttendanceRepository(EmailNever);

        // 실행: 불러온다.
        repository.Load(out int claimedCount, out long lastClaimDay);

        // 확인: 0과 NeverClaimedDay가 나와야 한다.
        Assert.That(claimedCount, Is.EqualTo(0));
        Assert.That(lastClaimDay, Is.EqualTo(Attendance.NeverClaimedDay));
    }

    [Test]
    public void 날짜_번호_키에_숫자가_아닌_값이_저장돼_있으면_받은_적_없음이_나온다()
    {
        // 준비: 날짜 번호 키에 "abc"를 직접 저장한다.
        PlayerPrefs.SetString(EmailA + LastClaimDayKeySuffix, "abc");
        PlayerPrefsAttendanceRepository repository = new PlayerPrefsAttendanceRepository(EmailA);

        // 실행: 불러온다.
        repository.Load(out _, out long lastClaimDay);

        // 확인: NeverClaimedDay가 나와야 한다.
        Assert.That(lastClaimDay, Is.EqualTo(Attendance.NeverClaimedDay));
    }
}
