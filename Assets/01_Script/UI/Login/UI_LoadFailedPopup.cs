using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 진행 데이터를 불러오지 못했을 때 「다시 시도」와 「종료」 중 하나를 고르게 하는 팝업 UI 클래스
public class UI_LoadFailedPopup : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _messageText;
    [SerializeField] private Button _retryButton;
    [SerializeField] private Button _quitButton;

    // 플레이어가 버튼을 고를 때까지 기다리는 약속. 다시 시도면 true, 종료면 false가 된다.
    private UniTaskCompletionSource<bool> _completion;

    private void Awake()
    {
        // 두 버튼의 클릭 이벤트를 연결한다.
        _retryButton.onClick.AddListener(OnRetryClicked);
        _quitButton.onClick.AddListener(OnQuitClicked);
    }

    private void OnDestroy()
    {
        // 두 버튼의 이벤트 연결을 해제한다.
        _retryButton.onClick.RemoveListener(OnRetryClicked);
        _quitButton.onClick.RemoveListener(OnQuitClicked);
    }

    // 팝업을 열고 플레이어의 선택을 기다린다. 다시 시도면 true, 종료면 false를 돌려준다.
    public UniTask<bool> ShowAsync(string message)
    {
        // 1단계: 팝업을 켜고 안내 글을 적는다.
        gameObject.SetActive(true);
        _messageText.text = message;

        // 2단계: 선택이 나올 때까지 기다릴 약속을 만든다.
        _completion = new UniTaskCompletionSource<bool>();
        return _completion.Task;
    }

    private void OnRetryClicked()
    {
        Close(true);
    }

    private void OnQuitClicked()
    {
        Close(false);
    }

    // 팝업을 닫고 선택을 알린다.
    private void Close(bool retry)
    {
        gameObject.SetActive(false);
        _completion?.TrySetResult(retry);
    }
}
