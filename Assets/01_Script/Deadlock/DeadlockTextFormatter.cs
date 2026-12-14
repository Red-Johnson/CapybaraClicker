using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

// 영웅·아이템 데이터를 도감 화면에 보여 줄 글자(TMP 서식)로 바꾸는 도우미
public static class DeadlockTextFormatter
{
    public const string WeaponSlot = "weapon";
    public const string VitalitySlot = "vitality";
    public const string SpiritSlot = "spirit";

    private const string HighlightHex = "#FFD966";
    private const string DimHex = "#9AA0AE";
    private const string EmptyText = "정보 없음";
    private const string CooldownKey = "AbilityCooldown";

    private static readonly Regex SvgRegex = new(@"<svg[\s\S]*?</svg>", RegexOptions.IgnoreCase);
    private static readonly Regex BreakRegex = new(@"<br\s*/?>", RegexOptions.IgnoreCase);
    private static readonly Regex SpanOpenRegex = new(@"<span[^>]*>", RegexOptions.IgnoreCase);
    private static readonly Regex SpanCloseRegex = new(@"</span>", RegexOptions.IgnoreCase);
    private static readonly Regex StyleColorRegex = new(@"color:\s*(#[0-9a-fA-F]{3,8})");
    private static readonly Regex OtherTagRegex = new(@"<(?!/?(?:color|b)\b)[^>]*>");
    private static readonly Regex NumberRegex = new(@"-?\d+(?:\.\d+)?");
    private static readonly Regex TokenRegex = new(@"\{[^}]*\}");

    // 역할별 필터 버튼의 순서. 인스펙터의 역할 버튼 배열이 이 순서를 따른다
    public static readonly string[] HeroTypes = { "mystic", "marksman", "brawler", "healer", "assassin" };

    // 영웅 유형 이름을 한국어로 바꾼다
    public static string HeroTypeLabel(string heroType)
    {
        return heroType switch
        {
            "mystic" => "신비",
            "marksman" => "사수",
            "brawler" => "투사",
            "healer" => "치유사",
            "assassin" => "암살자",
            _ => heroType,
        };
    }

    // 아이템 슬롯 이름을 한국어로 바꾼다
    public static string SlotLabel(string slotType)
    {
        return slotType switch
        {
            WeaponSlot => "무기",
            VitalitySlot => "활력",
            SpiritSlot => "정신",
            _ => slotType,
        };
    }

    // 슬롯마다 다른 대표색을 돌려준다
    public static Color SlotColor(string slotType)
    {
        return slotType switch
        {
            WeaponSlot => ParseColor("#E8A33D", Color.white),
            VitalitySlot => ParseColor("#6FBF4A", Color.white),
            SpiritSlot => ParseColor("#A06BE0", Color.white),
            _ => Color.white,
        };
    }

    // "#RRGGBB" 글자를 색으로 바꾼다. 읽지 못하면 fallback을 돌려준다
    public static Color ParseColor(string hex, Color fallback)
    {
        if (!string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex, out Color color))
        {
            return color;
        }

