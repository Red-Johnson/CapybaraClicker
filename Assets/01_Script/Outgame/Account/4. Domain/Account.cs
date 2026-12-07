using System;

// 가입이나 로그인에 쓰는 이메일과 비밀번호를 한 값으로 묶은, 만든 뒤에는 바뀌지 않는 객체.
public sealed class Account
{
    private static readonly EmailSpecification EmailSpec = new EmailSpecification();
    private static readonly PasswordSpecification PasswordSpec = new PasswordSpecification();

    public string Email { get; }

    public string Password { get; }

    public Account(string email, string password)
    {
        // 1단계: 이메일이 비어 있으면 만들 수 없다.
        if (email == null)
        {
            throw new ArgumentNullException(nameof(email), "이메일이 비어 있습니다.");
        }

        // 2단계: 이메일과 비밀번호가 명세를 지키는지 확인한다. 틀리면 명세의 안내문으로 막는다. (비밀번호가 null이면 명세가 틀렸다고 답한다.)
        if (!EmailSpec.IsSatisfiedBy(email))
        {
            throw new ArgumentException(EmailSpec.ErrorMessage, nameof(email));
        }

        if (!PasswordSpec.IsSatisfiedBy(password))
        {
            throw new ArgumentException(PasswordSpec.ErrorMessage, nameof(password));
        }

        // 3단계: 이메일은 앞뒤 공백을 지우고 소문자로 맞춰 들고 있는다.
        Email = email.Trim().ToLowerInvariant();
        Password = password;
    }
}
