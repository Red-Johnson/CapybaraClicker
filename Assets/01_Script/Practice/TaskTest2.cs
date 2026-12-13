using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;

// 오래 걸리는 계산을 Task로 맡기고, 끝나면 결과를 돌려받는 연습 스크립트
public class TaskTest2 : MonoBehaviour
{
    [SerializeField] private Transform _cube;

    private void Start()
    {
        Debug.Log("카페에 오신 것을 환영합니다.");
        
    }
    
    // await를 쓰려고 async를 붙인다. Update는 Unity가 부르므로 async void로 둔다.
    private async void Update()
    {
        // 네모를 계속 돌린다. 화면이 멈추면 네모도 멈춘다.
        _cube.Rotate(new Vector3(0, 0, 90f * Time.deltaTime));

        if (Pointer.current.press.wasReleasedThisFrame)
        {
            Debug.Log("주문을 받았습니다.");

            // MakeCoffee를 다른 일꾼에게 맡기고, 끝날 때까지 기다렸다가 결과를 받는다
            long sum = await Task.Run(MakeCoffee);
            Debug.Log($"커피가 나왔습니다! {sum}");
        }
    }
    
    // 시간이 오래 걸리는 일. 10억 번 더한다
    private long MakeCoffee()
    {
        long sum = 0;

        for (long i = 0; i < 1_000_000_000; i++)
        {
            sum += i;
        }

        return sum;
    }
}

