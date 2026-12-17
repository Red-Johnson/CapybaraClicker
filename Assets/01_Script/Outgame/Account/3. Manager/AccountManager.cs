using Cysharp.Threading.Tasks;

// 인증 서비스로 가입과 로그인을 맡기고, 로그인한 계정의 이메일과 토큰을 들고 있는 싱글톤 클래스.
public class AccountManager : SingletonBehaviour<AccountManager>
{
    // 가입과 로그인을 맡는 인증 서비스.
    private IAuthService _authService;

    // 로그인한 계정의 이메일. 로그인 전에는 null이다.
    public string Email { get; private set; }

    // 로그인할 때 서버가 발급한 토큰. 저장과 불러오기 요청에 담아 보낸다. 로그인 전에는 null이다.
    public string AccessToken { get; private set; }

    // 로그인한 계정의 고유 ID. 진행 데이터 행을 가리키는 데 쓴다. 로그인 전에는 null이다.
    public string UserId { get; private set; }

    public bool IsLoggedIn => !string.IsNullOrEmpty(AccessToken);

    protected override void Awake()
    {
        // 싱글톤 등록을 먼저 마친다.
        base.Awake();

        DontDestroyOnLoad(gameObject);

        // 인증 서비스를 만든다.
        _authService = new SupabaseAuthService();
    }

    public async UniTask<AuthResult> LogIn(Account account)
    {
        // 인증 서비스에 로그인을 맡기고 답을 기다린다.
        AuthResult result = await _authService.LogIn(account);

        // 결과의 이메일과 토큰을 들고 있는다. 실패하면 둘 다 null이다.
        Email = result.Email;
        AccessToken = result.AccessToken;
        UserId = result.UserId;

        // 결과를 그대로 돌려준다.
        return result;
    }

    public async UniTask<AuthResult> Register(Account account)
    {
        // 인증 서비스에 가입을 맡긴다.
        AuthResult result = await _authService.Register(account);

        // 가입에 성공하면 바로 로그인까지 하므로 결과에 이메일과 토큰이 들어 있다.
        Email = result.Email;
        AccessToken = result.AccessToken;
        UserId = result.UserId;

        // 결과를 그대로 돌려준다.
        return result;
    }

    public void LogOut()
    {
        // 인증 서비스에 로그아웃을 맡긴다.
        _authService.LogOut();

        // 들고 있던 이메일과 토큰을 비운다.
        Email = null;
        AccessToken = null;
        UserId = null;

        // 이전 계정의 진행 데이터가 다음 계정에 섞이지 않게 비운다.
        if (PlayerDataManager.Instance != null)
        {
            PlayerDataManager.Instance.Clear();
        }
    }
}