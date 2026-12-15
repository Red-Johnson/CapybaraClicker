using System;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using Cysharp.Threading.Tasks;

// PlayerPrefs에 계정을 저장해 두고 가입과 로그인을 처리하는 인증 서비스
public class LocalAuthService : IAuthService
{
    private const string KeyPrefix = "Account_";

    // 지금 로그인한 이메일. 로그인하지 않았으면 null이다.
    private string _loggedInEmail;

    // 이메일과 비밀번호가 저장된 계정과 맞는지 보고 로그인한다.
    public UniTask<AuthResult> LogIn(Account account)
    {
        // 1단계: 가입된 계정이 없으면 실패한다.
        string savedHash = PlayerPrefs.GetString(KeyPrefix + account.Email, string.Empty);
        if (string.IsNullOrEmpty(savedHash))
        {
            return UniTask.FromResult(new AuthResult(false, AuthFailReason.AccountNotFound));
        }

        // 2단계: 비밀번호가 다르면 실패한다.
        if (savedHash != Hash(account.Password))
        {
            return UniTask.FromResult(new AuthResult(false, AuthFailReason.WrongPassword));
        }

        // 3단계: 로그인한 이메일을 기억하고 성공을 돌려준다.
        _loggedInEmail = account.Email;
        return UniTask.FromResult(new AuthResult(true, null));
    }

    // 새 계정을 저장한다. 이미 가입된 이메일이면 실패한다.
    public UniTask<AuthResult> Register(Account account)
    {
        // 1단계: 이미 가입된 이메일이면 실패한다.
        if (PlayerPrefs.HasKey(KeyPrefix + account.Email))
        {
            return UniTask.FromResult(new AuthResult(false, AuthFailReason.EmailAlreadyExists));
        }

        // 2단계: 비밀번호는 원문 대신 해시로 저장한다.
        PlayerPrefs.SetString(KeyPrefix + account.Email, Hash(account.Password));
        PlayerPrefs.Save();

        // 3단계: 성공을 돌려준다.
        return UniTask.FromResult(new AuthResult(true, null));
    }

    // 로그인한 계정을 비운다.
    public void LogOut()
    {
        _loggedInEmail = null;
    }

    // 비밀번호를 SHA256 해시 문자열로 바꾼다.
    private static string Hash(string password)
    {
        // 1단계: 문자열을 바이트로 바꿔 해시를 구한다.
        using SHA256 sha256 = SHA256.Create();
        byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));

        // 2단계: 저장하기 쉽게 문자열로 바꾼다.
        return Convert.ToBase64String(bytes);
    }
}
