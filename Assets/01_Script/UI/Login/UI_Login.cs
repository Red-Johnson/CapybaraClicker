using System;
using System.Collections;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 로그인 화면의 입력 칸, 안내 글, 로그인 버튼을 인스펙터로 받아 가입과 로그인을 처리하고 Tab·Enter 키 조작도 받는 UI 클래스
public class UI_Login : MonoBehaviour
{
    [SerializeField] private TMP_InputField _emailInputField;
    [SerializeField] private TMP_InputField _passwordInputField;
    [SerializeField] private TextMeshProUGUI _messageText;
    [SerializeField] private Button _loginButton;
    [SerializeField] private GameObject _loginPanel;
    [SerializeField] private GameObject _loadingPanel;
    [SerializeField] private Slider _progressSlider;
    [SerializeField] private TextMeshProUGUI _progressText;

    // 진행 데이터를 끝내 불러오지 못했을 때 띄우는 팝업. 비워 두면 안내 글만 보이고 로그인 버튼이 다시 켜진다.
    [SerializeField] private UI_LoadFailedPopup _loadFailedPopup;

    private const string GameSceneName = "GameScene";

    // 비동기 로딩은 진행률이 0.9에서 멈추므로 이 값을 100%로 본다.
    private const float LoadProgressMax = 0.9f;

    private readonly LogInOrRegisterUseCase _logInOrRegisterUseCase = new LogInOrRegisterUseCase();
    private readonly ISpecification<string> _emailSpecification = new EmailSpecification();
    private readonly ISpecification<string> _passwordSpecification = new PasswordSpecification();

    // 이미 GameScene을 불러오는 중이면 true다.
    private bool _isLoading;

    private void Awake()
    {
        // 안내 글을 비워 둔다
        _messageText.text = string.Empty;

        // 로그인 버튼 클릭 이벤트를 연결한다
        _loginButton.onClick.AddListener(OnLoginButtonClicked);
    }

    private void Start()
    {
        // 0단계: 로그인 화면은 보이고 로딩 화면은 숨긴다
        _loginPanel.SetActive(true);
        _loadingPanel.SetActive(false);

        // 1단계: 글자를 칠 때마다 검사하도록 두 입력 칸을 구독한다
        _emailInputField.onValueChanged.AddListener(OnInputChanged);
        _passwordInputField.onValueChanged.AddListener(OnInputChanged);

        // 2단계: 시작 상태를 한 번 맞춘다
        Refresh();

        // 3단계: 마우스 없이 바로 칠 수 있게 이메일 칸에 포커스를 둔다
        FocusInputField(_emailInputField);
    }

    private void Update()
    {
        // 0단계: 불러오는 중이거나 키보드가 없으면 키 입력을 받지 않는다
        Keyboard keyboard = Keyboard.current;
        if (_isLoading || keyboard == null)
        {
            return;
        }

        // 1단계: Tab이면 이메일 → 비밀번호로, Shift+Tab이면 비밀번호 → 이메일로 포커스를 옮긴다
        if (keyboard.tabKey.wasPressedThisFrame)
        {
            bool isBack = keyboard.shiftKey.isPressed;
            FocusInputField(isBack ? _emailInputField : _passwordInputField);
        }

        // 2단계: Enter면 로그인 버튼을 누른 것처럼 처리한다
        if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
        {
            if (_loginButton.interactable)
            {
                OnLoginButtonClicked();
            }
        }
    }

    // 입력 칸을 선택하고 커서를 넣어 바로 칠 수 있게 한다
    private void FocusInputField(TMP_InputField inputField)
    {
        EventSystem.current?.SetSelectedGameObject(inputField.gameObject);
        inputField.ActivateInputField();
    }

    private void OnDestroy()
    {
        // 버튼과 입력 칸의 이벤트 연결을 해제한다
        _loginButton.onClick.RemoveListener(OnLoginButtonClicked);
        _emailInputField.onValueChanged.RemoveListener(OnInputChanged);
        _passwordInputField.onValueChanged.RemoveListener(OnInputChanged);
    }

    // 글자가 바뀔 때마다 안내 글과 버튼 상태를 다시 맞춘다
    private void OnInputChanged(string value)
    {
        Refresh();
    }

    // 틀린 칸의 안내문을 보여 주고, 맞을 때만 로그인 버튼을 누를 수 있게 한다
    private void Refresh()
    {
        string email = _emailInputField.text;
        string password = _passwordInputField.text;

        // 1단계: 아직 치지 않은 칸은 틀렸다고 알리지 않고, 틀린 칸의 안내문을 보여 준다
        if (email.Length > 0 && !_emailSpecification.IsSatisfiedBy(email))
        {
            _messageText.text = _emailSpecification.ErrorMessage;
        }
        else if (password.Length > 0 && !_passwordSpecification.IsSatisfiedBy(password))
        {
            _messageText.text = _passwordSpecification.ErrorMessage;
        }
        else
        {
            _messageText.text = string.Empty;
        }

        // 2단계: 불러오는 중이 아니고 둘 다 맞을 때만 버튼을 누를 수 있게 한다
        _loginButton.interactable = !_isLoading && _logInOrRegisterUseCase.CanExecute(email, password);
    }

