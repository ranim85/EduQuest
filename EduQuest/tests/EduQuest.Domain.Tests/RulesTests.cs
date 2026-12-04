using EduQuest.Domain.Catalog;
using EduQuest.Domain.Enums;
using EduQuest.Domain.Rules;

namespace EduQuest.Domain.Tests;

public class ProgressionRulesTests
{
    [Theory]
    [InlineData(1, 0)]
    [InlineData(2, 100)]
    [InlineData(3, 300)]
    [InlineData(5, 1000)]
    [InlineData(10, 4500)]
    public void Xp_curve_is_quadratic(int level, int expectedXp) =>
        Assert.Equal(expectedXp, ProgressionRules.XpRequiredForLevel(level));

    [Theory]
    [InlineData(0, 1)]
    [InlineData(99, 1)]
    [InlineData(100, 2)]
    [InlineData(299, 2)]
    [InlineData(300, 3)]
    [InlineData(1_000_000, ProgressionRules.MaxLevel)]
    public void Level_is_derived_from_xp(int xp, int expectedLevel) =>
        Assert.Equal(expectedLevel, ProgressionRules.LevelForXp(xp));

    [Theory]
    [InlineData(5, 5, 3)]
    [InlineData(4, 4, 3)]
    [InlineData(4, 5, 2)]
    [InlineData(3, 5, 1)]
    [InlineData(2, 5, 0)]
    [InlineData(0, 0, 0)]
    public void Stars_depend_on_accuracy(int correct, int total, int expectedStars) =>
        Assert.Equal(expectedStars, ProgressionRules.StarsFor(correct, total));

    [Fact]
    public void First_perfect_run_gets_a_bonus_and_replays_are_halved()
    {
        Assert.Equal(34, ProgressionRules.CoinsFor(correct: 5, stars: 3, alreadyMastered: false));
        Assert.Equal(12, ProgressionRules.CoinsFor(correct: 5, stars: 3, alreadyMastered: true));
        Assert.Equal(12, ProgressionRules.CoinsFor(correct: 3, stars: 1, alreadyMastered: false));
    }

    [Fact]
    public void Daily_chest_reward_grows_with_streak_and_is_capped()
    {
        Assert.Equal(30, ProgressionRules.DailyChestReward(1));
        Assert.Equal(90, ProgressionRules.DailyChestReward(7));
        Assert.Equal(90, ProgressionRules.DailyChestReward(30));
    }
}

public class AgePolicyTests
{
    [Theory]
    [InlineData(4, 1)]
    [InlineData(6, 3)]
    [InlineData(8, 5)]
    [InlineData(10, 7)]
    [InlineData(12, 9)]
    public void Base_difficulty_follows_age(int age, int expected) =>
        Assert.Equal(expected, AgePolicy.BaseDifficultyForAge(age));

    [Theory]
    [InlineData(4, AgeBand.Explorer)]
    [InlineData(6, AgeBand.Adventurer)]
    [InlineData(9, AgeBand.Champion)]
    [InlineData(12, AgeBand.Master)]
    public void Age_bands_cover_4_to_12(int age, AgeBand band) => Assert.Equal(band, AgePolicy.BandFor(age));

    [Theory]
    [InlineData(3, false)]
    [InlineData(4, true)]
    [InlineData(12, true)]
    [InlineData(13, false)]
    public void Only_ages_4_to_12_are_valid(int age, bool valid) => Assert.Equal(valid, AgePolicy.IsValidAge(age));

    [Fact]
    public void Pre_readers_get_fewer_questions_read_aloud()
    {
        Assert.Equal(4, AgePolicy.QuestionsPerChallenge(1));
        Assert.Equal(5, AgePolicy.QuestionsPerChallenge(6));
        Assert.True(AgePolicy.ShouldReadAloud(2));
        Assert.False(AgePolicy.ShouldReadAloud(6));
    }
}

public class CatalogTests
{
    [Fact]
    public void Codes_are_unique()
    {
        Assert.Equal(WorldCatalog.Zones.Count, WorldCatalog.Zones.Select(z => z.Code).Distinct().Count());
        Assert.Equal(AccessoryCatalog.Items.Count, AccessoryCatalog.Items.Select(i => i.Code).Distinct().Count());
        Assert.Equal(AchievementCatalog.Items.Count, AchievementCatalog.Items.Select(a => a.Code).Distinct().Count());
    }

    [Fact]
    public void Subject_zones_are_open_and_the_castle_needs_every_key()
    {
        foreach (var zone in WorldCatalog.Zones.Where(z => z.Subject != Subject.Mixed))
        {
            Assert.Equal(1, zone.RequiredLevel);
            Assert.Equal(0, zone.RequiredKeys);
        }
        Assert.Equal(4, WorldCatalog.KeysTotal);
        Assert.Equal(WorldCatalog.KeysTotal, WorldCatalog.Find("castle")!.RequiredKeys);
    }

    [Fact]
    public void Every_slot_has_at_least_one_item_affordable_early()
    {
        foreach (var slot in Enum.GetValues<AccessorySlot>())
            Assert.Contains(AccessoryCatalog.Items, i => i.Slot == slot && i.RequiredLevel <= 2);
    }

    [Fact]
    public void Later_stations_are_harder()
    {
        var zone = WorldCatalog.Zones[0];
        Assert.Equal(0, zone.StationDifficultyBonus(0));
        Assert.Equal(2, zone.StationDifficultyBonus(4));
    }
}
