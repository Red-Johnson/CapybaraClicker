using System;
using System.Globalization;

// 큰 숫자를 1.50K, 2.30M처럼 줄여 적는 double 확장 메서드 모음
public static class NumberExtension
{
    // 1000배마다 붙는 단위. 인덱스 0은 단위 없음
    private static readonly string[] Suffixes =
    {
        "", "K", "M", "B", "T", "Qa", "Qi", "Sx", "Sp", "Oc", "No", "Dc"
    };

    // 값을 단위가 붙은 짧은 문자열로 바꾼다. (예: 1500 → 1.50K)
    public static string ToFormattedString(this double value)
    {
        // 1단계: 숫자가 아니거나 무한대면 그대로 적는다.
        if (double.IsNaN(value) || double.IsInfinity(value))
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        // 2단계: 반올림해도 1000 미만이면 소수 없이 그대로 적는다.
        double rounded = Math.Round(value, MidpointRounding.AwayFromZero);
        if (Math.Abs(rounded) < 1000)
        {
            return rounded.ToString("0", CultureInfo.InvariantCulture);
        }

        // 3단계: 1000 미만이 될 때까지 1000씩 나누며 단위를 올린다.
        double scaled = value;
        int index = 0;
        while (Math.Abs(scaled) >= 1000 && index < Suffixes.Length - 1)
        {
            scaled /= 1000;
            index++;
        }

        // 4단계: 자릿수 규칙대로 반올림한다.
        rounded = Math.Round(scaled, GetDecimals(scaled), MidpointRounding.AwayFromZero);

        // 5단계: 반올림해서 1000이 되면 다음 단위로 올린다.
        if (Math.Abs(rounded) >= 1000 && index < Suffixes.Length - 1)
        {
            rounded /= 1000;
            index++;
        }

        // 6단계: 반올림된 값 기준으로 소수 자릿수를 다시 정해 문자열을 만든다.
        string number = rounded.ToString("F" + GetDecimals(rounded), CultureInfo.InvariantCulture);
        return number + Suffixes[index];
    }

    // 100 이상이면 0자리, 10 이상이면 1자리, 그 아래면 2자리
    private static int GetDecimals(double scaled)
    {
        double abs = Math.Abs(scaled);
        if (abs >= 100)
        {
            return 0;
        }

        return abs >= 10 ? 1 : 2;
    }
}
