using UnityEngine;
using UnityEngine.UI;

// HUD의 룰렛 버튼을 눌러 룰렛 팝업을 열고, 접속할 때 지급하지 못한 당첨 보상을 지급하는 UI
public class UI_RouletteButton : MonoBehaviour
{
    [SerializeField] private Button _button;
    [SerializeField] private UI_RoulettePopup _popup;

    private readonly ClaimRouletteRewardUseCase _claimUseCase = new ClaimRouletteRewardUseCase();

    private void Start()
    {
        // 1단계: 로그인하지 않았으면(LoginScene으로 돌아가는 중) 아무것도 하지 않는다.
        if (AccountManager.Instance == null || !AccountManager.Instance.IsLoggedIn)
        {
            return;
        }

        // 2단계: 도는 중에 꺼져서 지급하지 못한 당첨이 저장돼 있으면 연출 없이 지급한다. 없으면 아무 일도 없다.
        _claimUseCase.Execute(out Currency _);

        // 3단계: 버튼 클릭을 연결한다.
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