    private async void OnLoginButtonClicked()
    {
        // 이미 게임 씬을 불러오는 중이면 아무것도 하지 않는다.
        if (_isLoading)
        {
            return;
        }

        // 답을 기다리는 동안 버튼을 다시 누르거나 입력 칸이 버튼을 다시 켜지 않게 한다.
        _isLoading = true;
        _loginButton.interactable = false;
        SetInputLock(true);

        // 두 칸의 글자를 유스케이스에 넘겨 가입 또는 로그인을 하고, 답을 기다린다.
        AuthResult result = await _logInOrRegisterUseCase.Execute(_emailInputField.text, _passwordInputField.text);

        // 기다리는 사이 Play를 멈추거나 씬이 바뀌어 화면이 사라졌으면 더 하지 않는다.
        if (this == null)
        {
            return;
        }

        // 실패하면 안내 글을 보여 주고 로그인 버튼을 다시 켠다.
        if (!result.IsSuccess)
        {
            _isLoading = false;
            _loginButton.interactable = true;
            SetInputLock(false);
            _messageText.text = "로그인에 실패했습니다.";
            return;
        }

        // 성공하면 안내 글과 Console에 로그인한 이메일을 남긴다.
        string message = $"로그인 성공! {AccountManager.Instance.Email}";
        _messageText.text = message;
        Debug.Log(message);

        // 서버에서 진행 데이터를 불러온다. 끝내 못 불러오면 게임 씬으로 넘어가지 않는다.
        bool isLoaded = await LoadPlayerDataAsync();
        if (this == null || !isLoaded)
        {
            return;
        }

        // 로딩 화면을 보이며 게임 씬을 불러온다.
        StartCoroutine(LoadGameSceneRoutine());
    }

    // 진행 데이터를 불러온다. 실패하면 팝업으로 다시 시도나 종료를 고르게 하고, 성공했을 때만 true를 돌려준다.
    private async UniTask<bool> LoadPlayerDataAsync()
    {
        // 1단계: 재시도할 때마다 안내 글을 바꾸도록 매니저의 알림을 구독한다.
        PlayerDataManager.Instance.OnLoadRetrying += OnLoadRetrying;
        try
        {
            while (true)
            {
                // 2단계: 불러오는 중이라고 알리고 불러온다. 재시도는 매니저가 알아서 한다.
                _messageText.text = "진행 데이터를 불러오는 중...";
                try
                {
                    await PlayerDataManager.Instance.LoadAsync();
                    return true;
                }
                catch (InvalidOperationException exception)
                {
                    Debug.LogWarning(exception.Message);

                    // 3단계: 기다리는 사이 화면이 사라졌으면 더 하지 않는다.
                    if (this == null)
                    {
                        return false;
                    }

                    // 4단계: 팝업이 없으면 안내 글만 보여 주고 로그인 버튼을 다시 켠다.
                    if (_loadFailedPopup == null)
                    {
                        _isLoading = false;
                        _loginButton.interactable = true;
                        SetInputLock(false);
                        _messageText.text = "진행 데이터를 불러오지 못했습니다.";
                        return false;
                    }

                    // 5단계: 팝업에서 종료를 고르면 끝내고, 다시 시도를 고르면 처음부터 반복한다.
                    bool retry = await _loadFailedPopup.ShowAsync("진행 데이터를 불러오지 못했습니다.\n다시 시도하거나 게임을 종료해 주세요.");
                    if (!retry)
                    {
                        QuitGame();
                        return false;
                    }
                }
            }
        }
        finally
        {
            // 6단계: 구독을 해제한다.
            if (PlayerDataManager.Instance != null)
            {
                PlayerDataManager.Instance.OnLoadRetrying -= OnLoadRetrying;
            }
        }
    }

    // 다시 시도하는 중이라고 안내 글에 보여 준다.
    private void OnLoadRetrying(int retryNumber, int maxRetry)
    {
        _messageText.text = $"서버에서 응답이 없어 다시 시도합니다. ({retryNumber}/{maxRetry})";
    }

    // 로그인 중에는 두 입력 칸을 잠그고, 끝나면 푼다.
    private void SetInputLock(bool locked)
    {
        _emailInputField.interactable = !locked;
        _passwordInputField.interactable = !locked;
    }

    // 게임을 끝낸다. 에디터에서는 Play를 멈춘다.
    private static void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // 로그인 화면을 로딩 화면으로 바꾸고 GameScene을 비동기로 불러오며 진행률을 보여 준다
    private IEnumerator LoadGameSceneRoutine()
    {
        // 1단계: 두 번 불러오지 않도록 막고 화면을 바꾼다
        _isLoading = true;
        _loginButton.interactable = false;
        _loginPanel.SetActive(false);
        _loadingPanel.SetActive(true);
        ShowProgress(0f);

        // 2단계: GameScene을 비동기로 불러온다
        AsyncOperation operation = SceneManager.LoadSceneAsync(GameSceneName);

        // 3단계: 다 불러올 때까지 진행률을 슬라이더와 글자로 보여 준다
        while (!operation.isDone)
        {
            ShowProgress(Mathf.Clamp01(operation.progress / LoadProgressMax));
            yield return null;
        }
    }

    // 진행률(0~1)을 슬라이더와 「72%」 같은 글자로 보여 준다
    private void ShowProgress(float progress)
    {
        _progressSlider.value = progress;
        _progressText.text = $"{Mathf.RoundToInt(progress * 100f)}%";
    }

    // 실패 이유를 한국어 안내 글로 바꾼다
    private static string GetFailMessage(AuthFailReason? reason)
    {
        return reason switch
        {
            AuthFailReason.EmailAlreadyExists => "이미 가입된 이메일입니다.",
            AuthFailReason.AccountNotFound => "가입되지 않은 계정입니다.",
            AuthFailReason.WrongPassword => "비밀번호가 맞지 않습니다.",
            _ => "알 수 없는 이유로 실패했습니다.",
        };
    }
}
