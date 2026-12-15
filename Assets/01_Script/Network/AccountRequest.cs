using System;

// 가입과 로그인 요청에 담아 보낼 본문. 필드 이름을 JSON 키와 같게 짓는다.
[Serializable]
public class AccountRequest
{
    public string email;
    public string password;

    public AccountRequest(string email, string password)
    {
        this.email = email;
        this.password = password;
    }
}
