using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 룰렛 팝업의 6칸 보상, 남은 횟수 글, 닫기 버튼을 인스펙터로 받아 보여 주는 UI 클래스
public class UI_RoulettePopup : MonoBehaviour
{
    [SerializeField] private Button _closeButton;
    [SerializeField] private TextMeshProUGUI _remainingText;

    // 프리팹의 Amount0~Amount5, GemIcon0~GemIcon5를 칸 순서대로 연결한다.
    [SerializeField] private TextMeshProUGUI[] _amountTexts;
    [SerializeField] private Image[] _iconImages;

    private void Awake()
    {
        // 닫기 버튼 클릭을 연결한다.
        _closeButton.onClick.AddListener(Close);
    }

    private void OnDestroy()
    {
        // 버튼 연결을 해제한다.
        _closeButton.onClick.RemoveListener(Close);
    }

    // 팝업을 열고 지금 보상 표를 보여 준다.
    public void Open()
    {
        // 1단계: 먼저 켠다. (처음 켤 때 Awake에서 버튼 연결이 끝난다)
        gameObject.SetActive(true);

        // 2단계: 6칸과 남은 횟수를 그린다.
        Refresh();
    }

    // 팝업을 닫는다.
    public void Close()
    {
        gameObject.SetActive(false);
    }

    // 6칸의 개수와 아이콘, 남은 횟수 글을 지금 보상 표에 맞춘다.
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

        // 3단계: 남은 횟수 글을 그린다. 실제 남은 횟수는 이후 작업에서 더하므로 지금은 하루 횟수를 그대로 보인다.
        _remainingText.text = $"남은 횟수: {manager.DailySpinLimit}/{manager.DailySpinLimit}";
    }
}
