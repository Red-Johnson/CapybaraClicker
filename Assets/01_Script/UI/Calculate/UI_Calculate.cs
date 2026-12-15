using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using System.Collections.Generic;
using UnityEngine.UI;
using Newtonsoft.Json.Linq;

// 입력한 두 수와 누른 버튼의 연산을 서버에 보내고, 돌려받은 계산 결과를 화면에 보여 주는 계산기
public class UI_Calculate : MonoBehaviour
{
    // 버튼마다 다른 연산을 부르기 위한 종류
    public enum OperationType
    {
        Add,
        Sub,
        Mul,
        Div,
    }

    [SerializeField] private string _url = "http://127.0.0.1:8000";

    [SerializeField] private TMP_InputField _number1Input;
    [SerializeField] private TMP_InputField _number2Input;
    [SerializeField] private Button _addButton;
    [SerializeField] private Button _subButton;
    [SerializeField] private Button _mulButton;
    [SerializeField] private Button _divButton;
    [SerializeField] private TextMeshProUGUI _resultText;

    private void Start()
    {
        // 버튼마다 연산 종류를 넘겨 같은 메서드를 부른다.
        _addButton.onClick.AddListener(() => OnOperationButtonClick(OperationType.Add));
        _subButton.onClick.AddListener(() => OnOperationButtonClick(OperationType.Sub));
        _mulButton.onClick.AddListener(() => OnOperationButtonClick(OperationType.Mul));
        _divButton.onClick.AddListener(() => OnOperationButtonClick(OperationType.Div));
    }

    // 버튼이 부르는 메서드라 async void로 둔다.
    private async void OnOperationButtonClick(OperationType type)
    {
        // 입력칸의 글자를 정수로 바꾼다.
        int number1 = int.Parse(_number1Input.text);
        int number2 = int.Parse(_number2Input.text);

        // 계산 결과를 서버에서 받아 온다.
        string result = await GetCalculateAsync(number1, number2, type);

        // 받지 못했으면 실패했다고 보여 주고 끝낸다.
        if (result == null)
        {
            _resultText.text = "계산하지 못했습니다";
            return;
        }

        // JSON 글자를 읽어(파싱) 키로 값을 꺼낼 수 있는 객체로 바꾼다.
        JObject json = JObject.Parse(result);

        // "result" 키의 값을 꺼내 화면에 넣는다.
        _resultText.text = json["result"].ToString();

        // 받은 계산 결과를 화면의 글자에 넣는다.
        // _resultText.text = result;
    }

    private async UniTask<string> GetCalculateAsync(int number1, int number2, OperationType type)
    {
        Dictionary<string, string> parameters = new Dictionary<string, string>
        {
            { "number1", number1.ToString() },
            { "number2", number2.ToString() }
        };

        string path = $"/{type.ToString().ToLowerInvariant()}";
        ServerResponse response = await ServerApi.GetAsync(path, parameters);
        return response.IsSuccess ? response.Body : null;
    }
}
