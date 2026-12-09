// 룰렛을 돌려 당첨 칸을 정하는 유스케이스. 보상 지급은 하지 않는다.
public class SpinRouletteUseCase
{
    // 지금 돌릴 수 있는지 답한다.
    public bool CanExecute()
    {
        return RouletteManager.Instance.CanSpin;
    }

    // 오늘 기준으로 돌릴 수 있는지 읽기만 한다. (RedDot용. 새 날이면 참이며 기록은 바꾸지 않는다)
    public bool CanExecuteToday()
    {
        return RouletteManager.Instance.CanSpinToday;
    }

    // 팝업을 열 때 새 날이면 남은 횟수를 하루 횟수로 채운다. 채웠으면 true를 돌려준다.
    public bool ResetIfNewDay()
    {
        return RouletteManager.Instance.ResetIfNewDay();
    }

    // 룰렛을 돌려 당첨 칸(0~5)을 돌려준다. 돌릴 수 없으면 아무것도 하지 않고 false를 돌려준다.
    public bool Execute(out int slot)
    {
        // 1단계: 돌릴 수 없으면 멈춘다.
        if (!CanExecute())
        {
            slot = Roulette.NoPendingSlot;
            return false;
        }

        // 2단계: 매니저가 당첨 칸을 뽑고 기록에 남긴다.
        return RouletteManager.Instance.TrySpin(out slot);
    }
}
