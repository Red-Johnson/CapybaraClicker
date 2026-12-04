using System.Globalization;
using UnityEngine;

// PlayerPrefs에 종류별 재화 잔액을 저장하고 불러오는 저장소
public class PlayerPrefsCurrencyRepository : ICurrencyRepository
{
    private const string KeyPrefix = "Currency_";

    // 재화 잔액을 저장한다.
    public void Save(CurrencyType type, double balance)
    {
        // 1단계: PlayerPrefs는 double을 못 받으므로 문자열로 바꾼다. (문화권과 상관없이 같은 형식)
        string value = balance.ToString("R", CultureInfo.InvariantCulture);

        // 2단계: 종류별 키로 저장한다.
        PlayerPrefs.SetString(KeyPrefix + type, value);
        PlayerPrefs.Save();
    }

    // 재화 잔액을 불러온다. 저장된 값이 없거나 깨졌으면 0을 돌려준다.
    public double Load(CurrencyType type)
    {
        // 1단계: 저장된 문자열을 읽는다. 없으면 0이다.
        string value = PlayerPrefs.GetString(KeyPrefix + type, string.Empty);

        // 2단계: 숫자로 읽을 수 없으면 0이다.
        if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double balance))
        {
            return 0;
        }

        // 3단계: 읽은 잔액을 돌려준다.
        return balance;
    }
}
