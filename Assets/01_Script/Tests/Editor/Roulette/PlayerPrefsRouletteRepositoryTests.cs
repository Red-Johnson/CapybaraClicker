using System;
using NUnit.Framework;
using UnityEngine;

// PlayerPrefsRouletteRepository가 이메일별로 룰렛 기록(남은 횟수, 초기화 날짜, 지급 전 당첨 칸)을 저장하고 불러오는지 확인하는 테스트.
public class PlayerPrefsRouletteRepositoryTests
{
    private const string EmailA = "tdd_roulette_a@test.com";
    private const string EmailB = "tdd_roulette_b@test.com";
    private const string EmailNever = "tdd_roulette_never@test.com";
    private const string RemainingCountKeySuffix = "_Roulette_RemainingCount";
    private const string ResetDayKeySuffix = "_Roulette_ResetDay";
    private const string PendingSlotKeySuffix = "_Roulette_PendingSlot";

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
            PlayerPrefs.DeleteKey(email + RemainingCountKeySuffix);
            PlayerPrefs.DeleteKey(email + ResetDayKeySuffix);
            PlayerPrefs.DeleteKey(email + PendingSlotKeySuffix);
        }
    }

    [Test]
    public void 저장한_이메일로_불러오면_저장한_값이_나온다()
    {
        // 준비: 남은 횟수 2, 초기화 날짜 12345, 당첨 칸 3을 저장한다.
        PlayerPrefsRouletteRepository repository = new PlayerPrefsRouletteRepository(EmailA);
        repository.Save(2, 12345, 3);

        // 실행: 같은 이메일로 불러온다.
        repository.Load(out int remainingCount, out long resetDay, out int pendingSlot);

        // 확인: 저장한 값이 나와야 한다.
        Assert.That(remainingCount, Is.EqualTo(2));
        Assert.That(resetDay, Is.EqualTo(12345));
        Assert.That(pendingSlot, Is.EqualTo(3));
    }

    [Test]
    public void 저장한_적_없는_이메일로_불러오면_초기화한_적_없음과_당첨_없음이_나온다()
    {
        // 준비: 저장한 적 없는 이메일의 저장소를 만든다.
        PlayerPrefsRouletteRepository repository = new PlayerPrefsRouletteRepository(EmailNever);

        // 실행: 불러온다.
        repository.Load(out int remainingCount, out long resetDay, out int pendingSlot);

        // 확인: 횟수 0, 초기화한 적 없음, 당첨 없음이 나와야 한다.
        Assert.That(remainingCount, Is.EqualTo(0));
        Assert.That(resetDay, Is.EqualTo(Roulette.NeverResetDay));
        Assert.That(pendingSlot, Is.EqualTo(Roulette.NoPendingSlot));
    }

    [Test]
    public void 이메일이_다르면_저장한_값이_섞이지_않는다()
    {
        // 준비: 두 이메일에 서로 다른 값을 저장한다.
        PlayerPrefsRouletteRepository repositoryA = new PlayerPrefsRouletteRepository(EmailA);
        PlayerPrefsRouletteRepository repositoryB = new PlayerPrefsRouletteRepository(EmailB);
        repositoryA.Save(1, 100, -1);
        repositoryB.Save(3, 200, 5);

        // 실행: 각각 불러온다.
        repositoryA.Load(out int countA, out long dayA, out int slotA);
        repositoryB.Load(out int countB, out long dayB, out int slotB);

        // 확인: 각자 저장한 값이 나와야 한다.
        Assert.That(countA, Is.EqualTo(1));
        Assert.That(dayA, Is.EqualTo(100));
        Assert.That(slotA, Is.EqualTo(-1));
        Assert.That(countB, Is.EqualTo(3));
        Assert.That(dayB, Is.EqualTo(200));
        Assert.That(slotB, Is.EqualTo(5));
    }

    [Test]
    public void 초기화_날짜_키에_숫자가_아닌_값이_저장돼_있으면_초기화한_적_없음이_나온다()
    {
        // 준비: 초기화 날짜 키에 숫자가 아닌 값을 직접 넣는다.
        PlayerPrefs.SetString(EmailA + ResetDayKeySuffix, "abc");
        PlayerPrefsRouletteRepository repository = new PlayerPrefsRouletteRepository(EmailA);

        // 실행: 불러온다.
        repository.Load(out int _, out long resetDay, out int _);

        // 확인: 초기화한 적 없음이 나와야 한다.
        Assert.That(resetDay, Is.EqualTo(Roulette.NeverResetDay));
    }

    [Test]
    public void int_범위를_넘는_초기화_날짜를_저장하고_불러오면_같은_값이_나온다()
    {
        // 준비: int 범위를 넘는 날짜 번호를 저장한다.
        PlayerPrefsRouletteRepository repository = new PlayerPrefsRouletteRepository(EmailA);
        long bigDay = (long)int.MaxValue + 10;
        repository.Save(0, bigDay, -1);

        // 실행·확인: 같은 값이 나와야 한다.
        repository.Load(out int _, out long resetDay, out int _);
        Assert.That(resetDay, Is.EqualTo(bigDay));
    }

    [Test]
    public void 같은_이메일에_다시_저장하면_나중_값이_나온다()
    {
        // 준비: 같은 이메일에 두 번 저장한다.
        PlayerPrefsRouletteRepository repository = new PlayerPrefsRouletteRepository(EmailA);
        repository.Save(3, 100, 2);
        repository.Save(2, 100, -1);

        // 실행·확인: 나중에 저장한 값이 나와야 한다.
        repository.Load(out int remainingCount, out long _, out int pendingSlot);
        Assert.That(remainingCount, Is.EqualTo(2));
        Assert.That(pendingSlot, Is.EqualTo(-1));
    }

    [Test]
    public void 이메일이_null이거나_비어_있으면_저장소를_만들_때_예외가_난다()
    {
        Assert.Throws<ArgumentException>(() => new PlayerPrefsRouletteRepository(null));
        Assert.Throws<ArgumentException>(() => new PlayerPrefsRouletteRepository(string.Empty));
    }
}
