using System.Globalization;
using UnityEngine;

// PlayerPrefs에 종류별 재화 잔액을 저장하고 불러오는 저장소
public class PlayerPrefsCurrencyRepository : ICurrencyRepository
{
    private const string KeyPrefix = "Currency_";

    // 계정마다 따로 저장하려고 모든 키 앞에 이메일을 붙인다. (예: a@b.com_Currency_Gold)
    private readonly string _emailPrefix;

    public PlayerPrefsCurrencyRepository(string email)
    {
        // 1단계: 이메일이 없으면 어느 계정의 저장소인지 알 수 없으므로 막는다.
        if (string.IsNullOrEmpty(email))
        {
            throw new System.ArgumentException("이메일이 비어 있습니다.", nameof(email));
        }

        // 2단계: 키 앞에 붙일 말을 만든다.
        _emailPrefix = email + "_";
    }

    // 재화 잔액을 저장한다.
    public void Save(CurrencyType type, double balance)
    {
        // 1단계: PlayerPrefs는 double을 못 받으므로 문자열로 바꾼다. (문화권과 상관없이 같은 형식)
        string value = balance.ToString("R", CultureInfo.InvariantCulture);

        // 2단계: 종류별 키로 저장한다.
        PlayerPrefs.SetString(_emailPrefix + KeyPrefix + type, value);
        PlayerPrefs.Save();
    }

    // 재화 잔액을 불러온다. 저장된 값이 없거나 깨졌으면 0을 돌려준다.
    public double Load(CurrencyType type)
    {
        // 1단계: 저장된 문자열을 읽는다. 없으면 0이다.
        string value = PlayerPrefs.GetString(_emailPrefix + KeyPrefix + type, string.Empty);

        // 2단계: 숫자로 읽을 수 없으면 0이다.
        if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double balance))
        {
            return 0;
        }

        // 3단계: 읽은 잔액을 돌려준다.
        return balance;
    }
}
