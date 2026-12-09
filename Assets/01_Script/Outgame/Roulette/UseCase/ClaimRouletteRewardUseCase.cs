// 룰렛이 멈춘 뒤 지급 전 당첨의 보상을 계정에 지급하는 유스케이스.
public class ClaimRouletteRewardUseCase
{
    // 지급 전 당첨을 지우고 그 칸의 보상을 재화로 지급한다. 당첨이 없으면 아무것도 하지 않고 false를 돌려준다.
    public bool Execute(out Currency reward)
    {
        // 1단계: 당첨을 먼저 지운다. (지급 직후 꺼져도 같은 당첨이 두 번 지급되지 않게)
        if (!RouletteManager.Instance.TryClaimPending(out reward))
        {
            return false;
        }

        // 2단계: 받은 보상을 계정에 즉시 지급한다.
        CurrencyManager.Instance.Add(reward);
        return true;
    }
}
