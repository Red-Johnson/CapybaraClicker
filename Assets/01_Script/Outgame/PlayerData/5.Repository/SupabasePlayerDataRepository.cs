using System;
using Cysharp.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

// Supabase player_data 테이블에서 진행 데이터를 직접 읽고 쓰는 저장소
public class SupabasePlayerDataRepository : ServerPlayerDataRepository
{
    private const string TablePath = "/rest/v1/player_data";

    private readonly string _accessToken;
    private readonly string _userId;
    private readonly Func<string, string, UniTask<ServerResponse>> _getAsync;
    private readonly Func<string, string, string, UniTask<ServerResponse>> _postAsync;

    // 로그인한 계정의 토큰과 ID로 만든다.
    public SupabasePlayerDataRepository(string accessToken, string userId) : this(
        accessToken,
        userId,
        SupabaseApi.GetAsync,
        SupabaseApi.UpsertAsync)
    {
    }

    // 읽기 함수(경로, 토큰)와 쓰기 함수(경로, 본문, 토큰). 테스트에서는 가짜로 바꾼다.
    public SupabasePlayerDataRepository(
        string accessToken,
        string userId,
        Func<string, string, UniTask<ServerResponse>> getAsync,
        Func<string, string, string, UniTask<ServerResponse>> postAsync) : base(accessToken)
    {
        _accessToken = accessToken;
        _userId = userId;
        _getAsync = getAsync;
        _postAsync = postAsync;
    }

    public override async UniTask LoadAsync()
    {
        // 1단계: 내 행의 data만 읽는다.
        ServerResponse response = await _getAsync($"{TablePath}?select=data&user_id=eq.{_userId}", _accessToken);

        // 2단계: 실패는 상태 코드를 담아 던진다. 불러오기에 실패하면 게임을 시작하지 않는다.
        if (!response.IsSuccess)
        {
            throw new ServerRequestException($"진행 데이터를 불러오지 못했습니다. ({response.StatusCode})", response.StatusCode);
        }

        // 3단계: 행이 없으면 저장된 적 없는 신규 유저이므로 기본 데이터로 시작한다.
        JArray rows;
        try
        {
            rows = JArray.Parse(response.Body);
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException("진행 데이터를 읽을 수 없습니다.", exception);
        }

        if (rows.Count == 0)
        {
            _data = new PlayerData();
            return;
        }

        // 4단계: 첫 행의 data를 진행 데이터로 읽는다.
        _data = PlayerData.FromJson(rows[0]["data"]?.ToString(Formatting.None));
    }

    public override UniTask<ServerResponse> SaveToServerAsync()
    {
        // 1단계: 보내는 순간의 값으로 계정 ID, 진행 데이터, 저장 시각을 한 행으로 묶는다.
        JObject row = new JObject
        {
            ["user_id"] = _userId,
            ["data"] = JObject.Parse(_data.ToJson()),
            ["updated_at"] = DateTime.UtcNow.ToString("o"),
        };

        // 2단계: 같은 계정의 행이 있으면 덮어쓰도록 보낸다.
        return _postAsync($"{TablePath}?on_conflict=user_id", row.ToString(Formatting.None), _accessToken);
    }
}
