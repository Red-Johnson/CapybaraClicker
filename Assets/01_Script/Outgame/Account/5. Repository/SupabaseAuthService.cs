using System;
using Cysharp.Threading.Tasks;
using UnityEngine;

// Supabase Auth에 직접 가입과 로그인을 요청하는 인증 서비스
public class SupabaseAuthService : IAuthService
{
    private const string SignUpPath = "/auth/v1/signup";
    private const string LogInPath = "/auth/v1/token?grant_type=password";

    // 경로와 JSON 본문을 Supabase에 보내는 함수. 기본은 SupabaseApi.PostAsync이고, 테스트에서는 가짜로 바꾼다.
    private readonly Func<string, string, UniTask<ServerResponse>> _postAsync;

    public SupabaseAuthService() : this((path, json) => SupabaseApi.PostAsync(path, json))
    {
    }

    public SupabaseAuthService(Func<string, string, UniTask<ServerResponse>> postAsync)
    {
        _postAsync = postAsync;
    }

    // 로그인 성공 응답에서 읽는 값
    [Serializable]
    public class TokenResponse
    {
        public string access_token;
        public User user;
    }

    [Serializable]
    public class User
    {
        public string id;
        public string email;
    }

    // 실패 응답에서 이유를 읽는 값
    [Serializable]
    public class ErrorResponse
    {
        public string error_code;
    }

    // Supabase에 로그인을 요청한다. 없는 이메일과 틀린 비밀번호는 같은 invalid_credentials로 답한다.
    public async UniTask<AuthResult> LogIn(Account account)
    {
        // 1단계: 이메일과 비밀번호를 JSON으로 담아 로그인 경로로 보낸다.
        ServerResponse response = await Post(LogInPath, account);

        // 2단계: 실패하면 이유 코드를 결과로 바꾼다.
        if (!response.IsSuccess)
        {
            return new AuthResult(false, ReadErrorCode(response.Body) == "invalid_credentials"
                ? AuthFailReason.WrongPassword
                : AuthFailReason.ServerError);
        }

        // 3단계: 성공 응답에서 토큰, 이메일, 계정 ID를 읽는다.
        TokenResponse token = JsonUtility.FromJson<TokenResponse>(response.Body);
        if (token == null || token.user == null || string.IsNullOrEmpty(token.access_token) || string.IsNullOrEmpty(token.user.email))
        {
            return new AuthResult(false, null);
        }

        return new AuthResult(true, null, token.user.email, token.access_token, token.user.id);
    }

    // Supabase에 가입을 요청하고, 성공하면 바로 로그인한다. user_already_exists면 이미 가입된 이메일이다.
    public async UniTask<AuthResult> Register(Account account)
    {
        // 1단계: 이메일과 비밀번호를 JSON으로 담아 가입 경로로 보낸다.
        ServerResponse response = await Post(SignUpPath, account);

        // 2단계: 성공하면 바로 로그인해 토큰을 받는다.
        if (response.IsSuccess)
        {
            return await LogIn(account);
        }

        // 3단계: 실패하면 이유 코드를 결과로 바꾼다.
        return new AuthResult(false, ReadErrorCode(response.Body) == "user_already_exists"
            ? AuthFailReason.EmailAlreadyExists
            : AuthFailReason.ServerError);
    }

    // 토큰은 AccountManager가 비우므로 여기서 지울 것이 없다.
    public void LogOut()
    {
    }

    // 계정을 JSON 본문으로 바꿔 해당 경로로 보낸다.
    private UniTask<ServerResponse> Post(string path, Account account)
    {
        string json = JsonUtility.ToJson(new AccountRequest(account.Email, account.Password));
        return _postAsync(path, json);
    }

    // 실패 본문에서 error_code를 읽는다. 본문이 비었거나 JSON이 아니면 빈 문자열이다.
    private static string ReadErrorCode(string body)
    {
        if (string.IsNullOrEmpty(body))
        {
            return string.Empty;
        }

        try
        {
            return JsonUtility.FromJson<ErrorResponse>(body)?.error_code ?? string.Empty;
        }
        catch (ArgumentException)
        {
            return string.Empty;
        }
    }
}
