using System;
using System.Collections.Generic;
using NUnit.Framework;

// 서버가 보낸 출석 보상 목록(DTO)을 AttendanceRewardTable로 바꾸는 규칙(FromDto)이 정해 둔 대로 움직이는지 확인하는 테스트.
public class AttendanceRewardTableTests
{
    private const int ValidCount = 7;
    private const int BadDay = 3;

    private static AttendanceRewardDTO CreateReward(int day, string type, int amount)
    {
        return new AttendanceRewardDTO { day = day, type = type, amount = amount };
    }

    // 1·2·4·5일차는 골드 100, 3·6·7일차는 젬 5인 유효한 보상 7개 목록을 만든다.
    private static List<AttendanceRewardDTO> CreateValidRewards()
    {
        return new List<AttendanceRewardDTO>
        {
            CreateReward(1, "Gold", 100),
            CreateReward(2, "Gold", 100),
            CreateReward(3, "Gem", 5),
            CreateReward(4, "Gold", 100),
            CreateReward(5, "Gold", 100),
            CreateReward(6, "Gem", 5),
            CreateReward(7, "Gem", 5),
        };
    }

    private static AttendanceRewardTableDTO CreateDto(List<AttendanceRewardDTO> rewards)
    {
        return new AttendanceRewardTableDTO { rewards = rewards };
    }

    // 유효한 7개 중 해당 일차(1~7) 칸만 주어진 보상으로 바꾼 DTO를 만든다.
    private static AttendanceRewardTableDTO CreateDtoWithDay(int day, AttendanceRewardDTO reward)
    {
        List<AttendanceRewardDTO> rewards = CreateValidRewards();
        rewards[day - 1] = reward;
        return CreateDto(rewards);
    }

    [Test]
    public void 유효한_보상_7개이면_일차별_Currency로_바뀐다()
    {
        // 실행: 유효한 DTO로 테이블을 만든다.
        AttendanceRewardTable table = AttendanceRewardTable.FromDto(CreateDto(CreateValidRewards()));

        // 확인: 1일차는 골드 100, 3일차는 젬 5이어야 한다.
        Assert.That(table.Get(1), Is.EqualTo(new Currency(CurrencyType.Gold, 100)));
        Assert.That(table.Get(3), Is.EqualTo(new Currency(CurrencyType.Gem, 5)));
    }

    [Test]
    public void 서버가_순서를_섞어_보내도_일차_번호대로_담긴다()
    {
        // 준비: 1일차와 3일차 칸의 자리를 서로 바꾼다.
        List<AttendanceRewardDTO> rewards = CreateValidRewards();
        (rewards[0], rewards[2]) = (rewards[2], rewards[0]);

        // 실행: 테이블을 만든다.
        AttendanceRewardTable table = AttendanceRewardTable.FromDto(CreateDto(rewards));

        // 확인: 1일차는 여전히 골드 100이어야 한다.
        Assert.That(table.Get(1), Is.EqualTo(new Currency(CurrencyType.Gold, 100)));
    }

    [Test]
    public void 종류의_대소문자와_공백은_무시한다()
    {
        // 준비: 2일차 종류를 " gEm "으로 바꾼다.
        AttendanceRewardTableDTO dto = CreateDtoWithDay(2, CreateReward(2, " gEm ", 7));

        // 실행·확인: 젬 7로 읽혀야 한다.
        Assert.That(AttendanceRewardTable.FromDto(dto).Get(2), Is.EqualTo(new Currency(CurrencyType.Gem, 7)));
    }

    [Test]
    public void 금액이_0인_보상이_섞인_7개이면_예외가_나지_않는다()
    {
        // 준비: 2일차 금액이 0인 DTO를 만든다.
        AttendanceRewardTableDTO dto = CreateDtoWithDay(2, CreateReward(2, "Gold", 0));

        // 실행·확인: 예외가 나지 않아야 한다.
        Assert.DoesNotThrow(() => AttendanceRewardTable.FromDto(dto));
    }

