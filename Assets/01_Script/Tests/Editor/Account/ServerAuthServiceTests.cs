using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using NUnit.Framework;

// 서버의 답(상태 코드)을 가입·로그인 결과로 바꾸는지 확인하는 테스트. 서버 대신 가짜 답을 쓴다.
public class ServerAuthServiceTests
{
    // 요청 경로와 본문을 기록하고, 정해 둔 상태 코드로 답하는 가짜 서버.
    private class FakeServer
    {
        private readonly long _statusCode;

        public string Path { get; private set; }
        public string Json { get; private set; }
        public List<string> Paths { get; } = new List<string>();

        public FakeServer(long statusCode)
        {
            _statusCode = statusCode;
        }

        public UniTask<ServerResponse> PostAsync(string path, string json)
        {
            Path = path;
            Paths.Add(path);
            Json = json;
            return UniTask.FromResult(new ServerResponse(_statusCode, "{\"email\":\"capy@example.com\",\"access_token\":\"token123\"}"));
        }
    }

    private static readonly Account TestAccount = new Account("capy@example.com", "capy1234");

    [Test]
    public void 가입이_200이면_성공한다()
    {
        // 준비: 200으로 답하는 서버로 서비스를 만든다.
        FakeServer server = new FakeServer(200);
        ServerAuthService service = new ServerAuthService(server.PostAsync);

        // 실행: 가입한다.
        AuthResult result = service.Register(TestAccount).GetAwaiter().GetResult();

        // 확인: 성공이고 실패 이유가 없으며, 가입 뒤 로그인까지 해 토큰이 들어 있다.
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.FailReason, Is.Null);
        Assert.That(server.Paths, Is.EqualTo(new[] { "/auth/register", "/auth/login" }));
        Assert.That(result.AccessToken, Is.EqualTo("token123"));
    }

    [Test]
    public void 가입이_400이면_이미_있는_이메일로_실패한다()
    {
        // 준비: 400으로 답하는 서버로 서비스를 만든다.
        ServerAuthService service = new ServerAuthService(new FakeServer(400).PostAsync);

        // 실행: 가입한다.
        AuthResult result = service.Register(TestAccount).GetAwaiter().GetResult();

        // 확인: EmailAlreadyExists로 실패한다.
        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.FailReason, Is.EqualTo(AuthFailReason.EmailAlreadyExists));
    }

    [Test]
    public void 로그인이_200이면_성공한다()
    {
        // 준비: 200으로 답하는 서버로 서비스를 만든다.
        ServerAuthService service = new ServerAuthService(new FakeServer(200).PostAsync);

        // 실행: 로그인한다.
        AuthResult result = service.LogIn(TestAccount).GetAwaiter().GetResult();

        // 확인: 성공이고 이메일과 토큰이 들어 있다.
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Email, Is.EqualTo("capy@example.com"));
        Assert.That(result.AccessToken, Is.EqualTo("token123"));
    }

    [Test]
    public void 로그인이_401이면_비밀번호_오류로_실패한다()
    {
        // 준비: 401로 답하는 서버로 서비스를 만든다. 서버는 없는 이메일과 틀린 비밀번호를 같은 401로 답한다.
        ServerAuthService service = new ServerAuthService(new FakeServer(401).PostAsync);

        // 실행: 로그인한다.
        AuthResult result = service.LogIn(TestAccount).GetAwaiter().GetResult();

        // 확인: WrongPassword로 실패한다.
        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.FailReason, Is.EqualTo(AuthFailReason.WrongPassword));
    }

    [TestCase(0)]
    [TestCase(500)]
    public void 서버에_닿지_못하거나_500이면_서버_오류로_실패한다(long statusCode)
    {
        // 준비: 연결 실패(0)나 500으로 답하는 서버로 서비스를 만든다.
        ServerAuthService service = new ServerAuthService(new FakeServer(statusCode).PostAsync);

        // 실행: 가입과 로그인을 한다.
        AuthResult registerResult = service.Register(TestAccount).GetAwaiter().GetResult();
        AuthResult logInResult = service.LogIn(TestAccount).GetAwaiter().GetResult();

        // 확인: 둘 다 ServerError로 실패한다.
        Assert.That(registerResult.FailReason, Is.EqualTo(AuthFailReason.ServerError));
        Assert.That(logInResult.FailReason, Is.EqualTo(AuthFailReason.ServerError));
    }

    [Test]
    public void 가입은_register_경로로_이메일과_비밀번호를_JSON으로_보낸다()
    {
        // 준비: 요청을 기록하는 서버로 서비스를 만든다.
        FakeServer server = new FakeServer(200);
        ServerAuthService service = new ServerAuthService(server.PostAsync);

        // 실행: 가입한다.
        service.Register(TestAccount).GetAwaiter().GetResult();

        // 확인: 첫 요청의 경로와 본문이 맞다.
        Assert.That(server.Paths[0], Is.EqualTo("/auth/register"));
        Assert.That(server.Json, Does.Contain("\"email\":\"capy@example.com\""));
        Assert.That(server.Json, Does.Contain("\"password\":\"capy1234\""));
    }

    [Test]
    public void 로그인은_login_경로로_보낸다()
    {
        // 준비: 요청을 기록하는 서버로 서비스를 만든다.
        FakeServer server = new FakeServer(200);
        ServerAuthService service = new ServerAuthService(server.PostAsync);

        // 실행: 로그인한다.
        service.LogIn(TestAccount).GetAwaiter().GetResult();

        // 확인: 경로가 맞다.
        Assert.That(server.Path, Is.EqualTo("/auth/login"));
    }
}
