using TMPro;
using UnityEngine;

// 골드와 젬 수치를 화면에 보여 주는 UI. 재화가 바뀔 때만 갱신한다.
public class UI_Currency : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _goldText;
    [SerializeField] private TextMeshProUGUI _gemText;

    private void Start()
    {
        // 1단계: 재화 변화 이벤트를 구독한다. (모든 Awake가 끝난 뒤라 Instance가 안전하다)
        CurrencyManager.Instance.OnCurrencyChanged += HandleCurrencyChanged;

        // 2단계: 시작 값을 한 번 표시한다.
        Refresh();
    }

    private void OnDestroy()
    {
        // 매니저가 이미 사라졌으면 해제할 것이 없다
        if (CurrencyManager.Instance == null)
        {
            return;
        }

        // 구독을 해제한다.
        CurrencyManager.Instance.OnCurrencyChanged -= HandleCurrencyChanged;
    }

    private void Refresh()
    {
        // 골드와 젬 텍스트를 현재 값으로 바꾼다.
        _goldText.text = CurrencyManager.Instance.Get(CurrencyType.Gold).ToFormattedString();
        _gemText.text = CurrencyManager.Instance.Get(CurrencyType.Gem).ToFormattedString();
    }

    // 바뀐 종류와 상관없이 두 칸을 모두 다시 그린다.
    private void HandleCurrencyChanged(CurrencyType type)
    {
        Refresh();
    }
}
