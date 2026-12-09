// 룰렛 기록(남은 횟수, 초기화 날짜, 지급 전 당첨 칸)을 저장하고 불러오는 저장소의 약속
public interface IRouletteRepository
{
    void Save(int remainingCount, long resetDay, int pendingSlot);
    void Load(out int remainingCount, out long resetDay, out int pendingSlot);
}
