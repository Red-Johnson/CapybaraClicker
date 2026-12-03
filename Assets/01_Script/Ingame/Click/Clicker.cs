using UnityEngine;
using UnityEngine.InputSystem;

// 클릭을 하면 카피바라를 때리는 클리커
public class Clicker : MonoBehaviour
{
    private void Update()
    {
        // 클릭 처리를 호출한다.
        HandleClick();
    }

    // 포인터를 뗀 위치에 카피바라가 있으면 때린다.
    private void HandleClick()
    {
        // 포인터가 없거나 이번 프레임에 뗀 게 아니면 끝낸다.
        Pointer pointer = Pointer.current;
        if (pointer == null || !pointer.press.wasReleasedThisFrame)
        {
            return;
        }

        // 스크린 좌표계를 월드 좌표계로 변환한다.
        Vector2 screenPosition = pointer.position.ReadValue();
        Vector2 worldPosition = Camera.main.ScreenToWorldPoint(screenPosition);

        // 콜라이더 감지
        Collider2D hitCollider = Physics2D.OverlapPoint(worldPosition);
        if (hitCollider == null)
        {
            return;
        }

        // 카피바라인지 확인 및 때리기
        if (hitCollider.TryGetComponent(out Capybara capybara))
        {
            capybara.Hit(GameManager.Instance.ClickPower, worldPosition, ClickType.Manual);
        }
    }
}
