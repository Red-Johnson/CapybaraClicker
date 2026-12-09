using System;

// 룰렛 기록(남은 횟수, 지급 전 당첨 칸)과 돌리기 규칙을 가진 엔티티
public class Roulette
{
    // 지급 전 당첨이 없을 때의 칸 값. 실제 칸 번호는 항상 0 이상이다.
    public const int NoPendingSlot = -1;

    private int _remainingCount;
    private int _pendingSlot;

    // 남은 돌리기 횟수 (0 이상)
    public int RemainingCount => _remainingCount;

    // 돌렸지만 아직 지급하지 않은 당첨 칸. 없으면 NoPendingSlot이다.
    public int PendingSlot => _pendingSlot;

    // 돌릴 수 있는지: 횟수가 남았고 지급 전 당첨이 없어야 한다.
    public bool CanSpin => _remainingCount > 0 && _pendingSlot == NoPendingSlot;

    // 값으로 만든다. 범위를 벗어난 값이면 예외를 던진다.
    public Roulette(int remainingCount, int pendingSlot = NoPendingSlot)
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

        _remainingCount = remainingCount;
        _pendingSlot = pendingSlot;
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
