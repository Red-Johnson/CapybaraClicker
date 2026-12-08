// 오늘의 출석 보상을 받고 계정에 바로 지급하는 유스케이스.
public class ClaimAttendanceUseCase
{
    // 오늘 보상을 받을 수 있는지 답한다.
    public bool CanExecute()
    {
        return AttendanceManager.Instance.CanClaim;
    }

    // 오늘 보상을 받고 재화로 지급한다. 받을 수 없으면 아무것도 하지 않고 false를 돌려준다.
    public bool Execute()
    {
        // 1단계: 받을 수 없으면 멈춘다.
        if (!CanExecute())
        {
            return false;
        }

        // 2단계: 출석 기록에 수령을 남기고 오늘의 보상을 받는다.
        if (!AttendanceManager.Instance.TryClaim(out Currency reward))
        {
            return false;
        }

        // 3단계: 받은 보상을 계정에 즉시 지급한다.
        CurrencyManager.Instance.Add(reward);
        return true;
    }
}
