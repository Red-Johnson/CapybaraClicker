using UnityEngine;
using UnityEngine.UI;

// HUD의 룰렛 버튼을 눌러 룰렛 팝업을 열고, 접속할 때 지급하지 못한 당첨 보상을 지급하며, 돌릴 수 있을 때 RedDot을 켜는 UI
public class UI_RouletteButton : MonoBehaviour
{
    [SerializeField] private Button _button;
    [SerializeField] private UI_RoulettePopup _popup;

    // 돌릴 수 있을 때 켜는 작은 빨간 점
    [SerializeField] private GameObject _redDot;

    private readonly ClaimRouletteRewardUseCase _claimUseCase = new ClaimRouletteRewardUseCase();
    private readonly SpinRouletteUseCase _spinUseCase = new SpinRouletteUseCase();

    private void Start()
    {
        // 1단계: 로그인하지 않았으면(LoginScene으로 돌아가는 중) 아무것도 하지 않는다.
        if (AccountManager.Instance == null || !AccountManager.Instance.IsLoggedIn)
        {
            return;
        }

        // 2단계: 도는 중에 꺼져서 지급하지 못한 당첨이 저장돼 있으면 연출 없이 지급한다. 없으면 아무 일도 없다.
        _claimUseCase.Execute(out Currency _);

        // 3단계: 버튼 클릭을 연결하고, 룰렛 변화와 팝업 닫힘을 구독한다.
        _button.onClick.AddListener(HandleClicked);
        RouletteManager.Instance.OnRouletteChanged += RefreshRedDot;
        _popup.Closed += RefreshRedDot;

        // 4단계: 접속할 때 점을 한 번 판단한다.
        RefreshRedDot();
    }

    private void OnDestroy()
    {
        // 버튼 연결과 구독을 해제한다. 매니저나 팝업이 이미 사라졌으면 해제할 것이 없다.
        _button.onClick.RemoveListener(HandleClicked);
        if (RouletteManager.Instance != null)
        {
            RouletteManager.Instance.OnRouletteChanged -= RefreshRedDot;
        }

        if (_popup != null)
        {
            _popup.Closed -= RefreshRedDot;
        }
    }

    // 룰렛 버튼을 누르면 팝업을 연다.
    private void HandleClicked()
    {
        _popup.Open();
    }

    // 오늘 돌릴 수 있으면 점을 켜고 아니면 끈다. 읽기만 하고 횟수를 채우지 않는다.
    private void RefreshRedDot()
    {
        _redDot.SetActive(_spinUseCase.CanExecuteToday());
    }
}
