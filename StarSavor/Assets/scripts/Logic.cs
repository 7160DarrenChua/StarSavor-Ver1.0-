using System;
using System.Collections.Generic;

// 純規則，不碰畫面
public static class Logic
{
    public static readonly string[] Ids = { "orange", "green", "pink", "yellow", "blue", "brown", "purple", "gray" };
    public static readonly string[] Good = { "orange", "green", "pink", "yellow" };
    public const int PickCount = 3;
    public const int HintCount = 3;
    static readonly int[] Rates = { 0, 20, 50, 100 }; // 索引＝答對幾種

    public class Round
    {
        public string[] answer; // 三種好菌
        public int[] hints;     // 每種用第幾條提示
        public string[] order;  // 八種的位置
    }

    public static Random MakeRng(int seed = -1)
    {
        return seed >= 0 ? new Random(seed) : new Random(Guid.NewGuid().GetHashCode());
    }

    public static string[] Shuffled(string[] list, Random rng)
    {
        var a = (string[])list.Clone();
        for (int i = a.Length - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (a[i], a[j]) = (a[j], a[i]);
        }
        return a;
    }

    public static Round NewRound(Random rng)
    {
        var answer = new string[PickCount];
        Array.Copy(Shuffled(Good, rng), answer, PickCount);
        var hints = new int[PickCount];
        for (int i = 0; i < PickCount; i++) hints[i] = rng.Next(HintCount);
        return new Round { answer = answer, hints = hints, order = Shuffled(Ids, rng) };
    }

    public static int CountCorrect(string[] answer, IEnumerable<string> picked)
    {
        int n = 0;
        foreach (var id in picked)
            if (Array.IndexOf(answer, id) >= 0) n++;
        return n;
    }

    public static int SuccessRate(int correct) => Rates[Math.Max(0, Math.Min(PickCount, correct))];

    public static bool Roll(int rate, Random rng) => rng.Next(1, 101) <= rate;
}
