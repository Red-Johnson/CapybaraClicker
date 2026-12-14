using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 도감 목록의 카드 한 장. 이미지, 이름, 보조 글자를 보여 주고 누르면 알린다
public class UI_DeadlockCard : MonoBehaviour
{
    [SerializeField] private Button _button;
    [SerializeField] private UI_DeadlockIcon _icon;
    [SerializeField] private TextMeshProUGUI _nameText;
    [SerializeField] private TextMeshProUGUI _subText;
    [SerializeField] private Image _accentImage;

    // 카드에 보여 줄 내용과 눌렀을 때 할 일을 정한다
    public void Setup(string title, string subTitle, Color accent, string iconUrl, Action onClick)
    {
        _nameText.text = title;
        _subText.text = subTitle;
        _accentImage.color = accent;
        _icon.SetUrl(iconUrl);
        _button.onClick.AddListener(() => onClick?.Invoke());
    }
}
