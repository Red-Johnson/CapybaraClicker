using System;
using NUnit.Framework;

// Roulette 엔티티의 남은 횟수와 지급 전 당첨 기록 규칙이 정해 둔 대로 움직이는지 확인하는 테스트.
public class RouletteTests
{
    [Test]
    public void 새_기록이면_돌릴_수_있고_남은_횟수는_하루_횟수다()
    {
        // 준비: 하루 횟수 3으로 새 기록을 만든다.
        Roulette roulette = new Roulette(3);

        // 실행·확인: 돌릴 수 있고 남은 횟수는 3이며 지급 전 당첨은 없다.
        Assert.IsTrue(roulette.CanSpin);
        Assert.AreEqual(3, roulette.RemainingCount);
        Assert.AreEqual(Roulette.NoPendingSlot, roulette.PendingSlot);
    }

    [Test]
    public void 칸_2로_돌리면_성공하고_남은_횟수가_줄고_당첨_칸이_기록된다()
    {
        // 준비: 남은 횟수 3인 기록을 만든다.
        Roulette roulette = new Roulette(3);

        // 실행: 칸 2로 돌린다.
        bool spun = roulette.TrySpin(2);

        // 확인: 성공하고 남은 횟수가 2, 지급 전 당첨 칸이 2다.
        Assert.IsTrue(spun);
        Assert.AreEqual(2, roulette.RemainingCount);
        Assert.AreEqual(2, roulette.PendingSlot);
    }

    [Test]
    public void 남은_횟수가_0이면_돌리기가_실패하고_기록은_그대로다()
    {
        // 준비: 남은 횟수 0인 기록을 만든다.
        Roulette roulette = new Roulette(0);

        // 실행: 돌린다.
        bool spun = roulette.TrySpin(1);

        // 확인: 실패하고 기록은 그대로다.
        Assert.IsFalse(roulette.CanSpin);
        Assert.IsFalse(spun);
        Assert.AreEqual(0, roulette.RemainingCount);
        Assert.AreEqual(Roulette.NoPendingSlot, roulette.PendingSlot);
    }

    [Test]
    public void 지급_전_당첨이_남아_있으면_다시_돌리기가_실패하고_기록은_그대로다()
    {
        // 준비: 남은 횟수 2, 지급 전 당첨 칸 4인 기록을 만든다.
        Roulette roulette = new Roulette(2, 4);

        // 실행: 다시 돌린다.
        bool spun = roulette.TrySpin(1);

        // 확인: 실패하고 횟수와 당첨 칸이 그대로다.
        Assert.IsFalse(roulette.CanSpin);
        Assert.IsFalse(spun);
        Assert.AreEqual(2, roulette.RemainingCount);
        Assert.AreEqual(4, roulette.PendingSlot);
    }

    [Test]
    public void 당첨을_지우면_그_칸을_돌려주고_한_번_더_지우면_실패한다()
    {
        // 준비: 지급 전 당첨이 칸 2인 기록을 만든다.
        Roulette roulette = new Roulette(1, 2);

        // 실행: 당첨을 지운다.
        bool first = roulette.TryClaimPending(out int slot);

        // 확인: 칸 2를 돌려주고 당첨이 비워진다. 횟수는 그대로다.
        Assert.IsTrue(first);
        Assert.AreEqual(2, slot);
        Assert.AreEqual(Roulette.NoPendingSlot, roulette.PendingSlot);
        Assert.AreEqual(1, roulette.RemainingCount);

        // 실행·확인: 한 번 더 지우면 실패한다.
        Assert.IsFalse(roulette.TryClaimPending(out int again));
        Assert.AreEqual(Roulette.NoPendingSlot, again);
    }

    [Test]
    public void 당첨을_지운_뒤에는_횟수가_남았으면_다시_돌릴_수_있다()
    {
        // 준비: 남은 횟수 1, 지급 전 당첨 칸 0인 기록에서 당첨을 지운다.
        Roulette roulette = new Roulette(1, 0);
        roulette.TryClaimPending(out int _);

        // 실행·확인: 다시 돌릴 수 있다.
        Assert.IsTrue(roulette.CanSpin);
        Assert.IsTrue(roulette.TrySpin(5));
        Assert.AreEqual(0, roulette.RemainingCount);
        Assert.AreEqual(5, roulette.PendingSlot);
    }

