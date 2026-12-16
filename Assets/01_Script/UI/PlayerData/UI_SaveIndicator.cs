using UnityEngine;

// 저장이 연달아 실패해 밀리고 있을 때만 작은 표시를 보여 주는 UI 클래스
public class UI_SaveIndicator : MonoBehaviour
{
    [SerializeField] private GameObject _delayedMark;

    private void Start()
    {
        // GameScene만 바로 플레이해서 매니저가 없으면 표시를 숨긴 채 둔다.
        if (PlayerDataManager.Instance == null)
        {
            _delayedMark.SetActive(false);
            return;
        }

        // 1단계: 지금 상태를 한 번 맞춘다.
        _delayedMark.SetActive(PlayerDataManager.Instance.IsSaveDelayed);

        // 2단계: 저장이 밀리는 상태가 바뀔 때마다 갱신하도록 구독한다.
        PlayerDataManager.Instance.OnSaveDelayedChanged += OnSaveDelayedChanged;
    }

    private void OnDestroy()
    {
        // 구독을 해제한다.
        if (PlayerDataManager.Instance != null)
        {
            PlayerDataManager.Instance.OnSaveDelayedChanged -= OnSaveDelayedChanged;
        }
    }

    private void OnSaveDelayedChanged(bool isDelayed)
    {
        _delayedMark.SetActive(isDelayed);
    }
}
