using UnityEngine;

// 일정 간격마다 카피바라를 자동으로 때린다.
public class AutoClicker : MonoBehaviour
{
    [SerializeField] private float _interval = 1f;

    private Capybara _capybara;
    private float _elapsed;

    private void Awake()
    {
        _capybara = FindAnyObjectByType<Capybara>();
    }

    private void Update()
    {
        // 자동 공격을 처리한다.
        HandleAutoHit();
    }

    // 시간을 누적하고 간격이 지나면 카피바라를 때린다.
    private void HandleAutoHit()
    {
        // 카피바라가 없으면 끝낸다.
        if (_capybara == null)
        {
            return;
        }

        // 경과 시간을 누적한다.
        _elapsed += Time.deltaTime;

        if (_elapsed < _interval)
        {
            return;
        }

        // 시간을 초기화하고 때린다.
        _elapsed = 0f;
        _capybara.Hit(GameManager.Instance.AutoPower, _capybara.transform.position, ClickType.Auto);
    }
}
