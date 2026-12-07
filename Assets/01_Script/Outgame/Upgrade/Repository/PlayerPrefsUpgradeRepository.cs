using UnityEngine;

// PlayerPrefs에 종류별 업그레이드 레벨을 저장하고 불러오는 저장소
public class PlayerPrefsUpgradeRepository : IUpgradeRepository
{
    private const string KeyPrefix = "Upgrade_";

    // 계정마다 따로 저장하려고 모든 키 앞에 이메일을 붙인다. (예: a@b.com_Upgrade_ClickFlat)
    private readonly string _emailPrefix;

    public PlayerPrefsUpgradeRepository(string email)
    {
        // 1단계: 이메일이 없으면 어느 계정의 저장소인지 알 수 없으므로 막는다.
        if (string.IsNullOrEmpty(email))
        {
            throw new System.ArgumentException("이메일이 비어 있습니다.", nameof(email));
        }

        // 2단계: 키 앞에 붙일 말을 만든다.
        _emailPrefix = email + "_";
    }

    // 업그레이드 레벨을 저장한다.
    public void Save(UpgradeType type, int level)
    {
        // 1단계: 종류별 키로 레벨을 저장한다.
        PlayerPrefs.SetInt(_emailPrefix + KeyPrefix + type, level);

        // 2단계: 디스크에 쓴다.
        PlayerPrefs.Save();
    }

    // 업그레이드 레벨을 불러온다. 저장된 값이 없으면 0을 돌려준다.
    public int Load(UpgradeType type)
    {
        return PlayerPrefs.GetInt(_emailPrefix + KeyPrefix + type, 0);
    }
}
