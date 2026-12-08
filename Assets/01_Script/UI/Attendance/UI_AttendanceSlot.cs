using DG.Tweening;
using TMPro;
using UnityEngine;

// 출석 칸 하나(일차와 보상 글, 받을 수 있음 표시, 받음 표시)를 보여 주는 UI
public class UI_AttendanceSlot : MonoBehaviour
{
    private const float DonePopDuration = 0.4f;

    // 프리팹에서 Day 글의 둘째 줄이 Amount 글로 이어져 보이므로(Linked 오버플로) Amount 글은 건드리지 않는다.
    [SerializeField] private TextMeshProUGUI _dayText;
    [SerializeField] private GameObject _highlight;
    [SerializeField] private GameObject _check;

    private bool _isDone;
    private Tween _popTween;

    private void OnDisable()
    {
        // 팝업이 닫히면 재생 중인 연출을 멈춘다.
        _popTween?.Kill();
    }

    // 칸의 내용과 상태를 바꾼다. animate가 true이고 방금 받음이 됐으면 완료 연출을 재생한다.
    public void Show(int day, Currency reward, bool isDone, bool isReady, bool animate)
    {
        // 1단계: 일차와 보상 글을 바꾼다.
        _dayText.text = $"{day}일차\n+{reward.ToFormattedString()} {GetCurrencyName(reward.Type)}";

        // 2단계: 받을 수 있음 표시는 받을 수 있고 아직 안 받은 칸에만 켠다.
        _highlight.SetActive(isReady && !isDone);

        // 3단계: 받음 표시를 맞춘다.
        _popTween?.Kill();
        _check.SetActive(isDone);
        _check.transform.localScale = Vector3.one;

        // 4단계: 방금 받음이 됐으면 받음 표시가 커지며 나타나는 연출을 재생한다.
        if (animate && isDone && !_isDone)
        {
            _check.transform.localScale = Vector3.zero;
            _popTween = _check.transform.DOScale(Vector3.one, DonePopDuration).SetEase(Ease.OutBack);
        }

        _isDone = isDone;
    }

    // 재화 종류를 화면에 적는 이름으로 바꾼다.
    private static string GetCurrencyName(CurrencyType type)
    {
        return type == CurrencyType.Gem ? "젬" : "골드";
    }
}
