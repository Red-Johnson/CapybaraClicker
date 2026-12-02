using UnityEngine;

// MonoBehaviour를 씬 안의 유일한 인스턴스로 만들어 주는 제네릭 싱글톤 기반 클래스
public abstract class SingletonBehaviour<T> : MonoBehaviour where T : SingletonBehaviour<T>
{
    private static T _instance;
    public static T Instance => _instance;

    protected virtual void Awake()
    {
        // 이미 다른 인스턴스가 있으면 이 오브젝트를 없앤다
        if (_instance != null && _instance != this)
        {
            Destroy(this.gameObject);
            return;
        }

        // 처음 만들어진 인스턴스를 등록한다
        _instance = (T)this;
    }
}
