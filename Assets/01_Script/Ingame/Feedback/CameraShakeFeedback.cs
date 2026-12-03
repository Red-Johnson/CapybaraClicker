using UnityEngine;
using DG.Tweening;

// 수동 클릭 때 카메라를 흔드는 피드백.
public class CameraShakeFeedback : MonoBehaviour, IFeedback
{
    [Header("참조 (필수)")]
    [SerializeField] private Transform _cameraTransform;

    [Header("흔들기 (DOShakePosition)")]
    [SerializeField] private float _shakeDuration = 0.15f;
    [SerializeField] private float _shakeStrength = 0.15f;
    [SerializeField] private int _shakeVibrato = 15;
    [SerializeField] private float _shakeRandomness = 90f;

    private Vector3 _originalPosition;

    private void Awake()
    {
        // 카메라 참조가 비어 있으면 오류를 알리고, 아니면 기준 위치를 저장한다.
        if (_cameraTransform == null)
        {
            Debug.LogError("CameraShakeFeedback: _cameraTransform이 비어 있습니다. Main Camera를 연결하세요.", this);
            return;
        }

        _originalPosition = _cameraTransform.position;
    }

    public void Play(ClickInfo clickInfo)
    {
        // 1. 수동 클릭만 흔든다.
        if (clickInfo.ClickType != ClickType.Manual)
        {
            return;
        }

        // 2. 참조가 없으면 조용히 넘기지 않고 오류를 남긴다.
        if (_cameraTransform == null)
        {
            Debug.LogError("CameraShakeFeedback: _cameraTransform이 비어 있어 재생할 수 없습니다.", this);
            return;
        }

        // 3. 이전 흔들림을 끊고 기준 위치에서 다시 시작한다.
        _cameraTransform.DOKill();
        _cameraTransform.position = _originalPosition;
        _cameraTransform.DOShakePosition(_shakeDuration, _shakeStrength, _shakeVibrato, _shakeRandomness, false, true);
    }
}
