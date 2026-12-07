// 이메일과 비밀번호로 가입을 시도하고, 이미 가입된 이메일이면 로그인으로 넘어가는 유스케이스.
public class LogInOrRegisterUseCase
{
    public AuthResult Execute(string email, string password)
    {
        // 1단계: 입력한 글자로 계정을 만든다.
        Account account = new Account(email, password);

        // 2단계: 먼저 가입을 시도한다.
        AuthResult result = AccountManager.Instance.Register(account);

        // 3단계: 이미 가입된 이메일이면 로그인을 시도한다.
        if (result.FailReason == AuthFailReason.EmailAlreadyExists)
        {
            result = AccountManager.Instance.LogIn(account);
        }

        // 4단계: 결과를 돌려준다.
        return result;
    }
}
