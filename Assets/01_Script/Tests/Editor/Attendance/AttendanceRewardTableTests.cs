using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// AttendanceRewardTableSO의 보상 표 검사(Validate)가 정해 둔 규칙대로 움직이는지 확인하는 테스트.
public class AttendanceRewardTableTests
{
    private const int ValidCount = 7;
    private const int BadDay = 3;

    // 유효한 보상 하나를 리플렉션으로 만든다. AttendanceReward는 값을 Inspector로만 받는다.
    private static AttendanceReward CreateReward(CurrencyType type, double amount)
    {
        AttendanceReward reward = new AttendanceReward();
        typeof(AttendanceReward).GetField("_currencyType", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(reward, type);
        typeof(AttendanceReward).GetField("_amount", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(reward, amount);
        return reward;
    }

    // 1·2·4·5일차는 골드 100, 3·6·7일차는 젬 5인 유효한 보상 7개 목록을 만든다.
    private static List<AttendanceReward> CreateValidRewards()
    {
        return new List<AttendanceReward>
        {
            CreateReward(CurrencyType.Gold, 100),
            CreateReward(CurrencyType.Gold, 100),
            CreateReward(CurrencyType.Gem, 5),
            CreateReward(CurrencyType.Gold, 100),
            CreateReward(CurrencyType.Gold, 100),
            CreateReward(CurrencyType.Gem, 5),
            CreateReward(CurrencyType.Gem, 5),
        };
    }

    // 보상 목록을 _rewards에 채운 테이블을 만든다.
    private static AttendanceRewardTableSO CreateTable(List<AttendanceReward> rewards)
    {
        AttendanceRewardTableSO table = ScriptableObject.CreateInstance<AttendanceRewardTableSO>();
        typeof(AttendanceRewardTableSO).GetField("_rewards", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(table, rewards);
        return table;
    }

    // 유효한 7개 중 해당 일차(1~7) 칸만 주어진 보상으로 바꾼 테이블을 만든다.
    private static AttendanceRewardTableSO CreateTableWithDay(int day, AttendanceReward reward)
    {
        List<AttendanceReward> rewards = CreateValidRewards();
        rewards[day - 1] = reward;
        return CreateTable(rewards);
    }

    // 유효한 보상을 주어진 개수만큼 채운 목록을 만든다.
    private static List<AttendanceReward> CreateRewardsOfCount(int count)
    {
        List<AttendanceReward> rewards = new List<AttendanceReward>();
        for (int i = 0; i < count; i++)
        {
            rewards.Add(CreateReward(CurrencyType.Gold, 100));
        }

        return rewards;
    }

    [Test]
    public void 유효한_보상_7개이면_예외가_나지_않는다()
    {
        // 준비: 1·2·4·5일차 골드 100, 3·6·7일차 젬 5인 보상 7개 테이블을 만든다.
        AttendanceRewardTableSO table = CreateTable(CreateValidRewards());

        // 실행·확인: 검사해도 예외가 나지 않아야 한다.
        Assert.DoesNotThrow(() => table.Validate());
    }

    [Test]
    public void 보상이_6개이면_InvalidOperationException이_난다()
    {
        // 준비: 보상 6개 테이블을 만든다.
        AttendanceRewardTableSO table = CreateTable(CreateRewardsOfCount(ValidCount - 1));

        // 실행·확인: 검사하면 InvalidOperationException이 나야 한다.
        Assert.Throws<InvalidOperationException>(() => table.Validate());
    }

    [Test]
    public void 보상이_8개이면_InvalidOperationException이_난다()
    {
        // 준비: 보상 8개 테이블을 만든다.
        AttendanceRewardTableSO table = CreateTable(CreateRewardsOfCount(ValidCount + 1));

        // 실행·확인: 검사하면 InvalidOperationException이 나야 한다.
        Assert.Throws<InvalidOperationException>(() => table.Validate());
    }

    [Test]
    public void 금액이_0인_보상이_섞인_7개이면_예외가_나지_않는다()
    {
        // 준비: 2일차 보상의 금액이 0인 테이블을 만든다.
        AttendanceRewardTableSO table = CreateTableWithDay(2, CreateReward(CurrencyType.Gold, 0));

        // 실행·확인: 검사해도 예외가 나지 않아야 한다.
        Assert.DoesNotThrow(() => table.Validate());
    }

    [Test]
    public void 종류가_젬이고_금액이_0인_보상이_섞인_7개이면_예외가_나지_않는다()
    {
        // 준비: 6일차 보상이 젬이고 금액이 0인 테이블을 만든다.
        AttendanceRewardTableSO table = CreateTableWithDay(6, CreateReward(CurrencyType.Gem, 0));

        // 실행·확인: 검사해도 예외가 나지 않아야 한다.
        Assert.DoesNotThrow(() => table.Validate());
    }

    [Test]
    public void 첫_칸만_금액이_음수이면_InvalidOperationException이_난다()
    {
        // 준비: 1일차 보상의 금액만 음수인 테이블을 만든다.
        AttendanceRewardTableSO table = CreateTableWithDay(1, CreateReward(CurrencyType.Gold, -1));

        // 실행·확인: 검사하면 InvalidOperationException이 나야 한다.
        Assert.Throws<InvalidOperationException>(() => table.Validate());
    }

    [Test]
    public void 마지막_칸만_금액이_음수이면_InvalidOperationException이_난다()
    {
        // 준비: 7일차 보상의 금액만 음수인 테이블을 만든다.
        AttendanceRewardTableSO table = CreateTableWithDay(7, CreateReward(CurrencyType.Gem, -1));

        // 실행·확인: 검사하면 InvalidOperationException이 나야 한다.
        Assert.Throws<InvalidOperationException>(() => table.Validate());
    }

    [Test]
    public void 보상이_0개이면_InvalidOperationException이_난다()
    {
        // 준비: 보상이 하나도 없는 테이블을 만든다.
        AttendanceRewardTableSO table = CreateTable(new List<AttendanceReward>());

        // 실행·확인: 검사하면 InvalidOperationException이 나야 한다.
        Assert.Throws<InvalidOperationException>(() => table.Validate());
    }

    [Test]
    public void 보상이_6개이면_예외_메시지에_6칸이_들어_있다()
    {
        // 준비: 보상 6개 테이블을 만든다.
        AttendanceRewardTableSO table = CreateTable(CreateRewardsOfCount(6));

        // 실행: 검사하고 난 예외를 받는다.
        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => table.Validate());

        // 확인: 메시지에 "6칸"이 들어 있어야 한다.
        Assert.That(exception.Message, Does.Contain("6칸"));
    }

    [Test]
    public void 일차_칸이_null이면_InvalidOperationException이_나고_메시지에_일차가_들어_있다()
    {
        // 준비: 4일차 칸이 null인 테이블을 만든다.
        AttendanceRewardTableSO table = CreateTableWithDay(4, null);

        // 실행: 검사하고 난 예외를 받는다.
        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => table.Validate());

        // 확인: 메시지에 "4일차"가 들어 있어야 한다.
        Assert.That(exception.Message, Does.Contain("4일차"));
    }

    [Test]
    public void 종류가_Count이면_InvalidOperationException이_난다()
    {
        // 준비: 3일차 칸의 종류가 Count인 테이블을 만든다.
        AttendanceRewardTableSO table = CreateTableWithDay(BadDay, CreateReward(CurrencyType.Count, 100));

        // 실행·확인: 검사하면 InvalidOperationException이 나야 한다.
        Assert.Throws<InvalidOperationException>(() => table.Validate());
    }

    [Test]
    public void 종류가_정의되지_않은_값이면_InvalidOperationException이_난다()
    {
        // 준비: 3일차 칸의 종류가 정의되지 않은 값(99)인 테이블을 만든다.
        AttendanceRewardTableSO table = CreateTableWithDay(BadDay, CreateReward((CurrencyType)99, 100));

        // 실행·확인: 검사하면 InvalidOperationException이 나야 한다.
        Assert.Throws<InvalidOperationException>(() => table.Validate());
    }

    [Test]
    public void 금액이_음수이면_InvalidOperationException이_나고_메시지에_일차가_들어_있다()
    {
        // 준비: 3일차 칸의 금액이 -1인 테이블을 만든다.
        AttendanceRewardTableSO table = CreateTableWithDay(BadDay, CreateReward(CurrencyType.Gem, -1));

        // 실행: 검사하고 난 예외를 받는다.
        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => table.Validate());

        // 확인: 메시지에 "3일차"가 들어 있어야 한다.
        Assert.That(exception.Message, Does.Contain("3일차"));
    }

