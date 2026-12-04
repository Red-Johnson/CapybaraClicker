using DG.Tweening;
using UnityEngine;


// 클릭을 하면 카피바라가 맞았으면 좋겠다.
public class Capybara : MonoBehaviour
{
    private IFeedback[] _feedbacks;

    private void Awake()
    {
        _feedbacks = GetComponentsInChildren<IFeedback>();
    }

    // 카피바라를 때리는 방법
    // 1. 사용자: 마우스 클릭
    // 2. 오리: 자동 클릭
    // 3. 스페이스바: 클릭
    // 그리고 이 모든 것은 상호작용에 의해서 이루어지는데,
    public void Hit(double damage, Vector2 hitPosition, ClickType clickType)
    {
        Debug.Log($"카피바라를 때렸다! 데미지 {damage}");

        // 이번 타격의 정보를 만든다.
        ClickInfo clickInfo = new ClickInfo(damage, hitPosition, clickType);

        CurrencyManager.Instance.Add(new Currency(CurrencyType.Gold, damage));

        // 모든 피드백에 타격 정보를 전달해 재생한다.
        foreach (IFeedback feedback in _feedbacks)
        {
            feedback.Play(clickInfo);
        }

    }


}