    [Test]
    public void 마지막_한_번을_돌리면_성공하고_당첨을_지운_뒤에는_돌릴_수_없다()
    {
        // 준비: 남은 횟수 1인 기록을 만든다.
        Roulette roulette = new Roulette(1);

        // 실행: 칸 0으로 돌린다.
        bool spun = roulette.TrySpin(0);

        // 확인: 성공하고 남은 횟수 0, 당첨 칸 0이다.
        Assert.IsTrue(spun);
        Assert.AreEqual(0, roulette.RemainingCount);
        Assert.AreEqual(0, roulette.PendingSlot);

        // 실행·확인: 당첨을 지워도 횟수가 없어 더 돌릴 수 없다.
        roulette.TryClaimPending(out int _);
        Assert.IsFalse(roulette.CanSpin);
    }

    [Test]
    public void 초기화한_적_없는_기록을_오늘로_초기화하면_횟수가_채워지고_초기화_날짜가_오늘이_된다()
    {
        // 준비: 초기화한 적 없고 남은 횟수 0인 기록을 만든다.
        Roulette roulette = new Roulette(0);

        // 실행: 오늘(날짜 번호 100)로 하루 횟수 3만큼 초기화한다.
        bool reset = roulette.TryReset(100, 3);

        // 확인: 초기화되어 남은 횟수가 3, 초기화 날짜가 100이다.
        Assert.IsTrue(reset);
        Assert.AreEqual(3, roulette.RemainingCount);
        Assert.AreEqual(100, roulette.ResetDay);
    }

    [Test]
    public void 새_기록의_초기화_날짜는_없음이다()
    {
        Assert.AreEqual(Roulette.NeverResetDay, new Roulette(3).ResetDay);
    }

    [Test]
    public void 오늘_초기화한_기록이_같은_날_다시_초기화하면_횟수가_그대로다()
    {
        // 준비: 오늘 초기화한 뒤 1회 쓴 기록을 만든다.
        Roulette roulette = new Roulette(0);
        roulette.TryReset(100, 3);
        roulette.TrySpin(1);
        roulette.TryClaimPending(out int _);

        // 실행: 같은 날 다시 초기화한다.
        bool reset = roulette.TryReset(100, 3);

        // 확인: 초기화되지 않고 남은 횟수는 2 그대로다.
        Assert.IsFalse(reset);
        Assert.AreEqual(2, roulette.RemainingCount);
        Assert.AreEqual(100, roulette.ResetDay);
    }

    [Test]
    public void 어제_초기화하고_횟수를_모두_쓴_기록을_오늘로_초기화하면_횟수가_채워진다()
    {
        // 준비: 어제(99) 초기화하고 횟수를 모두 쓴 기록을 만든다.
        Roulette roulette = new Roulette(0, Roulette.NoPendingSlot, 99);

        // 실행: 오늘(100)로 초기화한다.
        bool reset = roulette.TryReset(100, 3);

        // 확인: 횟수가 3으로 채워지고 초기화 날짜가 100이 된다.
        Assert.IsTrue(reset);
        Assert.AreEqual(3, roulette.RemainingCount);
        Assert.AreEqual(100, roulette.ResetDay);
    }

    [Test]
    public void 초기화_날짜가_오늘보다_뒤인_기록은_초기화해도_바뀌지_않는다()
    {
        // 준비: 초기화 날짜가 101인 기록을 오늘 100(시계를 과거로 돌린 상태)에 초기화한다.
        Roulette roulette = new Roulette(0, Roulette.NoPendingSlot, 101);

        // 실행.
        bool reset = roulette.TryReset(100, 3);

        // 확인: 초기화되지 않고 횟수와 초기화 날짜가 그대로다.
        Assert.IsFalse(reset);
        Assert.AreEqual(0, roulette.RemainingCount);
        Assert.AreEqual(101, roulette.ResetDay);
    }

    [Test]
    public void 지급_전_당첨이_남은_기록을_새_날로_초기화해도_당첨은_그대로다()
    {
        // 준비: 어제 초기화했고 지급 전 당첨 칸 4가 남은 기록을 만든다.
        Roulette roulette = new Roulette(0, 4, 99);

        // 실행: 새 날로 초기화한다.
        bool reset = roulette.TryReset(100, 3);

        // 확인: 횟수는 채워지지만 당첨 칸은 그대로다.
        Assert.IsTrue(reset);
        Assert.AreEqual(3, roulette.RemainingCount);
        Assert.AreEqual(4, roulette.PendingSlot);
    }

    [Test]
    public void 하루_횟수가_늘어난_표로_같은_날_초기화해도_횟수가_늘지_않는다()
    {
        // 준비: 오늘 초기화하고 남은 횟수가 3인 기록을 만든다.
        Roulette roulette = new Roulette(3, Roulette.NoPendingSlot, 100);

        // 실행: 하루 횟수가 5로 바뀐 표로 같은 날 초기화한다.
        bool reset = roulette.TryReset(100, 5);

        // 확인: 늘지 않고 3 그대로다.
        Assert.IsFalse(reset);
        Assert.AreEqual(3, roulette.RemainingCount);
    }

