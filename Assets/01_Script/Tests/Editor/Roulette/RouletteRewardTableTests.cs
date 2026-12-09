using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// RouletteRewardTableSO의 표 검사(Validate)와 아이콘 조회가 정해 둔 규칙대로 움직이는지 확인하는 테스트.
public class RouletteRewardTableTests
{
    private const int ValidCount = 6;
    private const int BadSlot = 3;

    private readonly List<UnityEngine.Object> _created = new List<UnityEngine.Object>();

    [TearDown]
    public void TearDown()
    {
        // 정리: 테스트가 만든 스프라이트, 텍스처, 테이블을 지운다.
        foreach (UnityEngine.Object created in _created)
        {
            UnityEngine.Object.DestroyImmediate(created);
        }

        _created.Clear();
    }

    // 보상 하나를 리플렉션으로 만든다. RouletteReward는 값을 Inspector로만 받는다.
    private static RouletteReward CreateReward(CurrencyType type, double amount, double weight)
    {
        RouletteReward reward = new RouletteReward();
        typeof(RouletteReward).GetField("_currencyType", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(reward, type);
        typeof(RouletteReward).GetField("_amount", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(reward, amount);
        typeof(RouletteReward).GetField("_weight", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(reward, weight);
        return reward;
    }

    // 종류와 스프라이트 하나를 묶은 아이콘 항목을 리플렉션으로 만든다.
    private static RouletteCurrencyIcon CreateIcon(CurrencyType type, Sprite sprite)
    {
        RouletteCurrencyIcon icon = new RouletteCurrencyIcon();
        typeof(RouletteCurrencyIcon).GetField("_currencyType", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(icon, type);
        typeof(RouletteCurrencyIcon).GetField("_sprite", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(icon, sprite);
        return icon;
    }

    // 1x1 텍스처로 테스트용 스프라이트를 만든다.
    private Sprite CreateSprite()
    {
        Texture2D texture = new Texture2D(1, 1);
        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, 1, 1), Vector2.zero);
        _created.Add(texture);
        _created.Add(sprite);
        return sprite;
    }

    // 젬 1, 2, 3, 5, 10, 30에 가중치가 모두 1인 유효한 보상 6개 목록을 만든다.
    private static List<RouletteReward> CreateValidRewards()
    {
        return new List<RouletteReward>
        {
            CreateReward(CurrencyType.Gem, 1, 1),
            CreateReward(CurrencyType.Gem, 2, 1),
            CreateReward(CurrencyType.Gem, 3, 1),
            CreateReward(CurrencyType.Gem, 5, 1),
            CreateReward(CurrencyType.Gem, 10, 1),
            CreateReward(CurrencyType.Gem, 30, 1),
        };
    }

    // 하루 횟수, 보상 목록, 아이콘 목록을 채운 테이블을 만든다.
    private RouletteRewardTableSO CreateTable(int dailySpinLimit, List<RouletteReward> rewards, List<RouletteCurrencyIcon> icons)
    {
        RouletteRewardTableSO table = ScriptableObject.CreateInstance<RouletteRewardTableSO>();
        _created.Add(table);
        typeof(RouletteRewardTableSO).GetField("_dailySpinLimit", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(table, dailySpinLimit);
        typeof(RouletteRewardTableSO).GetField("_rewards", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(table, rewards);
        typeof(RouletteRewardTableSO).GetField("_icons", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(table, icons);
        return table;
    }

    // 골드와 젬 아이콘이 모두 있는 목록을 만든다.
    private List<RouletteCurrencyIcon> CreateValidIcons()
    {
        return new List<RouletteCurrencyIcon>
        {
            CreateIcon(CurrencyType.Gold, CreateSprite()),
            CreateIcon(CurrencyType.Gem, CreateSprite()),
        };
    }

    // 유효한 표를 만든다. 하루 횟수 3, 보상 6개, 골드·젬 아이콘이 있다.
    private RouletteRewardTableSO CreateValidTable()
    {
        return CreateTable(3, CreateValidRewards(), CreateValidIcons());
    }

    // 유효한 6칸 중 해당 칸(1~6)만 주어진 보상으로 바꾼 표를 만든다.
    private RouletteRewardTableSO CreateTableWithSlot(int slot, RouletteReward reward)
    {
        List<RouletteReward> rewards = CreateValidRewards();
        rewards[slot - 1] = reward;
        return CreateTable(3, rewards, CreateValidIcons());
    }

    // 같은 보상을 주어진 개수만큼 채운 목록을 만든다.
    private static List<RouletteReward> CreateRewardsOfCount(int count)
    {
        List<RouletteReward> rewards = new List<RouletteReward>();
        for (int i = 0; i < count; i++)
        {
            rewards.Add(CreateReward(CurrencyType.Gem, 1, 1));
        }

        return rewards;
    }

    [Test]
    public void 유효한_6칸_표이면_예외가_나지_않는다()
    {
        // 준비: 하루 횟수 3, 보상 6개, 골드·젬 아이콘이 있는 표를 만든다.
        RouletteRewardTableSO table = CreateValidTable();

        // 실행·확인: 검사해도 예외가 나지 않아야 한다.
        Assert.DoesNotThrow(() => table.Validate());
    }

    [Test]
    public void 보상이_5개이면_InvalidOperationException이_난다()
    {
        // 준비: 보상 5개 표를 만든다.
        RouletteRewardTableSO table = CreateTable(3, CreateRewardsOfCount(ValidCount - 1), CreateValidIcons());

        // 실행·확인: 검사하면 InvalidOperationException이 나야 한다.
        Assert.Throws<InvalidOperationException>(() => table.Validate());
    }

    [Test]
    public void 보상이_7개이면_InvalidOperationException이_난다()
    {
        // 준비: 보상 7개 표를 만든다.
        RouletteRewardTableSO table = CreateTable(3, CreateRewardsOfCount(ValidCount + 1), CreateValidIcons());

        // 실행·확인: 검사하면 InvalidOperationException이 나야 한다.
        Assert.Throws<InvalidOperationException>(() => table.Validate());
    }

    [Test]
    public void 보상이_0개이면_InvalidOperationException이_난다()
    {
        // 준비: 보상이 하나도 없는 표를 만든다.
        RouletteRewardTableSO table = CreateTable(3, new List<RouletteReward>(), CreateValidIcons());

        // 실행·확인: 검사하면 InvalidOperationException이 나야 한다.
        Assert.Throws<InvalidOperationException>(() => table.Validate());
    }

    [Test]
    public void 보상이_5개이면_예외_메시지에_6칸이_들어_있다()
    {
        // 준비: 보상 5개 표를 만든다.
        RouletteRewardTableSO table = CreateTable(3, CreateRewardsOfCount(5), CreateValidIcons());

        // 실행: 검사하고 난 예외를 받는다.
        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => table.Validate());

        // 확인: 메시지에 "6칸"이 들어 있어야 한다.
        Assert.That(exception.Message, Does.Contain("6칸"));
    }

    [Test]
    public void 칸이_null이면_InvalidOperationException이_나고_메시지에_몇_번_칸인지_들어_있다()
    {
        // 준비: 4번 칸이 null인 표를 만든다.
        RouletteRewardTableSO table = CreateTableWithSlot(4, null);

        // 실행: 검사하고 난 예외를 받는다.
        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => table.Validate());

        // 확인: 메시지에 "4번 칸"이 들어 있어야 한다.
        Assert.That(exception.Message, Does.Contain("4번 칸"));
    }

    [Test]
    public void 금액이_0인_칸이_있으면_InvalidOperationException이_난다()
    {
        // 준비: 3번 칸의 금액이 0인 표를 만든다.
        RouletteRewardTableSO table = CreateTableWithSlot(BadSlot, CreateReward(CurrencyType.Gem, 0, 1));

        // 실행·확인: 검사하면 InvalidOperationException이 나야 한다. (Currency는 0을 허용하지만 룰렛 보상은 0보다 커야 한다)
        Assert.Throws<InvalidOperationException>(() => table.Validate());
    }

    [Test]
    public void 금액이_음수인_칸이_있으면_InvalidOperationException이_난다()
    {
        // 준비: 3번 칸의 금액이 -1인 표를 만든다.
        RouletteRewardTableSO table = CreateTableWithSlot(BadSlot, CreateReward(CurrencyType.Gem, -1, 1));

        // 실행·확인: 검사하면 InvalidOperationException이 나야 한다.
        Assert.Throws<InvalidOperationException>(() => table.Validate());
    }

    [Test]
    public void 금액이_NaN인_칸이_있으면_InvalidOperationException이_난다()
    {
        // 준비: 3번 칸의 금액이 NaN인 표를 만든다.
        RouletteRewardTableSO table = CreateTableWithSlot(BadSlot, CreateReward(CurrencyType.Gem, double.NaN, 1));

        // 실행·확인: 검사하면 InvalidOperationException이 나야 한다.
        Assert.Throws<InvalidOperationException>(() => table.Validate());
    }

    [Test]
    public void 금액이_무한대인_칸이_있으면_InvalidOperationException이_난다()
    {
        // 준비: 3번 칸의 금액이 무한대인 표를 만든다.
        RouletteRewardTableSO table = CreateTableWithSlot(BadSlot, CreateReward(CurrencyType.Gem, double.PositiveInfinity, 1));

        // 실행·확인: 검사하면 InvalidOperationException이 나야 한다.
        Assert.Throws<InvalidOperationException>(() => table.Validate());
    }

    [Test]
    public void 종류가_Count이면_InvalidOperationException이_난다()
    {
        // 준비: 3번 칸의 종류가 Count인 표를 만든다.
        RouletteRewardTableSO table = CreateTableWithSlot(BadSlot, CreateReward(CurrencyType.Count, 10, 1));

        // 실행·확인: 검사하면 InvalidOperationException이 나야 한다.
        Assert.Throws<InvalidOperationException>(() => table.Validate());
    }

    [Test]
    public void 종류가_정의되지_않은_값이면_InvalidOperationException이_난다()
    {
        // 준비: 3번 칸의 종류가 정의되지 않은 값(99)인 표를 만든다.
        RouletteRewardTableSO table = CreateTableWithSlot(BadSlot, CreateReward((CurrencyType)99, 10, 1));

        // 실행·확인: 검사하면 InvalidOperationException이 나야 한다.
        Assert.Throws<InvalidOperationException>(() => table.Validate());
    }

    [Test]
    public void 금액이_잘못이면_메시지에_몇_번_칸인지_들어_있다()
    {
        // 준비: 3번 칸의 금액이 -1인 표를 만든다.
        RouletteRewardTableSO table = CreateTableWithSlot(BadSlot, CreateReward(CurrencyType.Gem, -1, 1));

        // 실행: 검사하고 난 예외를 받는다.
        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => table.Validate());

        // 확인: 메시지에 "3번 칸"이 들어 있어야 한다.
        Assert.That(exception.Message, Does.Contain("3번 칸"));
    }

    [Test]
    public void 가중치가_음수인_칸이_있으면_InvalidOperationException이_난다()
    {
        // 준비: 3번 칸의 가중치가 -1인 표를 만든다.
        RouletteRewardTableSO table = CreateTableWithSlot(BadSlot, CreateReward(CurrencyType.Gem, 5, -1));

        // 실행·확인: 검사하면 InvalidOperationException이 나야 한다.
        Assert.Throws<InvalidOperationException>(() => table.Validate());
    }

    [Test]
    public void 가중치가_NaN인_칸이_있으면_InvalidOperationException이_난다()
    {
        // 준비: 3번 칸의 가중치가 NaN인 표를 만든다.
        RouletteRewardTableSO table = CreateTableWithSlot(BadSlot, CreateReward(CurrencyType.Gem, 5, double.NaN));

        // 실행·확인: 검사하면 InvalidOperationException이 나야 한다.
        Assert.Throws<InvalidOperationException>(() => table.Validate());
    }

    [Test]
    public void 가중치가_무한대인_칸이_있으면_InvalidOperationException이_난다()
    {
        // 준비: 3번 칸의 가중치가 무한대인 표를 만든다.
        RouletteRewardTableSO table = CreateTableWithSlot(BadSlot, CreateReward(CurrencyType.Gem, 5, double.PositiveInfinity));

        // 실행·확인: 검사하면 InvalidOperationException이 나야 한다.
        Assert.Throws<InvalidOperationException>(() => table.Validate());
    }

    [Test]
    public void 가중치가_모두_0이면_InvalidOperationException이_난다()
    {
        // 준비: 6칸의 가중치가 모두 0인 표를 만든다.
        List<RouletteReward> rewards = new List<RouletteReward>();
        for (int i = 0; i < ValidCount; i++)
        {
            rewards.Add(CreateReward(CurrencyType.Gem, 5, 0));
        }

        RouletteRewardTableSO table = CreateTable(3, rewards, CreateValidIcons());

        // 실행·확인: 가중치 합이 0이므로 검사하면 InvalidOperationException이 나야 한다.
        Assert.Throws<InvalidOperationException>(() => table.Validate());
    }

    [Test]
    public void 가중치가_0인_칸이_하나_있어도_합이_0보다_크면_예외가_나지_않는다()
    {
        // 준비: 3번 칸의 가중치만 0인 표를 만든다.
        RouletteRewardTableSO table = CreateTableWithSlot(BadSlot, CreateReward(CurrencyType.Gem, 5, 0));

        // 실행·확인: 가중치가 0인 칸은 뽑히지 않을 뿐 허용되므로 예외가 나지 않아야 한다.
        Assert.DoesNotThrow(() => table.Validate());
    }

    [Test]
    public void 하루_횟수가_0이면_InvalidOperationException이_난다()
    {
        // 준비: 하루 횟수가 0인 표를 만든다.
        RouletteRewardTableSO table = CreateTable(0, CreateValidRewards(), CreateValidIcons());

        // 실행·확인: 검사하면 InvalidOperationException이 나야 한다.
        Assert.Throws<InvalidOperationException>(() => table.Validate());
    }

    [Test]
    public void 하루_횟수가_음수이면_InvalidOperationException이_난다()
    {
        // 준비: 하루 횟수가 -1인 표를 만든다.
        RouletteRewardTableSO table = CreateTable(-1, CreateValidRewards(), CreateValidIcons());

        // 실행·확인: 검사하면 InvalidOperationException이 나야 한다.
        Assert.Throws<InvalidOperationException>(() => table.Validate());
    }

    [Test]
    public void 하루_횟수가_1이면_예외가_나지_않는다()
    {
        // 준비: 하루 횟수가 1인 표를 만든다.
        RouletteRewardTableSO table = CreateTable(1, CreateValidRewards(), CreateValidIcons());

        // 실행·확인: 가장 작은 유효한 횟수이므로 예외가 나지 않아야 한다.
        Assert.DoesNotThrow(() => table.Validate());
    }

    [Test]
    public void 쓰이는_종류의_아이콘이_목록에_없으면_InvalidOperationException이_난다()
    {
        // 준비: 보상은 젬을 쓰는데 아이콘 목록에는 골드만 있는 표를 만든다.
        List<RouletteCurrencyIcon> icons = new List<RouletteCurrencyIcon> { CreateIcon(CurrencyType.Gold, CreateSprite()) };
        RouletteRewardTableSO table = CreateTable(3, CreateValidRewards(), icons);

        // 실행·확인: 검사하면 InvalidOperationException이 나야 한다.
        Assert.Throws<InvalidOperationException>(() => table.Validate());
    }

    [Test]
    public void 쓰이는_종류의_아이콘_스프라이트가_null이면_InvalidOperationException이_난다()
    {
        // 준비: 젬 아이콘 항목은 있지만 스프라이트가 null인 표를 만든다.
        List<RouletteCurrencyIcon> icons = new List<RouletteCurrencyIcon>
        {
            CreateIcon(CurrencyType.Gold, CreateSprite()),
            CreateIcon(CurrencyType.Gem, null),
        };
        RouletteRewardTableSO table = CreateTable(3, CreateValidRewards(), icons);

        // 실행·확인: 검사하면 InvalidOperationException이 나야 한다.
        Assert.Throws<InvalidOperationException>(() => table.Validate());
    }

    [Test]
    public void 쓰이지_않는_종류의_아이콘이_없어도_예외가_나지_않는다()
    {
        // 준비: 보상이 모두 젬이고 아이콘 목록에 젬만 있는 표를 만든다.
        List<RouletteCurrencyIcon> icons = new List<RouletteCurrencyIcon> { CreateIcon(CurrencyType.Gem, CreateSprite()) };
        RouletteRewardTableSO table = CreateTable(3, CreateValidRewards(), icons);

        // 실행·확인: 골드를 쓰지 않으므로 골드 아이콘이 없어도 예외가 나지 않아야 한다.
        Assert.DoesNotThrow(() => table.Validate());
    }

    [Test]
    public void 여러_칸이_잘못이면_가장_앞_칸의_번호가_메시지에_들어_있다()
    {
        // 준비: 2번 칸의 금액이 -1이고 5번 칸이 null인 표를 만든다.
        List<RouletteReward> rewards = CreateValidRewards();
        rewards[1] = CreateReward(CurrencyType.Gem, -1, 1);
        rewards[4] = null;
        RouletteRewardTableSO table = CreateTable(3, rewards, CreateValidIcons());

        // 실행: 검사하고 난 예외를 받는다.
        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => table.Validate());

        // 확인: 가장 앞 칸인 2번 칸이 메시지에 들어 있어야 한다.
        Assert.That(exception.Message, Does.Contain("2번 칸"));
    }

    [Test]
    public void 아이콘을_종류로_조회하면_그_종류의_스프라이트가_나온다()
    {
        // 준비: 골드와 젬에 서로 다른 스프라이트를 둔 표를 만든다.
        Sprite goldSprite = CreateSprite();
        Sprite gemSprite = CreateSprite();
        List<RouletteCurrencyIcon> icons = new List<RouletteCurrencyIcon>
        {
            CreateIcon(CurrencyType.Gold, goldSprite),
            CreateIcon(CurrencyType.Gem, gemSprite),
        };
        RouletteRewardTableSO table = CreateTable(3, CreateValidRewards(), icons);

        // 실행·확인: 종류마다 자기 스프라이트가 나와야 한다.
        Assert.That(table.GetIcon(CurrencyType.Gold), Is.SameAs(goldSprite));
        Assert.That(table.GetIcon(CurrencyType.Gem), Is.SameAs(gemSprite));
    }

    [Test]
    public void 아이콘이_없는_종류를_조회하면_null이_나온다()
    {
        // 준비: 젬 아이콘만 있는 표를 만든다.
        List<RouletteCurrencyIcon> icons = new List<RouletteCurrencyIcon> { CreateIcon(CurrencyType.Gem, CreateSprite()) };
        RouletteRewardTableSO table = CreateTable(3, CreateValidRewards(), icons);

        // 실행·확인: 골드를 조회하면 null이 나와야 한다.
        Assert.That(table.GetIcon(CurrencyType.Gold), Is.Null);
    }
}
