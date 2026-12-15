using System;
using Cysharp.Threading.Tasks;
using UnityEngine;

// 우리 서버에 가입과 로그인을 요청하는 인증 서비스
public class ServerAuthService : IAuthService
{
    private const string RegisterPath = "/auth/register";
    private const string LogInPath = "/auth/login";

    // 경로와 JSON 본문을 서버에 보내는 함수. 기본은 ServerApi.PostAsync이고, 테스트에서는 가짜로 바꾼다.
    private readonly Func<string, string, UniTask<ServerResponse>> _postAsync;

    public ServerAuthService() : this(ServerApi.PostAsync)
    {
    }

    public ServerAuthService(Func<string, string, UniTask<ServerResponse>> postAsync)
    {
        _postAsync = postAsync;
    }

    // 서버에 로그인을 요청한다. 서버는 없는 이메일과 틀린 비밀번호를 같은 401로 답하므로 WrongPassword로 본다.
    public async UniTask<AuthResult> LogIn(Account account)
    {
        // 1단계: 이메일과 비밀번호를 JSON으로 담아 로그인 경로로 보낸다.
        ServerResponse response = await Post(LogInPath, account);

        // 2단계: 상태 코드를 결과로 바꾼다.
        if (response.IsSuccess)
        {
            return new AuthResult(true, null);
        }

        if (response.StatusCode == 401)
        {
            return new AuthResult(false, AuthFailReason.WrongPassword);
        }

        return new AuthResult(false, AuthFailReason.ServerError);
    }

    // 서버에 가입을 요청한다. 400이면 이미 가입된 이메일이다.
    public async UniTask<AuthResult> Register(Account account)
    {
        // 1단계: 이메일과 비밀번호를 JSON으로 담아 가입 경로로 보낸다.
        ServerResponse response = await Post(RegisterPath, account);

        // 2단계: 상태 코드를 결과로 바꾼다.
        if (response.IsSuccess)
        {
            return new AuthResult(true, null);
        }

        if (response.StatusCode == 400)
        {
            return new AuthResult(false, AuthFailReason.EmailAlreadyExists);
        }

        return new AuthResult(false, AuthFailReason.ServerError);
    }

    // 서버는 로그인 상태를 기억하지 않으므로 지울 것이 없다.
    public void LogOut()
    {
    }

    // 계정을 JSON 본문으로 바꿔 해당 경로로 보낸다.
    private UniTask<ServerResponse> Post(string path, Account account)
    {
        string json = JsonUtility.ToJson(new AccountRequest(account.Email, account.Password));
        return _postAsync(path, json);
    }
}