    [Test]
    public void 남은_횟수가_있고_오늘_초기화한_기록은_돌릴_수_있다고_읽힌다()
    {
        Roulette roulette = new Roulette(2, Roulette.NoPendingSlot, 100);
        Assert.IsTrue(roulette.CanSpinOn(100));
    }

    [Test]
    public void 오늘_초기화하고_횟수를_모두_쓴_기록은_돌릴_수_없다고_읽힌다()
    {
        Roulette roulette = new Roulette(0, Roulette.NoPendingSlot, 100);
        Assert.IsFalse(roulette.CanSpinOn(100));
    }

    [Test]
    public void 어제_초기화하고_횟수를_모두_쓴_기록은_새_날이라_돌릴_수_있다고_읽힌다()
    {
        Roulette roulette = new Roulette(0, Roulette.NoPendingSlot, 99);
        Assert.IsTrue(roulette.CanSpinOn(100));
    }

    [Test]
    public void 초기화_날짜가_오늘보다_뒤이고_횟수가_0인_기록은_돌릴_수_없다고_읽힌다()
    {
        Roulette roulette = new Roulette(0, Roulette.NoPendingSlot, 101);
        Assert.IsFalse(roulette.CanSpinOn(100));
    }

    [Test]
    public void 초기화한_적_없는_기록은_돌릴_수_있다고_읽힌다()
    {
        Roulette roulette = new Roulette(0);
        Assert.IsTrue(roulette.CanSpinOn(100));
    }

    [Test]
    public void 남은_횟수가_정확히_1이고_오늘_초기화한_기록은_돌릴_수_있다고_읽힌다()
    {
        Roulette roulette = new Roulette(1, Roulette.NoPendingSlot, 100);
        Assert.IsTrue(roulette.CanSpinOn(100));
    }

    [Test]
    public void 돌릴_수_있는지_읽어도_기록은_바뀌지_않는다()
    {
        // 준비: 어제 초기화한 기록, 오늘 초기화한 기록, 오늘 다 쓴 기록, 시계를 과거로 돌린 기록을 만든다.
        Roulette expired = new Roulette(0, 3, 99);
        Roulette sameDay = new Roulette(1, Roulette.NoPendingSlot, 100);
        Roulette usedUp = new Roulette(0, Roulette.NoPendingSlot, 100);
        Roulette rewound = new Roulette(0, Roulette.NoPendingSlot, 101);

        // 실행: 모두 오늘(100)로 읽는다.
        expired.CanSpinOn(100);
        sameDay.CanSpinOn(100);
        usedUp.CanSpinOn(100);
        rewound.CanSpinOn(100);

        // 확인: 남은 횟수, 초기화 날짜, 당첨 칸이 모두 그대로다.
        Assert.AreEqual(0, expired.RemainingCount);
        Assert.AreEqual(99, expired.ResetDay);
        Assert.AreEqual(3, expired.PendingSlot);
        Assert.AreEqual(1, sameDay.RemainingCount);
        Assert.AreEqual(100, sameDay.ResetDay);
        Assert.AreEqual(Roulette.NoPendingSlot, sameDay.PendingSlot);
        Assert.AreEqual(0, usedUp.RemainingCount);
        Assert.AreEqual(100, usedUp.ResetDay);
        Assert.AreEqual(Roulette.NoPendingSlot, usedUp.PendingSlot);
        Assert.AreEqual(0, rewound.RemainingCount);
        Assert.AreEqual(101, rewound.ResetDay);
        Assert.AreEqual(Roulette.NoPendingSlot, rewound.PendingSlot);
    }

    [Test]
    public void 초기화_날짜가_없음값보다_작으면_예외가_난다()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Roulette(1, Roulette.NoPendingSlot, -2));
    }

    [Test]
    public void 남은_횟수가_음수이면_예외가_난다()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Roulette(-1));
    }

    [Test]
    public void 당첨_칸이_6_이상이면_예외가_난다()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Roulette(1, 6));
    }

    [Test]
    public void 당첨_칸이_없음_값보다_작으면_예외가_난다()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Roulette(1, -2));
    }

    [Test]
    public void 범위_밖_칸으로_돌리면_예외가_나고_기록은_그대로다()
    {
        // 준비: 남은 횟수 3인 기록을 만든다.
        Roulette roulette = new Roulette(3);

        // 실행·확인: 음수 칸과 6 이상 칸은 예외를 던지고 기록은 그대로다.
        Assert.Throws<ArgumentOutOfRangeException>(() => roulette.TrySpin(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => roulette.TrySpin(6));
        Assert.AreEqual(3, roulette.RemainingCount);
        Assert.AreEqual(Roulette.NoPendingSlot, roulette.PendingSlot);
    }
}
