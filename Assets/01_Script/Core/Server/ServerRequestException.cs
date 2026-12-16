using System;

// 서버가 실패 응답을 돌려줬을 때 상태 코드를 함께 담아 던지는 예외. 호출한 쪽이 다시 시도할지 판단하는 데 쓴다.
public class ServerRequestException : InvalidOperationException
{
    public long StatusCode { get; }

    public ServerRequestException(string message, long statusCode) : base(message)
    {
        StatusCode = statusCode;
    }
}
