using EduQuest.Application.Abstractions;

namespace EduQuest.Application.Common;

public sealed class SystemRandomSource : IRandomSource
{
    public int Next(int minInclusive, int maxExclusive) => Random.Shared.Next(minInclusive, maxExclusive);
}

public sealed class SeededRandomSource(int seed) : IRandomSource
{
    private readonly Random _random = new(seed);
    public int Next(int minInclusive, int maxExclusive) => _random.Next(minInclusive, maxExclusive);
}

public sealed class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}

public static class RandomExtensions
{
    public static T Pick<T>(this IRandomSource rng, IReadOnlyList<T> items) => items[rng.Next(0, items.Count)];

    public static bool Chance(this IRandomSource rng, int percent) => rng.Next(0, 100) < percent;

    /// <summary>Fisher–Yates shuffle (in place).</summary>
    public static void Shuffle<T>(this IRandomSource rng, IList<T> items)
    {
        for (var i = items.Count - 1; i > 0; i--)
        {
            var j = rng.Next(0, i + 1);
            (items[i], items[j]) = (items[j], items[i]);
        }
    }

    public static List<T> Sample<T>(this IRandomSource rng, IEnumerable<T> source, int count)
    {
        var list = source.ToList();
        rng.Shuffle(list);
        return list.Take(count).ToList();
    }
}
