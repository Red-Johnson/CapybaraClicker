using UnityEngine;

// 타격할 때마다 DamageFloater 프리팹을 만들어 대미지 숫자를 띄우는 피드백.
public class DamageFloaterFeedback : MonoBehaviour, IFeedback
{
    [Header("참조 (필수)")]
    [SerializeField] private DamageFloater _damageFloaterPrefab;

    private void Awake()
    {
        // 프리팹 참조가 비어 있으면 오류로 알린다.
        if (_damageFloaterPrefab == null)
        {
            Debug.LogError("DamageFloaterFeedback: _damageFloaterPrefab이 비어 있습니다. DamageFloater 프리팹을 연결하세요.", this);
        }
    }

    public void Play(ClickInfo clickInfo)
    {
        // 1. 참조가 없으면 조용히 넘기지 않고 오류를 남긴다.
        if (_damageFloaterPrefab == null)
        {
            Debug.LogError("DamageFloaterFeedback: _damageFloaterPrefab이 비어 있어 재생할 수 없습니다.", this);
            return;
        }

        // 2. 타격 위치에 프리팹을 만든다.
        DamageFloater floater = Instantiate(_damageFloaterPrefab, clickInfo.HitPosition, Quaternion.identity);

        // 3. 대미지 숫자를 띄운다. (끝나면 스스로 사라진다)
        floater.Show(clickInfo);
    }
}