    [Test]
    public void 금액이_NaN이면_InvalidOperationException이_난다()
    {
        // 준비: 3일차 칸의 금액이 NaN인 테이블을 만든다.
        AttendanceRewardTableSO table = CreateTableWithDay(BadDay, CreateReward(CurrencyType.Gem, double.NaN));

        // 실행·확인: 검사하면 InvalidOperationException이 나야 한다.
        Assert.Throws<InvalidOperationException>(() => table.Validate());
    }

    [Test]
    public void 금액이_무한대이면_InvalidOperationException이_난다()
    {
        // 준비: 3일차 칸의 금액이 무한대인 테이블을 만든다.
        AttendanceRewardTableSO table = CreateTableWithDay(BadDay, CreateReward(CurrencyType.Gem, double.PositiveInfinity));

        // 실행·확인: 검사하면 InvalidOperationException이 나야 한다.
        Assert.Throws<InvalidOperationException>(() => table.Validate());
    }

    [Test]
    public void 금액이_음수이면_InnerException이_ArgumentOutOfRangeException이다()
    {
        // 준비: 3일차 칸의 금액이 -1인 테이블을 만든다.
        AttendanceRewardTableSO table = CreateTableWithDay(BadDay, CreateReward(CurrencyType.Gem, -1));

        // 실행: 검사하고 난 예외를 받는다.
        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => table.Validate());

        // 확인: Currency가 던진 ArgumentOutOfRangeException이 InnerException에 담겨 있어야 한다.
        Assert.That(exception.InnerException, Is.TypeOf<ArgumentOutOfRangeException>());
    }

    [Test]
    public void 여러_칸이_잘못이면_가장_앞_칸의_일차가_메시지에_들어_있다()
    {
        // 준비: 2일차 금액이 -1이고 5일차 칸이 null인 테이블을 만든다.
        List<AttendanceReward> rewards = CreateValidRewards();
        rewards[1] = CreateReward(CurrencyType.Gold, -1);
        rewards[4] = null;
        AttendanceRewardTableSO table = CreateTable(rewards);

        // 실행: 검사하고 난 예외를 받는다.
        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => table.Validate());

        // 확인: 가장 앞 칸인 2일차가 메시지에 들어 있어야 한다.
        Assert.That(exception.Message, Does.Contain("2일차"));
    }
}
