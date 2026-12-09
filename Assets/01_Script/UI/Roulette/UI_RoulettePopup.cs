using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 룰렛 팝업의 6칸 보상, 휠 회전, 돌리기·닫기 버튼, 남은 횟수 글, 보상 획득 연출을 인스펙터로 받아 보여 주는 UI 클래스
public class UI_RoulettePopup : MonoBehaviour
{
    private const string AllUsedMessage = "오늘 횟수를 모두 사용했어요.";

    // 휠 안에서 0번 칸 중심의 각도와 칸 사이 간격. 프리팹의 칸은 30°, 90°, ... 330°에 있다.
    private const float FirstSlotAngle = 30f;
    private const float SlotStepAngle = 60f;

    [SerializeField] private Button _spinButton;
    [SerializeField] private Button _closeButton;
    [SerializeField] private TextMeshProUGUI _remainingText;
    [SerializeField] private TextMeshProUGUI _messageText;

    // 돌아갈 휠. Pin이 맨 위를 가리키므로 당첨 칸의 중심이 맨 위로 오게 멈춘다.
    [SerializeField] private RectTransform _wheel;

    // 프리팹의 Amount0~Amount5, GemIcon0~GemIcon5를 칸 순서대로 연결한다.
    [SerializeField] private TextMeshProUGUI[] _amountTexts;
    [SerializeField] private Image[] _iconImages;

    // 보상 획득 때만 켜는 정적 연출 이미지(Roulette_BgConfetti, FxGlow, FxRays, FxSparkle)
    [SerializeField] private Image[] _effectImages;

    [Header("휠 회전")]
    [SerializeField] private float _spinDuration = 4f;
    [SerializeField] private int _extraTurns = 5;
    [SerializeField] private AnimationCurve _spinCurve = new AnimationCurve(new Keyframe(0f, 0f, 0f, 2.5f), new Keyframe(1f, 1f, 0f, 0f));

    [Header("획득 연출")]
    [SerializeField] private float _effectDuration = 1.5f;
    [SerializeField] private float _highlightScale = 1.3f;
    [SerializeField] private float _effectStartScale = 0.8f;
    [SerializeField] private float _effectEndScale = 1.2f;

    // 팝업이 닫혔을 때 알린다. HUD 버튼이 RedDot을 다시 판단한다.
    public event System.Action Closed;

    private readonly SpinRouletteUseCase _spinUseCase = new SpinRouletteUseCase();
    private readonly ClaimRouletteRewardUseCase _claimUseCase = new ClaimRouletteRewardUseCase();

    private Vector3[] _amountBaseScales;
    private Vector3[] _iconBaseScales;
    private Vector3[] _effectBaseScales;
    private Coroutine _effectRoutine;
    private bool _isSpinning;

    private void Awake()
    {
        // 1단계: 칸 글과 아이콘, 연출 이미지의 처음 크기를 기억해 둔다.
        _amountBaseScales = new Vector3[_amountTexts.Length];
        for (int i = 0; i < _amountTexts.Length; i++)
        {
            _amountBaseScales[i] = _amountTexts[i].transform.localScale;
        }

        _iconBaseScales = new Vector3[_iconImages.Length];
        for (int i = 0; i < _iconImages.Length; i++)
        {
            _iconBaseScales[i] = _iconImages[i].transform.localScale;
        }

        // 2단계: 연출 이미지를 끈다. 연결이 빠졌으면 알린다.
        if (_effectImages == null)
        {
            Debug.LogError("UI_RoulettePopup의 _effectImages가 연결되지 않았습니다.", this);
            _effectImages = new Image[0];
        }

        _effectBaseScales = new Vector3[_effectImages.Length];
        for (int i = 0; i < _effectImages.Length; i++)
        {
            if (_effectImages[i] == null)
            {
                Debug.LogError("UI_RoulettePopup의 _effectImages에 비어 있는 칸이 있습니다.", this);
                continue;
            }

            _effectBaseScales[i] = _effectImages[i].transform.localScale;
            _effectImages[i].gameObject.SetActive(false);
        }

        // 3단계: 돌리기 버튼과 닫기 버튼 클릭을 연결한다.
        _spinButton.onClick.AddListener(HandleSpinClicked);
        _closeButton.onClick.AddListener(Close);
    }

    private void OnDestroy()
    {
        // 버튼 연결과 구독을 해제한다. 매니저가 이미 사라졌으면 해제할 것이 없다.
        _spinButton.onClick.RemoveListener(HandleSpinClicked);
        _closeButton.onClick.RemoveListener(Close);
        Unsubscribe();
    }

