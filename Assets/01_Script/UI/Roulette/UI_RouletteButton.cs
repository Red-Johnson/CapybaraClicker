using UnityEngine;
using UnityEngine.UI;

// HUD의 룰렛 버튼을 눌러 룰렛 팝업을 여는 UI
public class UI_RouletteButton : MonoBehaviour
{
    [SerializeField] private Button _button;
    [SerializeField] private UI_RoulettePopup _popup;

    private void Start()
    {
        // 1단계: 로그인하지 않았으면(LoginScene으로 돌아가는 중) 아무것도 하지 않는다.
        if (AccountManager.Instance == null || !AccountManager.Instance.IsLoggedIn)
        {
            return;
        }

        // 2단계: 버튼 클릭을 연결한다.
        _button.onClick.AddListener(HandleClicked);
    }

    private void OnDestroy()
    {
        // 버튼 연결을 해제한다.
        _button.onClick.RemoveListener(HandleClicked);
    }

    // 룰렛 버튼을 누르면 팝업을 연다.
    private void HandleClicked()
    {
        _popup.Open();
    }
}
