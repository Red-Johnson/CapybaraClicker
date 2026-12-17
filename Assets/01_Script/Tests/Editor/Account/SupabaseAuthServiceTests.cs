using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using NUnit.Framework;

// Supabase Auth의 답(상태 코드와 본문)을 가입·로그인 결과로 바꾸는지 확인하는 테스트. Supabase 대신 가짜 답을 쓴다.
public class SupabaseAuthServiceTests
{
    private const string SignUpPath = "/auth/v1/signup";
    private const string LogInPath = "/auth/v1/token?grant_type=password";
    private const string TokenBody = "{\"access_token\":\"token123\",\"user\":{\"id\":\"uid-1\",\"email\":\"capy@example.com\"}}";
    private const string InvalidCredentialsBody = "{\"code\":400,\"error_code\":\"invalid_credentials\",\"msg\":\"Invalid login credentials\"}";
    private const string AlreadyExistsBody = "{\"code\":422,\"error_code\":\"user_already_exists\",\"msg\":\"User already registered\"}";

    // 경로별로 정해 둔 상태 코드와 본문으로 답하고, 받은 요청을 기록하는 가짜 Supabase.
    private class FakeSupabase
    {
        private readonly Dictionary<string, ServerResponse> _responses = new Dictionary<string, ServerResponse>();

        public List<string> Paths { get; } = new List<string>();
        public string Json { get; private set; }

        public FakeSupabase On(string path, long statusCode, string body)
        {
            _responses[path] = new ServerResponse(statusCode, body);
            return this;
        }

        public UniTask<ServerResponse> PostAsync(string path, string json)
        {
            Paths.Add(path);
            Json = json;
            return UniTask.FromResult(_responses[path]);
        }
    }

    private static readonly Account TestAccount = new Account("capy@example.com", "capy1234");

    [Test]
    public void 가입이_성공하면_바로_로그인해_토큰과_계정_ID를_돌려준다()
    {
        // 준비: 가입과 로그인 모두 성공하는 Supabase.
        FakeSupabase supabase = new FakeSupabase().On(SignUpPath, 200, "{}").On(LogInPath, 200, TokenBody);
        SupabaseAuthService service = new SupabaseAuthService(supabase.PostAsync);

        // 실행: 가입한다.
        AuthResult result = service.Register(TestAccount).GetAwaiter().GetResult();

        // 확인: 가입 다음에 로그인 경로를 부르고, 결과에 토큰·이메일·계정 ID가 들어 있다.
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(supabase.Paths, Is.EqualTo(new[] { SignUpPath, LogInPath }));
        Assert.That(result.AccessToken, Is.EqualTo("token123"));
        Assert.That(result.Email, Is.EqualTo("capy@example.com"));
        Assert.That(result.UserId, Is.EqualTo("uid-1"));
    }

    [Test]
    public void 가입이_422_user_already_exists이면_이미_있는_이메일로_실패한다()
    {
        // 준비: 이미 가입된 이메일이라고 답하는 Supabase.
        SupabaseAuthService service = new SupabaseAuthService(new FakeSupabase().On(SignUpPath, 422, AlreadyExistsBody).PostAsync);

        // 실행: 가입한다.
        AuthResult result = service.Register(TestAccount).GetAwaiter().GetResult();

        // 확인: EmailAlreadyExists로 실패한다.
        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.FailReason, Is.EqualTo(AuthFailReason.EmailAlreadyExists));
    }

    [Test]
    public void 로그인이_성공하면_이메일_토큰_계정_ID를_돌려준다()
    {
        // 준비: 로그인에 성공하는 Supabase.
        SupabaseAuthService service = new SupabaseAuthService(new FakeSupabase().On(LogInPath, 200, TokenBody).PostAsync);

        // 실행: 로그인한다.
        AuthResult result = service.LogIn(TestAccount).GetAwaiter().GetResult();

        // 확인: 응답에서 세 값을 읽는다.
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Email, Is.EqualTo("capy@example.com"));
        Assert.That(result.AccessToken, Is.EqualTo("token123"));
        Assert.That(result.UserId, Is.EqualTo("uid-1"));
    }

    [Test]
    public void 로그인이_400_invalid_credentials이면_비밀번호_오류로_실패한다()
    {
        // 준비: 자격 증명이 틀렸다고 답하는 Supabase.
        SupabaseAuthService service = new SupabaseAuthService(new FakeSupabase().On(LogInPath, 400, InvalidCredentialsBody).PostAsync);

        // 실행: 로그인한다.
        AuthResult result = service.LogIn(TestAccount).GetAwaiter().GetResult();

        // 확인: WrongPassword로 실패한다.
        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.FailReason, Is.EqualTo(AuthFailReason.WrongPassword));
    }

    [TestCase(0)]
    [TestCase(500)]
    public void 연결하지_못하거나_500이면_서버_오류로_실패한다(long statusCode)
    {
        // 준비: 연결 실패(0)나 500으로 답하는 Supabase.
        FakeSupabase supabase = new FakeSupabase().On(SignUpPath, statusCode, "").On(LogInPath, statusCode, "");
        SupabaseAuthService service = new SupabaseAuthService(supabase.PostAsync);

        // 실행: 가입과 로그인을 한다.
        AuthResult registerResult = service.Register(TestAccount).GetAwaiter().GetResult();
        AuthResult logInResult = service.LogIn(TestAccount).GetAwaiter().GetResult();

        // 확인: 둘 다 ServerError로 실패한다.
        Assert.That(registerResult.FailReason, Is.EqualTo(AuthFailReason.ServerError));
        Assert.That(logInResult.FailReason, Is.EqualTo(AuthFailReason.ServerError));
    }

    [Test]
    public void 로그인_응답에_토큰이_없으면_실패한다()
    {
        // 준비: 200인데 토큰이 없는 이상한 답.
        SupabaseAuthService service = new SupabaseAuthService(new FakeSupabase().On(LogInPath, 200, "{}").PostAsync);

        // 실행: 로그인한다.
        AuthResult result = service.LogIn(TestAccount).GetAwaiter().GetResult();

        // 확인: 성공으로 보지 않는다.
        Assert.That(result.IsSuccess, Is.False);
    }

    [Test]
    public void 이메일과_비밀번호를_JSON으로_보낸다()
    {
        // 준비: 요청을 기록하는 Supabase.
        FakeSupabase supabase = new FakeSupabase().On(LogInPath, 200, TokenBody);
        SupabaseAuthService service = new SupabaseAuthService(supabase.PostAsync);

        // 실행: 로그인한다.
        service.LogIn(TestAccount).GetAwaiter().GetResult();

        // 확인: 본문에 이메일과 비밀번호가 들어 있다.
        Assert.That(supabase.Json, Does.Contain("\"email\":\"capy@example.com\""));
        Assert.That(supabase.Json, Does.Contain("\"password\":\"capy1234\""));
    }
}
