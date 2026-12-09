using System;

// 룰렛 기록(남은 횟수, 지급 전 당첨 칸)과 돌리기 규칙을 가진 엔티티
public class Roulette
{
    // 지급 전 당첨이 없을 때의 칸 값. 실제 칸 번호는 항상 0 이상이다.
    public const int NoPendingSlot = -1;

    // 한 번도 초기화하지 않았을 때의 날짜 번호. 실제 날짜 번호는 항상 이보다 크다.
    public const long NeverResetDay = -1;

    private int _remainingCount;
    private int _pendingSlot;
    private long _resetDay;

    // 마지막으로 횟수를 채운 날짜 번호. 초기화한 적이 없으면 NeverResetDay다.
    public long ResetDay => _resetDay;

    // 남은 돌리기 횟수 (0 이상)
    public int RemainingCount => _remainingCount;

    // 돌렸지만 아직 지급하지 않은 당첨 칸. 없으면 NoPendingSlot이다.
    public int PendingSlot => _pendingSlot;

    // 돌릴 수 있는지: 횟수가 남았고 지급 전 당첨이 없어야 한다.
    public bool CanSpin => _remainingCount > 0 && _pendingSlot == NoPendingSlot;

    // 오늘 기준으로 돌릴 수 있는지 읽기만 한다. 새 날이면 팝업을 열 때 채워지므로 참이고, 아니면 남은 횟수가 있어야 참이다. 기록은 바꾸지 않는다.
    public bool CanSpinOn(long today)
    {
        return today > _resetDay || _remainingCount > 0;
    }

    // 값으로 만든다. 범위를 벗어난 값이면 예외를 던진다.
    public Roulette(int remainingCount, int pendingSlot = NoPendingSlot, long resetDay = NeverResetDay)
    {
        // 1단계: 남은 횟수가 0 이상인지 확인한다.
        if (remainingCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(remainingCount), remainingCount, "남은 횟수는 0 이상이어야 합니다.");
        }

        // 2단계: 당첨 칸이 없음 값이거나 0~5 칸인지 확인한다.
        if (pendingSlot < NoPendingSlot || pendingSlot >= RouletteRewardTableSO.SlotCount)
        {
            throw new ArgumentOutOfRangeException(nameof(pendingSlot), pendingSlot, "당첨 칸이 범위를 벗어났습니다.");
        }

        // 3단계: 초기화 날짜가 없음 값 이상인지 확인한다.
        if (resetDay < NeverResetDay)
        {
            throw new ArgumentOutOfRangeException(nameof(resetDay), resetDay, "초기화 날짜 번호가 유효하지 않습니다.");
        }

        _remainingCount = remainingCount;
        _pendingSlot = pendingSlot;
        _resetDay = resetDay;
    }

    // 새 날이면 남은 횟수를 하루 횟수로 채운다. 오늘이 마지막 초기화 날짜보다 뒤일 때만 바꾸고, 지급 전 당첨은 건드리지 않는다.
    public bool TryReset(long today, int dailyLimit)
    {
        // 1단계: 같은 날이거나 시계를 과거로 돌린 상태면 바꾸지 않는다.
        if (today <= _resetDay)
        {
            return false;
        }

        // 2단계: 횟수를 채우고 초기화 날짜를 오늘로 기록한다.
        _remainingCount = dailyLimit;
        _resetDay = today;
        return true;
    }

    // 칸으로 돌린다. 돌릴 수 없으면 바꾸지 않고 false를 돌려준다. 칸 번호가 범위 밖이면 예외를 던진다.
    public bool TrySpin(int slot)
    {
        // 1단계: 칸 번호가 0~5인지 확인한다.
        if (slot < 0 || slot >= RouletteRewardTableSO.SlotCount)
        {
            throw new ArgumentOutOfRangeException(nameof(slot), slot, "칸 번호가 범위를 벗어났습니다.");
        }

        // 2단계: 돌릴 수 없으면 실패한다.
        if (!CanSpin)
        {
            return false;
        }

        // 3단계: 횟수를 하나 줄이고 당첨 칸을 기록한다.
        _remainingCount--;
        _pendingSlot = slot;
        return true;
    }

    // 지급 전 당첨을 지우고 그 칸을 돌려준다. 당첨이 없으면 false를 돌려준다.
    public bool TryClaimPending(out int slot)
    {
        // 1단계: 지급 전 당첨이 없으면 실패한다.
        if (_pendingSlot == NoPendingSlot)
        {
            slot = NoPendingSlot;
            return false;
        }

        // 2단계: 당첨 칸을 돌려주고 비운다.
        slot = _pendingSlot;
        _pendingSlot = NoPendingSlot;
        return true;
    }
}
