using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 로그인 화면의 입력 칸, 안내 글, 로그인 버튼을 인스펙터로 받는 UI 클래스
public class UI_Login : MonoBehaviour
{
    [SerializeField] private TMP_InputField _emailInputField;
    [SerializeField] private TMP_InputField _passwordInputField;
    [SerializeField] private TextMeshProUGUI _messageText;
    [SerializeField] private Button _loginButton;

    private void Awake()
    {
        // 안내 글을 비워 둔다
        _messageText.text = string.Empty;

        // 로그인 버튼 클릭 이벤트를 연결한다
        _loginButton.onClick.AddListener(OnLoginButtonClicked);
    }

    private void OnDestroy()
    {
        // 버튼 이벤트 연결을 해제한다
        _loginButton.onClick.RemoveListener(OnLoginButtonClicked);
    }

    private void OnLoginButtonClicked()
    {
        // 로그인 처리는 나중에 만든다
    }
}
