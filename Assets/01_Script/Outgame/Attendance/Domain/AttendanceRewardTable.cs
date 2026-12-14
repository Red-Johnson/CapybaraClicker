using System;

// 서버가 보낸 출석 보상 목록(DTO)을 검사해 일차별 Currency로 들고 있는 기획 값 테이블
public class AttendanceRewardTable
{
    private readonly Currency[] _rewards;

    private AttendanceRewardTable(Currency[] rewards)
    {
        _rewards = rewards;
    }

    // 일차(1~7)의 보상을 읽는다.
    public Currency Get(int day)
    {
        return _rewards[day - 1];
    }

    // 서버 응답(DTO)을 검사해 테이블로 만든다. 틀리면 InvalidOperationException을 던진다.
    public static AttendanceRewardTable FromDto(AttendanceRewardTableDTO dto)
    {
        // 1단계: 보상 목록이 없거나 7칸이 아니면 칸 수를 적어 예외를 던진다.
        if (dto == null || dto.rewards == null)
        {
            throw new InvalidOperationException("출석 보상 목록이 없습니다.");
        }

        if (dto.rewards.Count != Attendance.CycleLength)
        {
            throw new InvalidOperationException($"출석 보상은 {Attendance.CycleLength}칸이어야 합니다: {dto.rewards.Count}칸");
        }

        // 2단계: 칸마다 일차 번호로 자리를 찾아 Currency로 바꾼다. 서버가 순서를 섞어 보내도 일차 번호가 기준이다.
        Currency[] rewards = new Currency[Attendance.CycleLength];
        bool[] filled = new bool[Attendance.CycleLength];

        for (int i = 0; i < dto.rewards.Count; i++)
        {
            AttendanceRewardDTO reward = dto.rewards[i];

            // 비어 있는 칸은 몇 번째인지 적어 예외를 던진다.
            if (reward == null)
            {
                throw new InvalidOperationException($"{i + 1}번째 보상이 비어 있습니다.");
            }

            // 일차가 1~7이 아니거나 겹치면 예외를 던진다.
            if (reward.day < 1 || reward.day > Attendance.CycleLength || filled[reward.day - 1])
            {
                throw new InvalidOperationException($"{reward.day}일차 번호가 잘못됐거나 겹칩니다.");
            }

            rewards[reward.day - 1] = ToCurrency(reward);
            filled[reward.day - 1] = true;
        }

        return new AttendanceRewardTable(rewards);
    }

    // 보상 하나를 Currency로 바꾼다. 종류 이름을 모르거나 금액이 잘못이면 일차를 적어 예외를 던진다.
    private static Currency ToCurrency(AttendanceRewardDTO reward)
    {
        // 종류 이름은 CurrencyType의 이름과 같아야 한다. (대소문자는 무시, 숫자나 Count는 거부)
        string typeName = reward.type == null ? string.Empty : reward.type.Trim();
        if (!Enum.TryParse(typeName, true, out CurrencyType type)
            || !string.Equals(type.ToString(), typeName, StringComparison.OrdinalIgnoreCase)
            || type == CurrencyType.Count)
        {
            throw new InvalidOperationException($"{reward.day}일차 보상의 종류를 알 수 없습니다: {reward.type}");
        }

        try
        {
            return new Currency(type, reward.amount);
        }
        catch (ArgumentOutOfRangeException exception)
        {
            throw new InvalidOperationException($"{reward.day}일차 보상이 유효하지 않습니다.", exception);
        }
    }
}
