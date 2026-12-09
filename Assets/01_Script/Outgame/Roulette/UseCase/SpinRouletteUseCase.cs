// 룰렛을 돌려 당첨 칸을 정하는 유스케이스. 보상 지급은 하지 않는다.
public class SpinRouletteUseCase
{
    // 지금 돌릴 수 있는지 답한다.
    public bool CanExecute()
    {
        return RouletteManager.Instance.CanSpin;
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
