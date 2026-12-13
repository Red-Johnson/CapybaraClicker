using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

// 오래 걸리는 일을 그 자리에서 기다리면 화면이 멈추는지 보는 연습 스크립트
public class TaskTest : MonoBehaviour
{
    [SerializeField] private Transform _cube;

    private void Start()
    {
        Debug.Log("카페에 오신 것을 환영합니다.");
    }

    private void Update()
    {
        // 네모를 계속 돌린다. 화면이 멈추면 네모도 멈춘다.
        _cube.Rotate(new Vector3(0, 0, 90f * Time.deltaTime));

        if (Pointer.current.press.wasReleasedThisFrame)
        {
            Debug.Log("1. 주문을 받았습니다.");
            
            // 코루틴: 커피를 맡겨 두고 바로 다음 줄로 간다.
            StartCoroutine(MakeCoffeeCoroutine());
            
            Debug.Log("3. 다음 손님을 받습니다.");
        }
    }

    private IEnumerator MakeCoffeeCoroutine()
    {
        yield return new WaitForSeconds(2f);
        Debug.Log("2. 커피가 완성되었습니다.");
    }
    
    // 시간이 오래 걸리는 일. 10억 번 더한다.
    private long MakeCoffee()
    {
        long sum = 0;
        for (long i = 0; i < 1000000000; i++)
        {
            sum += i;
        }

        return sum;
    }
}
