// 출석 기록을 저장하고 불러오는 저장소의 약속
public interface IAttendanceRepository
{
    void Save(int claimedCount, long lastClaimDay);
    void Load(out int claimedCount, out long lastClaimDay);
}
