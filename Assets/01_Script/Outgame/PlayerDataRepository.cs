// 도메인마다 생긴 저장소(재화, 업그레이드)를 한곳에서 들고 있는 플레이어 데이터 저장소
public class PlayerDataRepository
{
    // 재화 잔액 저장소
    public ICurrencyRepository Currency { get; }

    // 업그레이드 레벨 저장소
    public IUpgradeRepository Upgrade { get; }

    // 도메인별 저장소를 받아 만든다. 서버 저장으로 바꿀 때는 구현체만 바꿔 넣는다.
    public PlayerDataRepository(ICurrencyRepository currency, IUpgradeRepository upgrade)
    {
        // 1단계: 비어 있는 저장소는 막는다.
        Currency = currency ?? throw new System.ArgumentNullException(nameof(currency));
        Upgrade = upgrade ?? throw new System.ArgumentNullException(nameof(upgrade));
    }
}
