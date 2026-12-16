using System;
using NUnit.Framework;

// 언제 서버에 저장할지 정하는 SaveScheduler가 규칙대로 움직이는지 확인하는 테스트. 시간은 숫자로 직접 넘긴다.
public class SaveSchedulerTests
{
    [Test]
    public void 바뀐_것이_없으면_저장하지_않는다()
    {
        // 준비: 아무것도 바뀌지 않은 스케줄러를 만든다.
        SaveScheduler scheduler = new SaveScheduler();

        // 실행·확인: 한참 지나도 저장할 때가 아니어야 한다.
        Assert.That(scheduler.ShouldSave(100), Is.False);
    }

    [Test]
    public void 마지막_변경으로부터_3초가_지나야_저장한다()
    {
        // 준비: 0초에 변경한다.
        SaveScheduler scheduler = new SaveScheduler();
        scheduler.MarkDirty(0, false);

        // 실행·확인: 2.9초에는 아직이고 3초에는 저장한다.
        Assert.That(scheduler.ShouldSave(2.9), Is.False);
        Assert.That(scheduler.ShouldSave(3), Is.True);
    }

    [Test]
    public void 변경이_이어지면_마지막_변경_기준으로_미뤄진다()
    {
        // 준비: 0초, 2초, 4초에 변경한다.
        SaveScheduler scheduler = new SaveScheduler();
        scheduler.MarkDirty(0, false);
        scheduler.MarkDirty(2, false);
        scheduler.MarkDirty(4, false);

        // 실행·확인: 마지막 변경(4초)으로부터 3초 뒤인 7초에 저장한다.
        Assert.That(scheduler.ShouldSave(6.9), Is.False);
        Assert.That(scheduler.ShouldSave(7), Is.True);
    }

    [Test]
    public void 변경이_계속돼도_10초가_지나면_저장한다()
    {
        // 준비: 0초부터 10초까지 1초마다 변경한다.
        SaveScheduler scheduler = new SaveScheduler();
        for (int second = 0; second <= 10; second++)
        {
            scheduler.MarkDirty(second, false);
        }

        // 실행·확인: 마지막 변경이 방금이어도 처음 변경으로부터 10초가 지났으니 저장한다.
        Assert.That(scheduler.ShouldSave(9.9), Is.False);
        Assert.That(scheduler.ShouldSave(10), Is.True);
    }

    [Test]
    public void 급한_변경은_기다리지_않고_바로_저장한다()
    {
        // 준비: 젬처럼 급한 변경을 0초에 한다.
        SaveScheduler scheduler = new SaveScheduler();
        scheduler.MarkDirty(0, true);

        // 실행·확인: 같은 순간에 바로 저장해야 한다.
        Assert.That(scheduler.ShouldSave(0), Is.True);
    }

    [Test]
    public void 바로_저장_요청은_변경이_있을_때만_통한다()
    {
        // 준비: 변경이 없는 스케줄러에 바로 저장을 요청한다.
        SaveScheduler scheduler = new SaveScheduler();
        scheduler.RequestFlush();

        // 확인: 바뀐 것이 없으면 저장하지 않는다.
        Assert.That(scheduler.ShouldSave(0), Is.False);

        // 실행: 변경한 뒤 바로 저장을 요청한다.
        scheduler.MarkDirty(0, false);
        scheduler.RequestFlush();

        // 확인: 이번에는 기다리지 않고 저장한다.
        Assert.That(scheduler.ShouldSave(0), Is.True);
    }

    [Test]
    public void 저장하는_중에는_다시_저장하지_않는다()
    {
        // 준비: 저장을 시작해 둔다.
        SaveScheduler scheduler = new SaveScheduler();
        scheduler.MarkDirty(0, true);
        scheduler.BeginSave();

        // 실행: 저장하는 중에 급한 변경이 또 생긴다.
        scheduler.MarkDirty(1, true);

        // 확인: 응답이 오기 전에는 새 요청을 보내지 않는다.
        Assert.That(scheduler.IsSaving, Is.True);
        Assert.That(scheduler.ShouldSave(5), Is.False);
    }

    [Test]
    public void 저장하는_중에_생긴_변경은_성공한_뒤_다시_저장한다()
    {
        // 준비: 5초에 저장을 시작하고, 6초에 변경이 또 생긴다.
        SaveScheduler scheduler = new SaveScheduler();
        scheduler.MarkDirty(0, false);
        scheduler.BeginSave();
        scheduler.MarkDirty(6, false);

        // 실행: 7초에 저장이 성공한다.
        scheduler.EndSave(true, 7);

        // 확인: 남은 변경은 마지막 변경(6초)으로부터 3초 뒤에 저장한다.
        Assert.That(scheduler.IsDirty, Is.True);
        Assert.That(scheduler.ShouldSave(8.9), Is.False);
        Assert.That(scheduler.ShouldSave(9), Is.True);
    }

    [Test]
    public void 저장이_성공하고_더_바뀐_것이_없으면_저장하지_않는다()
    {
        // 준비: 저장을 시작해서 성공시킨다.
        SaveScheduler scheduler = new SaveScheduler();
        scheduler.MarkDirty(0, false);
        scheduler.BeginSave();
        scheduler.EndSave(true, 1);

        // 실행·확인: 바뀐 것이 없으니 더 저장하지 않는다.
        Assert.That(scheduler.IsDirty, Is.False);
        Assert.That(scheduler.IsSaving, Is.False);
        Assert.That(scheduler.ShouldSave(100), Is.False);
    }

