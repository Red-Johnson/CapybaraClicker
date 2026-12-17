public class AuthResult
{
    public bool IsSuccess { get; }
    public AuthFailReason? FailReason { get; }
    public string Email { get; }
    public string AccessToken { get; }

    // 로그인한 계정의 고유 ID. Supabase에 진행 데이터를 저장할 때 행을 가리키는 데 쓴다.
    public string UserId { get; }

    public AuthResult(bool isSuccess, AuthFailReason? failReason, string email = null, string accessToken = null, string userId = null)
    {
        IsSuccess = isSuccess;
        FailReason = failReason;
        Email = email;
        AccessToken = accessToken;
        UserId = userId;
    }
}
