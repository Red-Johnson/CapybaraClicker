using UnityEngine;

// PlayerPrefs에 종류별 업그레이드 레벨을 저장하고 불러오는 저장소
public class PlayerPrefsUpgradeRepository : IUpgradeRepository
{
    private const string KeyPrefix = "Upgrade_";

    // 업그레이드 레벨을 저장한다.
    public void Save(UpgradeType type, int level)
    {
        // 1단계: 종류별 키로 레벨을 저장한다.
        PlayerPrefs.SetInt(KeyPrefix + type, level);

        // 2단계: 디스크에 쓴다.
        PlayerPrefs.Save();
    }

    // 업그레이드 레벨을 불러온다. 저장된 값이 없으면 0을 돌려준다.
    public int Load(UpgradeType type)
    {
        return PlayerPrefs.GetInt(KeyPrefix + type, 0);
    }
}
