using System;
using UnityEngine;
using UnityEngine.UI;

// 영웅 상세 화면의 스킬 아이콘 한 칸. 아이콘과 테두리를 보여 주고 누르면 알린다
public class UI_DeadlockAbilitySlot : MonoBehaviour
{
    private static readonly Color UltimateColor = new(1f, 0.85f, 0.4f, 1f);
    private static readonly Color LoadingColor = new(0.3f, 0.33f, 0.4f, 1f);

    [SerializeField] private Button _button;
    [SerializeField] private UI_DeadlockIcon _icon;
    [SerializeField] private Image _frameImage;

    // 스킬을 받는 동안 보여 줄 상태. 회색 테두리에 눌러도 반응하지 않는다
    public void SetLoading()
    {
        _button.onClick.RemoveAllListeners();
        _button.interactable = false;
        _frameImage.color = LoadingColor;
        _icon.SetUrl(null);
    }

    // 스킬의 아이콘과 테두리를 채우고 눌렀을 때 할 일을 정한다. 궁극기는 금색 테두리, 나머지는 영웅 색이다
    public void Setup(AbilityDTO ability, Color accent, Action onClick)
    {
        _button.onClick.RemoveAllListeners();
        _button.onClick.AddListener(() => onClick?.Invoke());
        _button.interactable = true;
        _frameImage.color = ability.AbilityType == "ultimate" ? UltimateColor : accent;
        _icon.SetUrl(ability.Image);
    }
}