    // 팝업을 열고 지금 기록을 보여 준다.
    public void Open()
    {
        // 1단계: 먼저 켠다. (처음 켤 때 Awake에서 버튼 연결이 끝난다)
        gameObject.SetActive(true);

        // 2단계: 룰렛 변화를 구독한다. 중복 구독을 막으려고 먼저 해제한다.
        Unsubscribe();
        RouletteManager.Instance.OnRouletteChanged += HandleRouletteChanged;

        // 3단계: 새 날이면 횟수를 채운다. 열 때만 판정하므로 열려 있는 동안에는 다시 부르지 않는다.
        _spinUseCase.ResetIfNewDay();

        // 4단계: 도는 상태와 연출을 처음으로 되돌리고 화면을 그린다.
        _isSpinning = false;
        ResetEffects();
        Refresh();
    }

    // 팝업을 닫는다.
    public void Close()
    {
        // 돌던 코루틴과 연출을 멈추고 구독을 해제한 뒤 끈다.
        StopAllCoroutines();
        _effectRoutine = null;
        ResetEffects();
        Unsubscribe();
        gameObject.SetActive(false);

        // 닫혔음을 알린다.
        Closed?.Invoke();
    }

    private void Unsubscribe()
    {
        if (RouletteManager.Instance != null)
        {
            RouletteManager.Instance.OnRouletteChanged -= HandleRouletteChanged;
        }
    }

    // 6칸의 개수와 아이콘, 남은 횟수 글, 안내 글, 버튼 상태를 지금 기록에 맞춘다.
    private void Refresh()
    {
        // 1단계: 연결된 칸 수가 맞는지 확인한다. 틀리면 알리고 멈춘다.
        RouletteManager manager = RouletteManager.Instance;
        if (_amountTexts.Length != manager.SlotCount || _iconImages.Length != manager.SlotCount)
        {
            Debug.LogError($"UI_RoulettePopup의 칸 연결이 {manager.SlotCount}개가 아닙니다.", this);
            return;
        }

        // 2단계: 칸마다 보상 개수를 글로, 보상 종류의 아이콘을 이미지로 그린다.
        for (int i = 0; i < manager.SlotCount; i++)
        {
            Currency reward = manager.GetReward(i);
            _amountTexts[i].text = reward.ToFormattedString();
            _iconImages[i].sprite = manager.GetIcon(reward.Type);
        }

        // 3단계: 남은 횟수, 돌리기·닫기 버튼, 안내 글을 맞춘다.
        RefreshRemaining();
        _messageText.text = GetDefaultMessage();
    }

    // 남은 횟수 글과 돌리기·닫기 버튼 상태를 맞춘다.
    private void RefreshRemaining()
    {
        RouletteManager manager = RouletteManager.Instance;
        _remainingText.text = $"남은 횟수: {manager.RemainingCount}/{manager.DailySpinLimit}";
        _spinButton.interactable = !_isSpinning && _spinUseCase.CanExecute();
        _closeButton.interactable = !_isSpinning;
    }

    // 연출이 없을 때의 안내 글. 횟수를 다 썼으면 안내하고 아니면 비운다.
    private string GetDefaultMessage()
    {
        return RouletteManager.Instance.RemainingCount == 0 ? AllUsedMessage : string.Empty;
    }

    // 돌리기 버튼을 누르면 유스케이스로 당첨 칸을 정하고 휠을 돌린다.
    private void HandleSpinClicked()
    {
        // 1단계: 이미 도는 중이거나 돌릴 수 없으면 멈춘다.
        if (_isSpinning || !_spinUseCase.Execute(out int slot))
        {
            return;
        }

        // 2단계: 이전 연출과 안내 글을 지우고, 도는 동안 버튼을 잠근다.
        StopEffect();
        _messageText.text = string.Empty;
        _isSpinning = true;
        RefreshRemaining();

        // 3단계: 휠을 돌린다.
        StartCoroutine(SpinRoutine(slot));
    }

    // 룰렛 기록이 바뀌면 남은 횟수와 버튼을 다시 맞춘다. 안내 글과 연출은 건드리지 않는다.
    private void HandleRouletteChanged()
    {
        RefreshRemaining();
    }

