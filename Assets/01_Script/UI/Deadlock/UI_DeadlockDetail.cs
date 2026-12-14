using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 카드를 눌렀을 때 뜨는 상세 패널. 이미지, 제목, 고정 머리글, 스크롤되는 긴 본문을 보여 주고 닫기 버튼으로 닫는다
public class UI_DeadlockDetail : MonoBehaviour
{
    [SerializeField] private UI_DeadlockIcon _icon;
    [SerializeField] private TextMeshProUGUI _titleText;
    [SerializeField] private TextMeshProUGUI _headerText;
    [SerializeField] private TextMeshProUGUI _bodyText;
    [SerializeField] private ScrollRect _bodyScroll;
    [SerializeField] private Button _closeButton;

    private void Awake()
    {
        // 닫기 버튼을 누르면 패널을 숨긴다
        _closeButton.onClick.AddListener(Hide);
    }

    // 내용을 채우고 패널을 연다. 머리글은 고정으로 보이고, 긴 본문만 스크롤된다
    public void Show(string title, Color accent, string header, string body, string iconUrl)
    {
        // 꺼져 있던 패널의 Awake가 먼저 돌도록 패널부터 연다
        gameObject.SetActive(true);

        // 제목, 머리글, 본문, 이미지를 채운다
        _titleText.text = title;
        _titleText.color = accent;
        _headerText.text = header;
        _bodyText.text = body;
        _icon.SetUrl(iconUrl);

        // 머리글 높이에 따라 스크롤 영역 크기가 달라지므로 레이아웃을 바로 갱신한 뒤 본문 스크롤을 맨 위로 되돌린다
        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)_headerText.transform.parent);
        _bodyScroll.verticalNormalizedPosition = 1f;
    }

    // 패널을 닫는다
    public void Hide()
    {
        gameObject.SetActive(false);
    }
}
