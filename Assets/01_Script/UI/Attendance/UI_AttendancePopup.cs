using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 출석 팝업의 7칸, 보상 수령 버튼, 안내 글, 닫기 버튼을 인스펙터로 받아 보여 주는 UI 클래스
public class UI_AttendancePopup : MonoBehaviour
{
    private const string ReadyMessage = "오늘 출석 보상을 받으세요.";
    private const string DoneMessage = "오늘 보상을 이미 받았어요.";
    private const string LoadingMessage = "출석 보상표를 불러오는 중이에요.";

    [SerializeField] private UI_AttendanceSlot[] _slots;
    [SerializeField] private Button _claimButton;
    [SerializeField] private Button _closeButton;
    [SerializeField] private TextMeshProUGUI _messageText;

    // 프리팹에 켜진 채로 저장된 정적 연출 이미지(Confetti, FxGlow, FxRays, FxSparkle)
    [SerializeField] private GameObject[] _staticEffects;

    private readonly ClaimAttendanceUseCase _claimUseCase = new ClaimAttendanceUseCase();

    private void Awake()
    {
        // 1단계: 켜진 채로 저장된 정적 연출 이미지를 끈다. 연결이 빠졌으면 알린다.
        if (_staticEffects == null)
        {
            Debug.LogError("UI_AttendancePopup의 _staticEffects가 연결되지 않았습니다.", this);
        }
        else
        {
            foreach (GameObject effect in _staticEffects)
            {
                if (effect == null)
                {
                    Debug.LogError("UI_AttendancePopup의 _staticEffects에 비어 있는 칸이 있습니다.", this);
                    continue;
                }

                effect.SetActive(false);
            }
        }

        // 2단계: 수령 버튼과 닫기 버튼 클릭을 연결한다.
        _claimButton.onClick.AddListener(HandleClaimClicked);
        _closeButton.onClick.AddListener(Close);
    }

    private void OnDestroy()
    {
        // 버튼 연결과 구독을 해제한다. 매니저가 이미 사라졌으면 해제할 것이 없다.
        _claimButton.onClick.RemoveListener(HandleClaimClicked);
        _closeButton.onClick.RemoveListener(Close);
        Unsubscribe();
    }

    // 팝업을 열고 지금 기록을 보여 준다.
    public void Open()
    {
        // 1단계: 먼저 켠다. (처음 켤 때 Awake에서 버튼 연결이 끝난다)
        gameObject.SetActive(true);

        // 2단계: 출석 변화를 구독한다. 중복 구독을 막으려고 먼저 해제한다.
        Unsubscribe();
        AttendanceManager.Instance.OnAttendanceChanged += HandleAttendanceChanged;
        AttendanceManager.Instance.OnRewardTableLoaded += HandleRewardTableLoaded;

        // 3단계: 날짜가 바뀌었을 수 있으므로 열 때마다 다시 그린다. 연출은 재생하지 않는다.
        Refresh(false);
    }

    // 팝업을 닫는다.
    public void Close()
    {
        Unsubscribe();
        gameObject.SetActive(false);
    }

    private void Unsubscribe()
    {
        if (AttendanceManager.Instance != null)
        {
            AttendanceManager.Instance.OnAttendanceChanged -= HandleAttendanceChanged;
            AttendanceManager.Instance.OnRewardTableLoaded -= HandleRewardTableLoaded;
        }
    }

    // 일곱 칸, 수령 버튼, 안내 글을 지금 기록에 맞춘다.
    private void Refresh(bool animate)
    {
        // 1단계: 서버에서 보상표를 받기 전에는 수령 버튼을 끄고 안내 글만 보여 준다.
        AttendanceManager manager = AttendanceManager.Instance;
        if (!manager.IsRewardTableLoaded)
        {
            _claimButton.interactable = false;
            _messageText.text = LoadingMessage;
            return;
        }

        // 2단계: 매니저에서 받은 칸 수와 오늘 받을 수 있는지, 받을 일차를 읽는다.
        int claimedCount = manager.DisplayedClaimedCount;
        bool canClaim = _claimUseCase.CanExecute();
        int claimableDay = manager.ClaimableDay;

        // 3단계: 칸마다 받음, 받을 수 있음 상태를 정해 그린다.
        for (int i = 0; i < _slots.Length; i++)
        {
            int day = i + 1;
            bool isDone = day <= claimedCount;
            bool isReady = canClaim && day == claimableDay;
            _slots[i].Show(day, manager.GetReward(day), isDone, isReady, animate);
        }

        // 4단계: 오늘 받을 수 있을 때만 수령 버튼을 켜고, 안내 글을 맞춘다.
        _claimButton.interactable = canClaim;
        _messageText.text = canClaim ? ReadyMessage : DoneMessage;
    }

    // 수령 버튼을 누르면 유스케이스로 보상을 받는다. 화면은 출석 변화 이벤트로 갱신된다.
    private void HandleClaimClicked()
    {
        _claimUseCase.Execute();
    }

    // 서버에서 보상표를 받으면 연출 없이 다시 그린다.
    private void HandleRewardTableLoaded()
    {
        Refresh(false);
    }

    // 출석 기록이 바뀌면 받음 연출과 함께 다시 그린다.
    private void HandleAttendanceChanged()
    {
        Refresh(true);
    }
}