    // 휠을 돌려 당첨 칸의 중심이 맨 위에서 멈추게 하고, 멈추면 보상을 지급하고 연출을 시작한다.
    private IEnumerator SpinRoutine(int slot)
    {
        // 1단계: 시작·끝 각도를 정한다. 휠은 시계 방향(Z 감소)으로 돌고, 끝 각도는 칸 중심이 맨 위로 오는 각도다.
        float start = _wheel.localEulerAngles.z;
        float slotAngle = FirstSlotAngle + SlotStepAngle * slot;
        float remainder = Mathf.Repeat(start + slotAngle, 360f);
        float end = start - remainder - 360f * _extraTurns;

        // 2단계: 곡선에 따라 점차 느려지게 매 프레임 각도를 바꾼다.
        float elapsed = 0f;
        while (elapsed < _spinDuration)
        {
            elapsed += Time.deltaTime;
            float eased = _spinCurve.Evaluate(Mathf.Clamp01(elapsed / _spinDuration));
            _wheel.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpUnclamped(start, end, eased));
            yield return null;
        }

        // 3단계: 끝 각도에 정확히 맞춘다.
        _wheel.localRotation = Quaternion.Euler(0f, 0f, end);

        // 4단계: 보상을 지급하고 버튼을 되돌린다.
        _isSpinning = false;
        bool claimed = _claimUseCase.Execute(out Currency reward);
        RefreshRemaining();

        // 5단계: 지급했으면 획득 연출을 시작한다.
        if (claimed)
        {
            _effectRoutine = StartCoroutine(EffectRoutine(slot, reward));
        }
    }

    // 당첨 칸을 키웠다 줄이고, 문구와 연출 이미지를 보여 준 뒤 안내 글을 기본으로 되돌린다.
    private IEnumerator EffectRoutine(int slot, Currency reward)
    {
        // 1단계: 획득 문구를 적고 연출 이미지를 켠다.
        _messageText.text = $"{GetCurrencyName(reward.Type)} {reward.ToFormattedString()}개를 받았어요!";
        foreach (Image effect in _effectImages)
        {
            if (effect != null)
            {
                effect.gameObject.SetActive(true);
            }
        }

        // 2단계: 연출 시간 동안 칸 크기와 이미지의 알파·크기를 바꾼다.
        float elapsed = 0f;
        while (elapsed < _effectDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / _effectDuration);
            float pulse = Mathf.Sin(t * Mathf.PI);
            SetSlotScale(slot, 1f + (_highlightScale - 1f) * pulse);
            SetEffectLook(pulse, Mathf.Lerp(_effectStartScale, _effectEndScale, t));
            yield return null;
        }

        // 3단계: 연출을 끄고 안내 글을 기본 상태로 되돌린다.
        ResetEffects();
        _messageText.text = GetDefaultMessage();
        _effectRoutine = null;
    }

    // 진행 중인 연출을 멈추고 화면을 처음 상태로 되돌린다.
    private void StopEffect()
    {
        if (_effectRoutine != null)
        {
            StopCoroutine(_effectRoutine);
            _effectRoutine = null;
        }

        ResetEffects();
    }

    // 연출 이미지를 끄고 알파·크기를, 칸의 크기를 처음 값으로 되돌린다.
    private void ResetEffects()
    {
        for (int i = 0; i < _effectImages.Length; i++)
        {
            if (_effectImages[i] != null)
            {
                _effectImages[i].gameObject.SetActive(false);
            }
        }

        SetEffectLook(1f, 1f);
        for (int i = 0; i < _amountTexts.Length; i++)
        {
            SetSlotScale(i, 1f);
        }
    }

    // 연출 이미지의 알파와 처음 크기에 대한 배율을 정한다.
    private void SetEffectLook(float alpha, float scale)
    {
        for (int i = 0; i < _effectImages.Length; i++)
        {
            if (_effectImages[i] == null)
            {
                continue;
            }

            Color color = _effectImages[i].color;
            color.a = alpha;
            _effectImages[i].color = color;
            _effectImages[i].transform.localScale = _effectBaseScales[i] * scale;
        }
    }

    // 칸 하나의 글과 아이콘을 처음 크기에 대한 배율로 키운다.
    private void SetSlotScale(int slot, float scale)
    {
        _amountTexts[slot].transform.localScale = _amountBaseScales[slot] * scale;
        _iconImages[slot].transform.localScale = _iconBaseScales[slot] * scale;
    }

    // 재화 종류의 화면 이름
    private static string GetCurrencyName(CurrencyType type)
    {
        return type == CurrencyType.Gem ? "젬" : "골드";
    }
}
