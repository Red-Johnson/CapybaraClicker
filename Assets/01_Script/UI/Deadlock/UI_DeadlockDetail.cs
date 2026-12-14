using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 카드를 눌렀을 때 뜨는 상세 패널. 이미지, 제목, 고정 머리글, 스크롤되는 긴 본문을 보여 주고 닫기 버튼으로 닫는다.
// 영웅 상세에서는 초상화 옆에 스킬 아이콘 열도 보여 준다
public class UI_DeadlockDetail : MonoBehaviour
{
    [SerializeField] private UI_DeadlockIcon _icon;
    [SerializeField] private TextMeshProUGUI _titleText;
    [SerializeField] private TextMeshProUGUI _headerText;
    [SerializeField] private TextMeshProUGUI _bodyText;
    [SerializeField] private ScrollRect _bodyScroll;
    [SerializeField] private Button _closeButton;

    // 스킬 열이 없는 패널(스킬 상세 창)에서는 비워 둔다
    [SerializeField] private RectTransform _iconFrame;
    [SerializeField] private GameObject _abilityRoot;
    [SerializeField] private UI_DeadlockAbilitySlot[] _abilitySlots;
    [SerializeField] private float _frameWidth = 840f;
    [SerializeField] private float _frameWidthWithAbilities = 573f;

    private void Awake()
    {
        // 닫기 버튼을 누르면 패널을 숨긴다
        _closeButton.onClick.AddListener(Hide);
    }

    // 내용을 채우고 패널을 연다. 머리글은 고정으로 보이고, 긴 본문만 스크롤된다. 스킬 열은 숨긴 채로 시작한다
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
        HideAbilities();

        // 머리글 높이에 따라 스크롤 영역 크기가 달라지므로 레이아웃을 바로 갱신한 뒤 본문 스크롤을 맨 위로 되돌린다
        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)_headerText.transform.parent);
        _bodyScroll.verticalNormalizedPosition = 1f;
    }

    // 스킬 열을 보이고 칸을 받는 중 상태로 둔다. 초상화가 스킬 열과 함께 가운데에 오도록 이미지 영역 너비를 맞춘다
    public void BeginAbilities()
    {
        if (_abilityRoot == null)
        {
            return;
        }

        _abilityRoot.SetActive(true);

        foreach (UI_DeadlockAbilitySlot slot in _abilitySlots)
        {
            slot.gameObject.SetActive(true);
            slot.SetLoading();
        }

        SetFrameWidth(_frameWidthWithAbilities);
    }

    // 받아 온 스킬로 칸을 채운다. 스킬이 4개보다 적으면 남는 칸은 숨긴다
    public void SetAbilities(List<AbilityDTO> abilities, Color accent, Action<AbilityDTO> onClick)
    {
        if (_abilityRoot == null)
        {
            return;
        }

        for (int i = 0; i < _abilitySlots.Length; i++)
        {
            if (i < abilities.Count)
            {
                AbilityDTO ability = abilities[i];
                _abilitySlots[i].gameObject.SetActive(true);
                _abilitySlots[i].Setup(ability, accent, () => onClick(ability));
            }
            else
            {
                _abilitySlots[i].gameObject.SetActive(false);
            }
        }
    }

    // 스킬 열을 숨기고 이미지 영역을 원래 너비로 되돌린다
    public void HideAbilities()
    {
        if (_abilityRoot == null)
        {
            return;
        }

        _abilityRoot.SetActive(false);
        SetFrameWidth(_frameWidth);
    }

    // 패널을 닫는다
    public void Hide()
    {
        gameObject.SetActive(false);
    }

    // 이미지 영역의 너비를 바꾸고 안쪽 배치를 바로 다시 계산한다
    private void SetFrameWidth(float width)
    {
        _iconFrame.sizeDelta = new Vector2(width, _iconFrame.sizeDelta.y);
        LayoutRebuilder.ForceRebuildLayoutImmediate(_iconFrame);
    }
}
