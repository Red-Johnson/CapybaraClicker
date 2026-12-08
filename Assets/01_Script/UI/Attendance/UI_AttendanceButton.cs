using UnityEngine;
using UnityEngine.UI;

// HUD의 출석 버튼을 눌러 출석 팝업을 열고, 게임에 들어올 때 오늘 보상을 아직 안 받았으면 팝업을 자동으로 여는 UI
public class UI_AttendanceButton : MonoBehaviour
{
    [SerializeField] private Button _button;
    [SerializeField] private UI_AttendancePopup _popup;

    private readonly ClaimAttendanceUseCase _claimUseCase = new ClaimAttendanceUseCase();

    private void Start()
    {
        // 1단계: 로그인하지 않았으면(LoginScene으로 돌아가는 중) 아무것도 하지 않는다.
        if (AccountManager.Instance == null || !AccountManager.Instance.IsLoggedIn)
        {
            return;
        }

        // 2단계: 버튼 클릭을 연결한다.
        _button.onClick.AddListener(HandleClicked);

        // 3단계: 오늘 보상을 아직 받지 않았으면 팝업을 자동으로 연다. 이미 받았으면 열지 않는다.
        if (_claimUseCase.CanExecute())
        {
            _popup.Open();
        }
    }

    private void OnDestroy()
    {
        // 버튼 연결을 해제한다.
        _button.onClick.RemoveListener(HandleClicked);
    }

    // 출석 버튼을 누르면 팝업을 연다.
    private void HandleClicked()
    {
        _popup.Open();
    }
}