        return fallback;
    }

    // 영웅 상세 화면 위쪽에 고정으로 보여 줄 머리글을 만든다. 모든 영웅이 같은 줄 구성이다
    // (유형·총기·난이도 / 태그 / 역할). 역할 정보가 없는 영웅은 "정보 없음"으로 채운다
    public static string BuildHeroHeader(HeroDTO hero, Color accent)
    {
        StringBuilder builder = new();

        // 1줄: 유형, 총기, 난이도
        builder.AppendLine($"<color={DimHex}>유형</color> {HeroTypeLabel(hero.HeroType)}    " +
                           $"<color={DimHex}>총기</color> {hero.GunTag}    " +
                           $"<color={DimHex}>난이도</color> {new string('★', Mathf.Clamp(hero.Complexity, 0, 5))}");

        // 2줄: 태그를 해시태그 모양으로, 영웅의 테마 색상으로 보여 준다
        builder.AppendLine($"<color=#{ColorUtility.ToHtmlStringRGB(accent)}>#{string.Join("  #", hero.Tags ?? new List<string>())}</color>");

        // 3줄: 역할. 없으면 "정보 없음"
        string role = CleanHtml(hero.Description?.Role);
        builder.Append($"<color={HighlightHex}>역할</color>  {(role.Length > 0 ? role : EmptyText)}");

        return builder.ToString();
    }

    // 영웅 상세 화면의 스크롤 영역에 들어갈 본문(플레이 방식 → 배경 이야기)을 만든다.
    // 두 섹션 모두 항상 나오며, 내용이 없으면 "정보 없음"으로 채운다
    public static string BuildHeroBody(HeroDTO hero)
    {
        StringBuilder builder = new();
        AppendSection(builder, "플레이 방식", hero.Description?.Playstyle, EmptyText);
        AppendSection(builder, "배경 이야기", hero.Description?.Lore, EmptyText);

        // 맨 앞의 빈 줄은 뺀다
        return builder.ToString().TrimStart('\r', '\n');
    }

    // 아이템 상세 화면 위쪽에 고정으로 보여 줄 머리글(슬롯·티어·가격)을 만든다
    public static string BuildItemHeader(ItemDTO item)
    {
        return $"<color={DimHex}>슬롯</color> {SlotLabel(item.ItemSlotType)}    " +
               $"<color={DimHex}>티어</color> {item.ItemTier}    " +
               $"<color={DimHex}>가격</color> 영혼 {item.Cost:N0}";
    }

    // 아이템 상세 화면의 스크롤 영역에 들어갈 설명과 수치를 만든다
    public static string BuildItemBody(ItemDTO item)
    {
        StringBuilder builder = new();

        // 설명이 있는 항목만 붙인다
        if (item.Description != null)
        {
            AppendSection(builder, "효과", item.Description.Desc);
            AppendSection(builder, "액티브", item.Description.Active);
            AppendSection(builder, "패시브", item.Description.Passive);
            AppendSection(builder, "추가 효과", item.Description.Desc2);
        }

        // 이름이 있는 수치를 한 줄씩 붙인다
        List<string> lines = BuildPropertyLines(item.Properties);

        if (lines.Count > 0)
        {
            builder.AppendLine();
            builder.AppendLine($"<color={HighlightHex}>수치</color>");

            foreach (string line in lines)
            {
                builder.AppendLine(line);
            }
        }

        // 맨 앞의 빈 줄은 뺀다
        return builder.ToString().TrimStart('\r', '\n');
    }

    // 스킬 종류를 한국어로 바꾼다
    public static string AbilityTypeLabel(string abilityType)
    {
        return abilityType switch
        {
            "signature" => "스킬",
            "ultimate" => "궁극기",
            _ => abilityType,
        };
    }

    // 스킬 상세 화면 위쪽에 고정으로 보여 줄 머리글(종류·쿨다운)을 만든다
    public static string BuildAbilityHeader(AbilityDTO ability)
    {
        string header = $"<color={DimHex}>종류</color> {AbilityTypeLabel(ability.AbilityType)}";

        // 쿨다운이 있는 스킬만 쿨다운을 한 줄 뒤에 붙인다. 패시브처럼 쿨다운이 없으면 붙이지 않는다
        if (ability.Properties != null && ability.Properties.TryGetValue(CooldownKey, out ItemPropertyDTO cooldown))
        {
            List<string> lines = BuildPropertyLines(new Dictionary<string, ItemPropertyDTO> { [CooldownKey] = cooldown });

            if (lines.Count > 0)
            {
                header += $"    {lines[0]}";
            }
        }

        return header;
    }

    // 스킬 상세 화면의 스크롤 영역에 들어갈 설명, 수치, 티어 업그레이드를 만든다
    public static string BuildAbilityBody(AbilityDTO ability)
    {
        StringBuilder builder = new();

        // 설명이 없으면 "정보 없음"으로 채운다
        AppendSection(builder, "설명", ability.Description?.Desc, EmptyText);

        // 수치는 쿨다운(머리글에 있음)을 뺀 이름 있는 값만 한 줄씩 붙인다
        List<string> lines = BuildPropertyLines(ability.Properties?
            .Where(pair => pair.Key != CooldownKey)
            .ToDictionary(pair => pair.Key, pair => pair.Value));

        if (lines.Count > 0)
        {
            builder.AppendLine();
            builder.AppendLine($"<color={HighlightHex}>수치</color>");

            foreach (string line in lines)
            {
                builder.AppendLine(line);
            }
        }

        // 티어 1, 2, 3 업그레이드를 순서대로 붙인다. 티어 2, 3은 설명 글이 있으면 그것을 쓴다
        StringBuilder upgrades = new();

        for (int tier = 1; tier <= 3; tier++)
        {
            string text = tier switch
            {
                2 => CleanHtml(ability.Description?.T2Desc),
                3 => CleanHtml(ability.Description?.T3Desc),
                _ => string.Empty,
            };

            if (text.Length == 0)
            {
                text = FormatUpgrade(ability, tier - 1);
            }

            if (text.Length > 0)
            {
                upgrades.AppendLine($"<color={DimHex}>티어 {tier}</color>  {text}");
            }
        }

        if (upgrades.Length > 0)
        {
            builder.AppendLine();
            builder.AppendLine($"<color={HighlightHex}>업그레이드</color>");
            builder.Append(upgrades);
        }

        // 맨 앞의 빈 줄은 뺀다
        return builder.ToString().TrimStart('\r', '\n');
    }

    // 업그레이드 한 단계의 수치 변화를 "쿨다운 -12초, 충전 +2" 모양으로 만든다. 없으면 빈 글자를 돌려준다
    private static string FormatUpgrade(AbilityDTO ability, int index)
    {
        if (ability.Upgrades == null || index >= ability.Upgrades.Count || ability.Upgrades[index].PropertyUpgrades == null)
        {
            return string.Empty;
        }

        List<string> parts = new();

        foreach (AbilityPropertyUpgradeDTO upgrade in ability.Upgrades[index].PropertyUpgrades)
        {
            // 이름은 수치 목록에서 한국어 라벨과 단위를 찾아 쓴다. 못 찾으면 원래 이름을 쓴다
            ItemPropertyDTO property = null;
            ability.Properties?.TryGetValue(upgrade.Name, out property);
            string label = string.IsNullOrEmpty(property?.Label) ? upgrade.Name : property.Label;
            string bonus = upgrade.Bonus ?? string.Empty;
            string sign = bonus.StartsWith("-") || bonus.StartsWith("+") ? string.Empty : "+";
            parts.Add($"{label} {sign}{bonus}{property?.Postfix}");
        }

        return string.Join(", ", parts);
    }

    // 아이템 설명 HTML을 TMP가 읽는 서식으로 정리한다
    public static string CleanHtml(string html)
    {
        if (string.IsNullOrEmpty(html))
        {
            return string.Empty;
        }

        // 1. 인라인 SVG 아이콘은 글자로 보여 줄 수 없으니 지운다
        string text = SvgRegex.Replace(html, string.Empty);

        // 2. 줄바꿈 태그는 줄바꿈 문자로 바꾼다
        text = BreakRegex.Replace(text, "\n");

        // 3. span은 색 태그로 바꾼다. style에 색이 있으면 그 색을, 없으면 강조색을 쓴다
        text = SpanOpenRegex.Replace(text, match =>
        {
            Match colorMatch = StyleColorRegex.Match(match.Value);
            string hex = colorMatch.Success ? ExpandHex(colorMatch.Groups[1].Value) : HighlightHex;
            return $"<color={hex}>";
        });
        text = SpanCloseRegex.Replace(text, "</color>");

        // 4. TMP가 모르는 나머지 태그는 지운다
        return OtherTagRegex.Replace(text, string.Empty).Trim();
    }

    // 제목과 본문을 한 덩어리로 붙인다. 본문이 비어 있으면 붙이지 않는다
    // emptyText가 있으면 본문이 비어 있어도 그 글자로 채워 붙이고, 없으면(null) 섹션을 뺀다
    private static void AppendSection(StringBuilder builder, string title, string html, string emptyText = null)
    {
        string body = CleanHtml(html);

        if (body.Length == 0)
        {
            if (emptyText == null)
            {
                return;
            }

            body = $"<color={DimHex}>{emptyText}</color>";
        }

        builder.AppendLine();
        builder.AppendLine($"<color={HighlightHex}>{title}</color>");
        builder.AppendLine(body);
    }

    // 이름이 있는 수치만 "이름  값" 줄로 만든다
    private static List<string> BuildPropertyLines(Dictionary<string, ItemPropertyDTO> properties)
    {
        List<string> lines = new();

        if (properties == null)
        {
            return lines;
        }

        foreach (ItemPropertyDTO property in properties.Values)
        {
            if (string.IsNullOrEmpty(property.Label) || string.IsNullOrEmpty(property.Value))
            {
                continue;
            }

            // 값이 0인 수치는 보여 줄 의미가 없으니 건너뛴다
            string value = property.Value;
            Match number = NumberRegex.Match(value);

            if (number.Success && double.Parse(number.Value, CultureInfo.InvariantCulture) == 0d)
            {
                continue;
            }

            // 값이 이미 단위로 끝나면 단위를 또 붙이지 않는다
            if (!string.IsNullOrEmpty(property.Postfix) && !value.EndsWith(property.Postfix))
            {
                value += property.Postfix;
            }

            // 앞붙이 "{s:sign}"은 양수일 때만 "+"로 바꾸고, 그 밖의 {토큰}은 지운다
            string prefix = value.StartsWith("-") ? string.Empty : (property.Prefix ?? string.Empty).Replace("{s:sign}", "+");
            prefix = TokenRegex.Replace(prefix, string.Empty);

            lines.Add($"<color={DimHex}>{property.Label}</color>  {prefix}{value}");
        }

        return lines;
    }

    // "#0F9"처럼 짧은 색 글자를 "#00FF99"로 늘린다
    private static string ExpandHex(string hex)
    {
        if (hex.Length != 4)
        {
            return hex;
        }

        return $"#{hex[1]}{hex[1]}{hex[2]}{hex[2]}{hex[3]}{hex[3]}";
    }
}
