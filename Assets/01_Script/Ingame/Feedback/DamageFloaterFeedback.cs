using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

// 타격할 때마다 풀에서 DamageFloater를 꺼내 대미지 숫자를 띄우는 피드백.
public class DamageFloaterFeedback : MonoBehaviour, IFeedback
{
    [Header("참조 (필수)")]
    [SerializeField] private DamageFloater _damageFloaterPrefab;
    [SerializeField] private Transform _poolRoot;

    [Header("풀")]
    [SerializeField] private int _prewarmCount = 8;
    [SerializeField] private int _maxSize = 16;

    private ObjectPool<DamageFloater> _pool;
    private Action<DamageFloater> _release;

    private void Awake()
    {
        // 1. 필수 참조가 비어 있으면 오류로 알린다.
        if (_damageFloaterPrefab == null)
        {
            Debug.LogError("DamageFloaterFeedback: _damageFloaterPrefab이 비어 있습니다. DamageFloater 프리팹을 연결하세요.", this);
            return;
        }

        if (_poolRoot == null)
        {
            Debug.LogError("DamageFloaterFeedback: _poolRoot가 비어 있습니다. --- Game --- 아래 Pool을 연결하세요.", this);
        }

        // 2. 풀을 만든다. (꺼낼 때 켜고, 돌려줄 때 끈다)
        _pool = new ObjectPool<DamageFloater>(
            () => Instantiate(_damageFloaterPrefab, _poolRoot),
            floater => floater.gameObject.SetActive(true),
            floater => floater.gameObject.SetActive(false),
            floater => DestroyIfAlive(floater),
            false,
            _prewarmCount,
            _maxSize);

        // 3. 돌려주는 콜백을 한 번만 만들어 재사용한다.
        _release = _pool.Release;

        // 4. 미리 만들어 두었다가 바로 돌려준다.
        List<DamageFloater> warmed = new List<DamageFloater>(_prewarmCount);
        for (int i = 0; i < _prewarmCount; i++)
        {
            warmed.Add(_pool.Get());
        }

        foreach (DamageFloater floater in warmed)
        {
            _pool.Release(floater);
        }
    }

    private static void DestroyIfAlive(DamageFloater floater)
    {
        // 이미 파괴된 오브젝트(플레이 종료 때 풀이 비워질 때)는 건너뛴다.
        if (floater != null)
        {
            Destroy(floater.gameObject);
        }
    }

    public void Play(ClickInfo clickInfo)
    {
        // 1. 풀이 없으면 조용히 넘기지 않고 오류를 남긴다.
        if (_pool == null)
        {
            Debug.LogError("DamageFloaterFeedback: 풀이 만들어지지 않아 재생할 수 없습니다. _damageFloaterPrefab을 확인하세요.", this);
            return;
        }

        // 2. 풀에서 꺼내 대미지 숫자를 띄운다. (끝나면 풀로 돌아온다)
        DamageFloater floater = _pool.Get();
        floater.Show(clickInfo, _release);
    }
}
