using DG.Tweening;
using TMPro;
using UnityEngine;

// 타격 위치에 대미지 숫자를 띄웠다가 사라지게 하는 DamageFloater 프리팹용 클래스.
public class DamageFloater : MonoBehaviour
{
    [Header("참조 (필수)")]
    [SerializeField] private TMP_Text _damageText;

    [Header("손 클릭 (Manual)")]
    [SerializeField] private Color _manualColor = Color.white;
    [SerializeField] private float _manualScale = 1f;

    [Header("오리 공격 (Auto)")]
    [SerializeField] private Color _autoColor = new Color(0.53f, 0.81f, 0.98f);
    [SerializeField] private float _autoScale = 0.85f;

    [Header("연출 시간")]
    [SerializeField] private float _popStartScale = 0.3f;
    [SerializeField] private float _popDuration = 0.2f;
    [SerializeField] private float _riseDistance = 1f;
    [SerializeField] private float _riseDuration = 0.8f;
    [SerializeField] private float _fadeDelay = 0.4f;
    [SerializeField] private float _fadeDuration = 0.4f;

    private Sequence _sequence;

    private void Awake()
    {
        // 글자 참조가 비어 있으면 오류로 알린다.
        if (_damageText == null)
        {
            Debug.LogError("DamageFloater: _damageText가 비어 있습니다. 자식 DamageText를 연결하세요.", this);
        }
    }

    public void Show(ClickInfo clickInfo)
    {
        // 1. 참조가 없으면 조용히 넘기지 않고 알린 뒤 스스로 지운다.
        if (_damageText == null)
        {
            Debug.LogError("DamageFloater: _damageText가 비어 있어 표시할 수 없습니다.", this);
            Destroy(gameObject);
            return;
        }

        // 2. 타격 종류에 따라 색과 목표 크기를 정한다.
        bool isManual = clickInfo.ClickType == ClickType.Manual;
        Color color = isManual ? _manualColor : _autoColor;
        float targetScale = isManual ? _manualScale : _autoScale;

        // 3. 타격 위치로 옮기고 글자와 색(불투명)을 채운다.
        transform.position = new Vector3(clickInfo.HitPosition.x, clickInfo.HitPosition.y, transform.position.z);
        _damageText.text = "+" + clickInfo.Damage.ToFormattedString();
        color.a = 1f;
        _damageText.color = color;
        transform.localScale = Vector3.one * (targetScale * _popStartScale);

        // 4. 이전 Tween이 있으면 끊는다.
        _sequence?.Kill();

        // 5. 튀어나오기, 떠오르기, 흐려지기를 한 Sequence로 묶는다.
        _sequence = DOTween.Sequence();
        _sequence.Append(transform.DOScale(targetScale, _popDuration).SetEase(Ease.OutBack));
        _sequence.Insert(0f, transform.DOMoveY(transform.position.y + _riseDistance, _riseDuration));
        _sequence.Insert(_fadeDelay, _damageText.DOFade(0f, _fadeDuration));

        // 6. 오브젝트가 먼저 사라지면 Tween을 끊고, 끝나면 오브젝트를 지운다.
        _sequence.SetLink(gameObject);
        _sequence.OnComplete(() => Destroy(gameObject));
    }

    private void OnDestroy()
    {
        // 남은 Tween을 끊는다.
        _sequence?.Kill();
    }
}
