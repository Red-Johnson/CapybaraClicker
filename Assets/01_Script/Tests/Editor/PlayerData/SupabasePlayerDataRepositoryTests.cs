using Cysharp.Threading.Tasks;
using NUnit.Framework;

// Supabase player_data의 답을 진행 데이터로 바꾸고, 저장 요청을 올바른 모양으로 만드는지 확인하는 테스트. 가짜 Supabase를 쓴다.
public class SupabasePlayerDataRepositoryTests
{
    private const string TablePath = "/rest/v1/player_data";

    // 정해 둔 답을 돌려주고, 받은 요청을 기록하는 가짜 Supabase.
    private class FakeSupabase
    {
        private readonly ServerResponse _response;

        public string GetPath { get; private set; }
        public string PostPath { get; private set; }
        public string PostJson { get; private set; }
        public string Token { get; private set; }

        public FakeSupabase(long statusCode, string body)
        {
            _response = new ServerResponse(statusCode, body);
        }

        public UniTask<ServerResponse> GetAsync(string path, string token)
        {
            GetPath = path;
            Token = token;
            return UniTask.FromResult(_response);
        }

        public UniTask<ServerResponse> PostAsync(string path, string json, string token)
        {
            PostPath = path;
            PostJson = json;
            Token = token;
            return UniTask.FromResult(_response);
        }
    }

    private static SupabasePlayerDataRepository Create(FakeSupabase supabase)
    {
        return new SupabasePlayerDataRepository("token123", "uid-1", supabase.GetAsync, supabase.PostAsync);
    }

    [Test]
    public void 불러오면_행의_data에서_재화를_읽는다()
    {
        // 준비: 오리 계정의 행 한 개를 돌려주는 Supabase.
        FakeSupabase supabase = new FakeSupabase(200, "[{\"data\":{\"currencies\":{\"Gold\":100,\"Gem\":0},\"upgrades\":{}}}]");
        SupabasePlayerDataRepository repository = Create(supabase);

        // 실행: 불러온다.
        repository.LoadAsync().GetAwaiter().GetResult();

        // 확인: 골드가 100이고, 토큰을 실어 테이블 경로를 읽었다.
        Assert.That(repository.Load(CurrencyType.Gold), Is.EqualTo(100));
        Assert.That(supabase.Token, Is.EqualTo("token123"));
        Assert.That(supabase.GetPath, Does.StartWith(TablePath));
        Assert.That(supabase.GetPath, Does.Contain("select=data"));
    }

    [Test]
    public void 행이_없으면_기본_데이터로_시작한다()
    {
        // 준비: 저장한 적 없는 계정이라 빈 배열을 돌려주는 Supabase.
        SupabasePlayerDataRepository repository = Create(new FakeSupabase(200, "[]"));

        // 실행: 불러온다.
        repository.LoadAsync().GetAwaiter().GetResult();

        // 확인: 재화는 0이다.
        Assert.That(repository.Load(CurrencyType.Gold), Is.EqualTo(0));
    }

    [TestCase(0)]
    [TestCase(401)]
    [TestCase(500)]
    public void 불러오기가_실패하면_상태_코드를_담아_던진다(long statusCode)
    {
        // 준비: 실패로 답하는 Supabase.
        SupabasePlayerDataRepository repository = Create(new FakeSupabase(statusCode, ""));

        // 실행과 확인: 상태 코드가 든 예외가 난다. 재시도 여부는 이 코드로 정한다.
        ServerRequestException exception = Assert.Throws<ServerRequestException>(() => repository.LoadAsync().GetAwaiter().GetResult());
        Assert.That(exception.StatusCode, Is.EqualTo(statusCode));
    }

    [Test]
    public void 저장하면_user_id와_data를_담아_upsert_경로로_보낸다()
    {
        // 준비: 성공으로 답하는 Supabase와 골드 50을 가진 저장소.
        FakeSupabase supabase = new FakeSupabase(201, "");
        SupabasePlayerDataRepository repository = Create(supabase);
        repository.Save(CurrencyType.Gold, 50);

        // 실행: 저장한다.
        ServerResponse response = repository.SaveToServerAsync().GetAwaiter().GetResult();

        // 확인: user_id 충돌 기준 경로로, 계정 ID와 data와 저장 시각을 보낸다.
        Assert.That(response.IsSuccess, Is.True);
        Assert.That(supabase.PostPath, Is.EqualTo(TablePath + "?on_conflict=user_id"));
        Assert.That(supabase.PostJson, Does.Contain("\"user_id\":\"uid-1\""));
        Assert.That(supabase.PostJson, Does.Contain("\"Gold\":50"));
        Assert.That(supabase.PostJson, Does.Contain("\"updated_at\""));
        Assert.That(supabase.Token, Is.EqualTo("token123"));
    }
}