    [Test]
    public void DTO가_null이면_InvalidOperationException이_난다()
    {
        Assert.Throws<InvalidOperationException>(() => AttendanceRewardTable.FromDto(null));
    }

    [Test]
    public void 보상_목록이_null이면_InvalidOperationException이_난다()
    {
        Assert.Throws<InvalidOperationException>(() => AttendanceRewardTable.FromDto(CreateDto(null)));
    }

    [Test]
    public void 보상이_6개이면_InvalidOperationException이_나고_메시지에_6칸이_들어_있다()
    {
        // 준비: 6개만 있는 DTO를 만든다.
        List<AttendanceRewardDTO> rewards = CreateValidRewards();
        rewards.RemoveAt(ValidCount - 1);

        // 실행: 변환하고 난 예외를 받는다.
        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => AttendanceRewardTable.FromDto(CreateDto(rewards)));

        // 확인: 메시지에 "6칸"이 들어 있어야 한다.
        Assert.That(exception.Message, Does.Contain("6칸"));
    }

    [Test]
    public void 보상이_8개이면_InvalidOperationException이_난다()
    {
        // 준비: 8개가 있는 DTO를 만든다.
        List<AttendanceRewardDTO> rewards = CreateValidRewards();
        rewards.Add(CreateReward(8, "Gold", 100));

        Assert.Throws<InvalidOperationException>(() => AttendanceRewardTable.FromDto(CreateDto(rewards)));
    }

    [Test]
    public void 칸이_null이면_InvalidOperationException이_난다()
    {
        Assert.Throws<InvalidOperationException>(() => AttendanceRewardTable.FromDto(CreateDtoWithDay(4, null)));
    }

    [Test]
    public void 일차가_범위_밖이면_InvalidOperationException이_난다()
    {
        Assert.Throws<InvalidOperationException>(() => AttendanceRewardTable.FromDto(CreateDtoWithDay(BadDay, CreateReward(8, "Gold", 100))));
    }

    [Test]
    public void 일차가_겹치면_InvalidOperationException이_난다()
    {
        // 준비: 3일차 칸이 2일차로 적혀 일차가 겹친다.
        Assert.Throws<InvalidOperationException>(() => AttendanceRewardTable.FromDto(CreateDtoWithDay(BadDay, CreateReward(2, "Gold", 100))));
    }

    [TestCase("Count")]
    [TestCase("Silver")]
    [TestCase("1")]
    [TestCase("")]
    [TestCase(null)]
    public void 알_수_없는_종류이면_InvalidOperationException이_나고_메시지에_일차가_들어_있다(string type)
    {
        // 준비: 3일차 종류가 잘못된 DTO를 만든다.
        AttendanceRewardTableDTO dto = CreateDtoWithDay(BadDay, CreateReward(BadDay, type, 100));

        // 실행: 변환하고 난 예외를 받는다.
        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => AttendanceRewardTable.FromDto(dto));

        // 확인: 메시지에 "3일차"가 들어 있어야 한다.
        Assert.That(exception.Message, Does.Contain("3일차"));
    }

    [Test]
    public void 금액이_음수이면_InvalidOperationException이_나고_InnerException이_ArgumentOutOfRangeException이다()
    {
        // 준비: 3일차 금액이 -1인 DTO를 만든다.
        AttendanceRewardTableDTO dto = CreateDtoWithDay(BadDay, CreateReward(BadDay, "Gem", -1));

        // 실행: 변환하고 난 예외를 받는다.
        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => AttendanceRewardTable.FromDto(dto));

        // 확인: 메시지에 "3일차"가, InnerException에 Currency의 예외가 들어 있어야 한다.
        Assert.That(exception.Message, Does.Contain("3일차"));
        Assert.That(exception.InnerException, Is.TypeOf<ArgumentOutOfRangeException>());
    }
}