    [Test]
    public void 저장이_실패하면_변경을_그대로_들고_3초_뒤_다시_저장한다()
    {
        // 준비: 0초에 변경해 저장을 시작하고 3초에 실패한다.
        SaveScheduler scheduler = new SaveScheduler();
        scheduler.MarkDirty(0, false);
        scheduler.BeginSave();
        scheduler.EndSave(false, 3);

        // 확인: 변경은 남아 있고, 3초 뒤인 6초부터 다시 저장한다.
        Assert.That(scheduler.IsDirty, Is.True);
        Assert.That(scheduler.FailureCount, Is.EqualTo(1));
        Assert.That(scheduler.ShouldSave(5.9), Is.False);
        Assert.That(scheduler.ShouldSave(6), Is.True);
    }

    [Test]
    public void 연속으로_실패하면_기다리는_시간이_두_배가_된다()
    {
        // 준비: 첫 실패(3초) 뒤 6초에 다시 저장했다가 또 실패한다.
        SaveScheduler scheduler = new SaveScheduler();
        scheduler.MarkDirty(0, false);
        scheduler.BeginSave();
        scheduler.EndSave(false, 3);
        scheduler.BeginSave();
        scheduler.EndSave(false, 6);

        // 확인: 두 번째 실패는 6초 뒤인 12초에 다시 저장한다.
        Assert.That(scheduler.FailureCount, Is.EqualTo(2));
        Assert.That(scheduler.ShouldSave(11.9), Is.False);
        Assert.That(scheduler.ShouldSave(12), Is.True);
    }

    [Test]
    public void 급한_저장이_실패하면_더_짧게_기다렸다가_다시_저장한다()
    {
        // 준비: 젬 저장이 0초에 실패한다.
        SaveScheduler scheduler = new SaveScheduler();
        scheduler.MarkDirty(0, true);
        scheduler.BeginSave();
        scheduler.EndSave(false, 0);

        // 확인: 1초 뒤에 다시 저장한다.
        Assert.That(scheduler.ShouldSave(0.9), Is.False);
        Assert.That(scheduler.ShouldSave(1), Is.True);
    }

    [Test]
    public void 저장이_성공하면_실패_횟수를_0으로_되돌린다()
    {
        // 준비: 한 번 실패한 뒤 다시 저장해 성공한다.
        SaveScheduler scheduler = new SaveScheduler();
        scheduler.MarkDirty(0, false);
        scheduler.BeginSave();
        scheduler.EndSave(false, 3);
        scheduler.BeginSave();
        scheduler.EndSave(true, 6);

        // 확인: 실패 횟수가 0이어야 한다.
        Assert.That(scheduler.FailureCount, Is.EqualTo(0));
    }

    [Test]
    public void 앱을_닫거나_멈출_때의_저장_요청은_실패_뒤_기다리는_시간도_건너뛴다()
    {
        // 준비: 저장이 3초에 실패해 6초까지 기다려야 하는 상태다.
        SaveScheduler scheduler = new SaveScheduler();
        scheduler.MarkDirty(0, false);
        scheduler.BeginSave();
        scheduler.EndSave(false, 3);

        // 실행: 4초에 바로 저장을 요청한다.
        scheduler.RequestFlush();

        // 확인: 기다리는 시간을 건너뛰고 바로 저장한다.
        Assert.That(scheduler.ShouldSave(4), Is.True);
    }

    [TestCase(1, false, 3.0)]
    [TestCase(2, false, 6.0)]
    [TestCase(3, false, 12.0)]
    [TestCase(4, false, 24.0)]
    [TestCase(5, false, 30.0)]
    [TestCase(10, false, 30.0)]
    [TestCase(1, true, 1.0)]
    [TestCase(2, true, 2.0)]
    [TestCase(3, true, 4.0)]
    [TestCase(4, true, 8.0)]
    [TestCase(10, true, 8.0)]
    public void 실패_횟수에_따라_재시도_대기_시간이_늘고_상한에서_멈춘다(int failureCount, bool urgent, double expectedSeconds)
    {
        // 실행·확인: 일반은 3초에서 시작해 30초, 급한 저장은 1초에서 시작해 8초가 상한이다.
        Assert.That(SaveScheduler.GetRetryDelaySeconds(failureCount, urgent), Is.EqualTo(expectedSeconds));
    }

    [Test]
    public void 실패_횟수가_1보다_작으면_대기_시간을_구할_수_없다()
    {
        // 실행·확인: 실패한 적이 없으면 재시도 시간도 없다.
        Assert.Throws<ArgumentOutOfRangeException>(() => SaveScheduler.GetRetryDelaySeconds(0, false));
    }

    [Test]
    public void 바뀐_것이_없는데_저장을_시작하면_예외가_난다()
    {
        // 준비·실행·확인: 변경이 없는 상태에서 저장을 시작하면 예외가 나야 한다.
        SaveScheduler scheduler = new SaveScheduler();
        Assert.Throws<InvalidOperationException>(() => scheduler.BeginSave());
    }

    [Test]
    public void 초기화하면_모든_상태가_처음으로_돌아간다()
    {
        // 준비: 변경하고 저장하다 실패한 상태를 만든다.
        SaveScheduler scheduler = new SaveScheduler();
        scheduler.MarkDirty(0, true);
        scheduler.BeginSave();
        scheduler.EndSave(false, 0);

        // 실행: 초기화한다.
        scheduler.Reset();

        // 확인: 변경, 저장 중, 실패 횟수가 모두 비어야 한다.
        Assert.That(scheduler.IsDirty, Is.False);
        Assert.That(scheduler.IsSaving, Is.False);
        Assert.That(scheduler.FailureCount, Is.EqualTo(0));
        Assert.That(scheduler.ShouldSave(100), Is.False);
    }
}
