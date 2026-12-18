using UnityEngine;

// 기본 파워에 업그레이드 효과를 더해 클릭 파워와 자동 파워를 계산해 주는 게임 매니저
public class GameManager : SingletonBehaviour<GameManager>
{
    // 업그레이드가 없을 때의 기본 파워. (저장된 씬 값을 지키려고 필드 이름은 그대로 둔다.)
    [SerializeField] private double _clickPower = 1f;
    [SerializeField] private double _autoPower = 1f;

    private const double PercentDivisor = 100d;

    // 클릭 파워 = (기본 + 클릭 고정값) × (1 + (클릭 비율 + 전체 비율) / 100)
    public double ClickPower => Calculate(_clickPower, UpgradeType.ClickFlat, UpgradeType.ClickPercent);

    // 자동 파워 = (기본 + 자동 고정값) × (1 + (자동 비율 + 전체 비율) / 100)
    public double AutoPower => Calculate(_autoPower, UpgradeType.AutoFlat, UpgradeType.AutoPercent);

    // 기본 파워에 고정값을 더하고, 종류별 비율과 전체 비율을 합쳐 곱한다.
    private static double Calculate(double basePower, UpgradeType flatType, UpgradeType percentType)
    {
        // 1단계: 업그레이드 매니저에서 각 효과를 읽는다. 스펙 테이블을 받기 전에는 효과가 0이다.
        UpgradeManager upgradeManager = UpgradeManager.Instance;
        double flat = upgradeManager.GetEffect(flatType);
        double percent = upgradeManager.GetEffect(percentType) + upgradeManager.GetEffect(UpgradeType.AllPercent);

        // 2단계: (기본 + 고정값) × (1 + 비율 / 100)을 돌려준다.
        return (basePower + flat) * (1d + percent / PercentDivisor);
    }
}
