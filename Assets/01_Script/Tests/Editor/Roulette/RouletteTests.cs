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
