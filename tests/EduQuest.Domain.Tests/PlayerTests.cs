using EduQuest.Domain.Catalog;
using EduQuest.Domain.Common;
using EduQuest.Domain.Entities;
using EduQuest.Domain.Enums;

namespace EduQuest.Domain.Tests;

public class PlayerTests
{
    private static readonly DateTime Now = new(2026, 11, 30, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Today = DateOnly.FromDateTime(Now);
    private static ZoneDefinition Beach => WorldCatalog.Find("beach")!;
    private static ZoneDefinition Forest => WorldCatalog.Find("forest")!;

    private static Player NewPlayer(int age = 6) =>
        Player.Create(Guid.NewGuid(), "Lina", age, GameLanguage.French, "#FF8800", Now);

    private static SessionOutcome Play(Player p, ZoneDefinition zone, int station, int correct, int total = 5) =>
        p.CompleteChallenge(zone, station, zone.Subject, correct, total, p.EffectiveDifficulty(zone.Subject), Now);

    // ---------------------------------------------------------------- creation & settings

    [Fact]
    public void New_player_starts_level_1_with_a_welcome_gift()
    {
        var p = NewPlayer();
        Assert.Equal(1, p.Level);
        Assert.Equal(50, p.Coins);
        Assert.Equal("#FF8800", p.AvatarColor);
    }

    [Theory]
    [InlineData("A", 6, "#FF8800", DomainErrors.InvalidName)]
    [InlineData("Lina", 3, "#FF8800", DomainErrors.InvalidAge)]
    [InlineData("Lina", 13, "#FF8800", DomainErrors.InvalidAge)]
    [InlineData("Lina", 6, "orange", DomainErrors.InvalidColor)]
    public void Invalid_profiles_are_rejected(string name, int age, string color, string expectedCode)
    {
        var ex = Assert.Throws<DomainException>(() => Player.Create(Guid.NewGuid(), name, age, GameLanguage.French, color, Now));
        Assert.Equal(expectedCode, ex.Code);
    }

    [Fact]
    public void Daily_limit_must_be_reasonable()
    {
        var p = NewPlayer();
        var ex = Assert.Throws<DomainException>(() =>
            p.UpdateSettings("Lina", 6, GameLanguage.French, DifficultyPreference.Normal, 500, "#FF8800"));
        Assert.Equal(DomainErrors.InvalidLimit, ex.Code);
    }

    // ---------------------------------------------------------------- difficulty

    [Theory]
    [InlineData(6, DifficultyPreference.Normal, 3)]
    [InlineData(6, DifficultyPreference.Harder, 5)]
    [InlineData(6, DifficultyPreference.Easier, 1)]
    [InlineData(4, DifficultyPreference.Easier, 1)]
    [InlineData(12, DifficultyPreference.Harder, 10)]
    public void Difficulty_combines_age_and_parent_preference(int age, DifficultyPreference pref, int expected)
    {
        var p = NewPlayer(age);
        p.UpdateSettings("Lina", age, GameLanguage.French, pref, 0, "#FF8800");
        Assert.Equal(expected, p.EffectiveDifficulty(Subject.Math));
    }

    [Fact]
    public void Difficulty_adapts_to_results()
    {
        var p = NewPlayer(6);
        Play(p, Beach, 0, 5);
        Assert.Equal(3, p.EffectiveDifficulty(Subject.Math));   // one excellent session is not enough
        Play(p, Beach, 1, 5);
        Assert.Equal(4, p.EffectiveDifficulty(Subject.Math));   // two in a row: level up
        Play(p, Beach, 2, 1);
        Assert.Equal(3, p.EffectiveDifficulty(Subject.Math));   // struggling: immediately easier
        Assert.Equal(3, p.EffectiveDifficulty(Subject.Language)); // other subjects are independent
    }

    // ---------------------------------------------------------------- world progression

    [Fact]
    public void Stations_open_one_after_another()
    {
        var p = NewPlayer();
        Assert.True(p.IsStationUnlocked(Beach, 0));
        Assert.False(p.IsStationUnlocked(Beach, 1));

        Play(p, Beach, 0, 3);
        Assert.True(p.IsStationUnlocked(Beach, 1));

        var ex = Assert.Throws<DomainException>(() => p.EnsureCanPlay(Beach, 3));
        Assert.Equal(DomainErrors.StationLocked, ex.Code);
    }

    private static ZoneDefinition Castle => WorldCatalog.Find("castle")!;

    [Fact]
    public void Every_subject_zone_is_open_from_the_start_but_not_the_castle()
    {
        var p = NewPlayer();
        foreach (var zone in WorldCatalog.Zones.Where(z => z.Subject != Subject.Mixed))
            Assert.True(p.IsZoneUnlocked(zone));

        var ex = Assert.Throws<DomainException>(() => p.EnsureCanPlay(Castle, 0));
        Assert.Equal(DomainErrors.ZoneLocked, ex.Code);
    }

    [Fact]
    public void Perfect_first_challenge_gives_rewards_and_achievements()
    {
        var p = NewPlayer(6);
        var outcome = Play(p, Beach, 0, 5);

        Assert.Equal(3, outcome.Stars);
        Assert.Equal(34, outcome.CoinsEarned);
        Assert.Equal(5 * 10 + 3 * 2, outcome.XpEarned);
        Assert.Contains(outcome.NewAchievements, a => a.Code == "first_quest");
        Assert.Contains(outcome.NewAchievements, a => a.Code == "perfect_run");
        Assert.Equal(30, outcome.BonusCoins);
        Assert.Equal(50 + 34 + 30, p.Coins);
        Assert.Equal(3, p.TotalStars);
    }

    [Fact]
    public void Replaying_a_mastered_station_gives_reduced_rewards_and_keeps_best_stars()
    {
        var p = NewPlayer(6);
        Play(p, Beach, 0, 5);
        var replay = Play(p, Beach, 0, 5);
        Assert.Equal(12, replay.CoinsEarned);

        Play(p, Beach, 0, 1);
        Assert.Equal(3, p.StarsFor("beach", 0));
    }

    [Fact]
    public void Levelling_up_gives_a_coin_bonus()
    {
        var p = NewPlayer(6);
        Play(p, Beach, 0, 5);
        var outcome = Play(p, Beach, 1, 5);

        Assert.True(outcome.LeveledUp);
        Assert.Equal(2, outcome.NewLevel);
        Assert.True(outcome.BonusCoins >= 50);
    }

    [Fact]
    public void Each_zone_gives_a_key_at_its_third_station_and_four_keys_open_the_castle()
    {
        var p = NewPlayer(8);
        var subjectZones = WorldCatalog.Zones.Where(z => z.Subject != Subject.Mixed).ToList();

        for (var z = 0; z < subjectZones.Count; z++)
        {
            Play(p, subjectZones[z], 0, 3);
            Play(p, subjectZones[z], 1, 3);
            var keyRun = Play(p, subjectZones[z], 2, 3);
            Assert.True(keyRun.KeyEarned);
            Assert.Equal(z + 1, p.KeysEarned);

            if (z < subjectZones.Count - 1) Assert.False(p.IsZoneUnlocked(Castle));
            else Assert.Contains(keyRun.NewlyUnlockedZones, unlocked => unlocked.Code == "castle");
        }

        Assert.True(p.IsZoneUnlocked(Castle));
        Assert.True(p.HasAchievement("all_keys"));
    }

    [Fact]
    public void Island_tour_rewards_three_different_subjects_in_one_day()
    {
        var p = NewPlayer();
        Assert.False(Play(p, Beach, 0, 3).DailyQuestCompleted);
        Assert.False(Play(p, Beach, 1, 3).DailyQuestCompleted);   // same subject does not count twice
        Assert.False(Play(p, Forest, 0, 3).DailyQuestCompleted);
        var third = Play(p, WorldCatalog.Find("caves")!, 0, 3);

        Assert.True(third.DailyQuestCompleted);
        Assert.True(p.IsDailyQuestDone(Today));
        Assert.True(p.HasAchievement("island_tour"));
        Assert.False(Play(p, WorldCatalog.Find("volcano")!, 0, 3).DailyQuestCompleted); // once per day
        Assert.False(p.IsDailyQuestDone(Today.AddDays(1)));
    }

    [Fact]
    public void Recommendation_alternates_subjects_instead_of_finishing_one_zone_first()
    {
        var p = NewPlayer();
        var visited = new HashSet<string>();
        for (var i = 0; i < 4; i++)
        {
            var rec = p.RecommendNext(Today)!;
            visited.Add(rec.Zone.Code);
            Play(p, rec.Zone, rec.StationIndex, 5);
        }
        Assert.Equal(4, visited.Count); // the four subjects, one after the other
    }

    [Fact]
    public void Recommendation_never_points_to_a_locked_station()
    {
        var p = NewPlayer();
        for (var i = 0; i < 30; i++)
        {
            var rec = p.RecommendNext(Today);
            if (rec is null) break;
            Assert.True(p.IsStationUnlocked(rec.Zone, rec.StationIndex));
            Play(p, rec.Zone, rec.StationIndex, 5);
        }
    }

    // ---------------------------------------------------------------- shop

    [Fact]
    public void Buying_an_item_spends_coins_equips_it_and_unlocks_an_achievement()
    {
        var p = NewPlayer();
        var cap = AccessoryCatalog.Find("cap_blue")!;
        var achievements = p.Purchase(cap, Now);

        Assert.True(p.Owns("cap_blue"));
        Assert.Equal("cap_blue", p.EquippedIn(AccessorySlot.Head));
        Assert.Contains(achievements, a => a.Code == "first_purchase");
        Assert.Equal(50 - 30 + 10, p.Coins);
    }

    [Fact]
    public void Shop_rules_are_enforced()
    {
        var p = NewPlayer();
        Assert.Equal(DomainErrors.NotEnoughCoins,
            Assert.Throws<DomainException>(() => p.Purchase(AccessoryCatalog.Find("pet_turtle")!, Now)).Code);
        Assert.Equal(DomainErrors.LevelTooLow,
            Assert.Throws<DomainException>(() => p.Purchase(AccessoryCatalog.Find("crown_gold")!, Now)).Code);
        Assert.Equal(DomainErrors.NotOwned,
            Assert.Throws<DomainException>(() => p.Equip(AccessoryCatalog.Find("backpack")!)).Code);

        p.Purchase(AccessoryCatalog.Find("cap_blue")!, Now);
        Assert.Equal(DomainErrors.AlreadyOwned,
            Assert.Throws<DomainException>(() => p.Purchase(AccessoryCatalog.Find("cap_blue")!, Now)).Code);
    }

    [Fact]
    public void One_item_per_slot_can_be_worn()
    {
        var p = NewPlayer();
        p.Purchase(AccessoryCatalog.Find("cap_blue")!, Now);
        p.UpdateSettings("Lina", 6, GameLanguage.French, DifficultyPreference.Normal, 0, "#FF8800");
        Play(p, Beach, 0, 5); // earn coins
        p.Purchase(AccessoryCatalog.Find("flower_crown")!, Now);

        Assert.Equal("flower_crown", p.EquippedIn(AccessorySlot.Head));
        Assert.Single(p.EquippedItems);

        p.Equip(AccessoryCatalog.Find("cap_blue")!);
        Assert.Equal("cap_blue", p.EquippedIn(AccessorySlot.Head));

        p.Unequip(AccessorySlot.Head);
        Assert.Null(p.EquippedIn(AccessorySlot.Head));
    }

    // ---------------------------------------------------------------- daily engagement & screen time

    [Fact]
    public void Daily_chest_tracks_the_streak()
    {
        var p = NewPlayer();
        Assert.Equal(1, p.ClaimDailyChest(Today, Now).StreakDays);
        Assert.Equal(DomainErrors.ChestAlreadyClaimed,
            Assert.Throws<DomainException>(() => p.ClaimDailyChest(Today, Now)).Code);

        Assert.Equal(2, p.ClaimDailyChest(Today.AddDays(1), Now).StreakDays);
        var third = p.ClaimDailyChest(Today.AddDays(2), Now);
        Assert.Equal(3, third.StreakDays);
        Assert.Contains(third.NewAchievements, a => a.Code == "streak_3");

        Assert.Equal(1, p.ClaimDailyChest(Today.AddDays(5), Now).StreakDays); // missed days reset the streak
    }

    [Fact]
    public void World_coins_are_unique_and_capped_per_day()
    {
        var p = NewPlayer();
        Assert.Equal(2, p.CollectWorldCoin(Today, "c1"));
        Assert.Equal(0, p.CollectWorldCoin(Today, "c1"));

        for (var i = 2; i <= 30; i++) p.CollectWorldCoin(Today, $"c{i}");
        Assert.Equal(15, p.WorldCoinsCollected(Today).Count);

        Assert.Equal(2, p.CollectWorldCoin(Today.AddDays(1), "c1"));
    }

    [Fact]
    public void Playtime_limit_is_enforced_and_resets_daily()
    {
        var p = NewPlayer();
        p.UpdateSettings("Lina", 6, GameLanguage.French, DifficultyPreference.Normal, 30, "#FF8800");

        for (var i = 0; i < 14; i++) p.AddPlaytime(Today, 120);
        Assert.False(p.IsPlaytimeExceeded(Today));
        p.AddPlaytime(Today, 9999); // clamped to 120 s per heartbeat
        Assert.Equal(30, p.PlaytimeMinutes(Today));
        Assert.True(p.IsPlaytimeExceeded(Today));

        Assert.False(p.IsPlaytimeExceeded(Today.AddDays(1)));
    }

    [Fact]
    public void Unlimited_playtime_is_never_exceeded()
    {
        var p = NewPlayer();
        for (var i = 0; i < 200; i++) p.AddPlaytime(Today, 120);
        Assert.False(p.IsPlaytimeExceeded(Today));
    }
}
