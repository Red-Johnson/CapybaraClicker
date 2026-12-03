using DG.Tweening;
using UnityEngine;

// 수동 클릭 때 타격 위치에서 흰 거품이 좌우로 포물선을 그리며 촥 튀어나가게 하는 피드백.
public class BubbleBurstFeedback : MonoBehaviour, IFeedback
{
    [Header("참조 (필수)")]
    [SerializeField] private SpriteRenderer _bubblePrefab;

    [Header("개수")]
    [SerializeField] private int _minCount = 6;
    [SerializeField] private int _maxCount = 10;

    [Header("튀는 속도 (포물선)")]
    [SerializeField] private float _minSideSpeed = 2f;
    [SerializeField] private float _maxSideSpeed = 4.5f;
    [SerializeField] private float _minUpSpeed = 2.5f;
    [SerializeField] private float _maxUpSpeed = 5f;
    [SerializeField] private float _gravity = 14f;

    [Header("재생 시간")]
    [SerializeField] private float _minDuration = 0.5f;
    [SerializeField] private float _maxDuration = 0.8f;

    [Header("크기")]
    [SerializeField] private float _minScale = 0.4f;
    [SerializeField] private float _maxScale = 1.1f;

    private void Awake()
    {
        // 프리팹 참조가 비어 있으면 오류로 알린다.
        if (_bubblePrefab == null)
        {
            Debug.LogError("BubbleBurstFeedback: _bubblePrefab이 비어 있습니다. Bubble 프리팹을 연결하세요.", this);
        }
    }

    public void Play(ClickInfo clickInfo)
    {
        // 1. 손 클릭일 때만 재생한다.
        if (clickInfo.ClickType != ClickType.Manual)
        {
            return;
        }

        // 2. 참조가 없으면 조용히 넘기지 않고 오류를 남긴다.
        if (_bubblePrefab == null)
        {
            Debug.LogError("BubbleBurstFeedback: _bubblePrefab이 비어 있어 재생할 수 없습니다.", this);
            return;
        }

        // 3. 거품을 무작위 개수만큼 만든다.
        int count = Random.Range(_minCount, _maxCount + 1);
        for (int i = 0; i < count; i++)
        {
            SpawnBubble(clickInfo.HitPosition);
        }
    }

    private void SpawnBubble(Vector2 hitPosition)
    {
        // 1. 좌우 중 한쪽을 고르고, 가로·세로 초기 속도와 재생 시간, 크기를 무작위로 정한다.
        float side = Random.value < 0.5f ? -1f : 1f;
        float sideSpeed = Random.Range(_minSideSpeed, _maxSideSpeed) * side;
        float upSpeed = Random.Range(_minUpSpeed, _maxUpSpeed);
        float duration = Random.Range(_minDuration, _maxDuration);
        float scale = Random.Range(_minScale, _maxScale);

        // 2. 타격 위치에 작게 만들고 불투명하게 시작한다.
        SpriteRenderer bubble = Instantiate(_bubblePrefab, hitPosition, Quaternion.identity);
        Transform bubbleTransform = bubble.transform;
        bubbleTransform.localScale = Vector3.zero;
        Color color = bubble.color;
        color.a = 1f;
        bubble.color = color;
        float z = bubbleTransform.position.z;

        // 3. 중력을 받는 포물선으로 움직이고(x는 등속, y는 위로 던져 떨어지는 식), 커졌다가 뒤쪽에서 흐려지며 줄어든다.
        Sequence sequence = DOTween.Sequence();
        sequence.Insert(0f, DOVirtual.Float(0f, duration, duration, time =>
        {
            float x = hitPosition.x + sideSpeed * time;
            float y = hitPosition.y + upSpeed * time - 0.5f * _gravity * time * time;
            bubbleTransform.position = new Vector3(x, y, z);
        }).SetEase(Ease.Linear));
        sequence.Insert(0f, bubbleTransform.DOScale(scale, duration * 0.25f).SetEase(Ease.OutBack));
        sequence.Insert(duration * 0.5f, bubble.DOFade(0f, duration * 0.5f));
        sequence.Insert(duration * 0.5f, bubbleTransform.DOScale(scale * 0.6f, duration * 0.5f));

        // 4. 오브젝트가 먼저 사라지면 Tween을 끊고, 끝나면 오브젝트를 지운다.
        sequence.SetLink(bubble.gameObject);
        sequence.OnComplete(() => Destroy(bubble.gameObject));
    }
}
