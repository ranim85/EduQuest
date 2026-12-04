using EduQuest.Application.Common;
using EduQuest.Contracts;
using EduQuest.Domain.Common;

namespace EduQuest.Application.Tests;

public class AuthServiceTests
{
    [Fact]
    public async Task Register_then_login_returns_a_token()
    {
        var app = new TestApp();
        var registered = await app.Auth.RegisterAsync(new RegisterRequest("  Parent@Mail.com ", "secret123", "Famille Ben"), default);
        var logged = await app.Auth.LoginAsync(new LoginRequest("parent@mail.com", "secret123"), default);

        Assert.Equal("parent@mail.com", registered.Email);
        Assert.Equal(registered.AccountId, logged.AccountId);
        Assert.StartsWith("token-for-", logged.Token);
    }

    [Fact]
    public async Task Duplicate_email_is_a_conflict()
    {
        var app = new TestApp();
        await app.Auth.RegisterAsync(new RegisterRequest("a@b.com", "secret123", "Famille"), default);
        await Assert.ThrowsAsync<ConflictException>(() => app.Auth.RegisterAsync(new RegisterRequest("A@B.com", "secret123", "Famille"), default));
    }

    [Theory]
    [InlineData("short1")]
    [InlineData("onlyletters")]
    [InlineData("12345678")]
    public async Task Weak_passwords_are_rejected(string password)
    {
        var app = new TestApp();
        await Assert.ThrowsAsync<ValidationException>(() => app.Auth.RegisterAsync(new RegisterRequest("a@b.com", password, "Famille"), default));
    }

    [Fact]
    public async Task Wrong_password_is_unauthorized()
    {
        var app = new TestApp();
        await app.Auth.RegisterAsync(new RegisterRequest("a@b.com", "secret123", "Famille"), default);
        await Assert.ThrowsAsync<UnauthorizedException>(() => app.Auth.LoginAsync(new LoginRequest("a@b.com", "wrong123"), default));
        await Assert.ThrowsAsync<UnauthorizedException>(() => app.Auth.LoginAsync(new LoginRequest("nobody@b.com", "secret123"), default));
    }
}

public class PlayerServiceTests
{
    [Fact]
    public async Task Players_are_isolated_per_family()
    {
        var app = new TestApp();
        var familyA = app.NewAccount();
        var familyB = app.NewAccount();
        var child = await app.PlayerService.CreateAsync(familyA, new CreatePlayerRequest("Lina", 6, Lang.Fr, "#FF8FB1"), default);

        Assert.Single(await app.PlayerService.ListAsync(familyA, default));
        Assert.Empty(await app.PlayerService.ListAsync(familyB, default));
        await Assert.ThrowsAsync<NotFoundException>(() => app.PlayerService.GetStateAsync(familyB, child.Id, default));
    }

    [Fact]
    public async Task Game_state_describes_the_island()
    {
        var app = new TestApp();
        var parent = app.NewAccount();
        var child = await app.PlayerService.CreateAsync(parent, new CreatePlayerRequest("Adam", 9, Lang.En, "#4FC3F7"), default);
        var state = await app.PlayerService.GetStateAsync(parent, child.Id, default);

        Assert.Equal(5, state.Zones.Count);
        Assert.True(state.Zones[0].IsUnlocked);
        Assert.True(state.Zones[1].IsUnlocked);
        Assert.False(state.Zones.Single(z => z.Code == "castle").IsUnlocked);
        Assert.Equal(0, state.KeysEarned);
        Assert.NotNull(state.Recommended);
        Assert.Equal("Number Beach", state.Zones[0].Name);
        Assert.True(state.DailyChestAvailable);
        Assert.Equal(6, state.Zones[0].CurrentDifficulty);
    }

    [Fact]
    public async Task A_family_has_at_most_six_profiles()
    {
        var app = new TestApp();
        var parent = app.NewAccount();
        for (var i = 0; i < 6; i++)
            await app.PlayerService.CreateAsync(parent, new CreatePlayerRequest($"Kid{i}", 7, Lang.Fr, "#FFB347"), default);

        var ex = await Assert.ThrowsAsync<DomainException>(() =>
            app.PlayerService.CreateAsync(parent, new CreatePlayerRequest("Kid7", 7, Lang.Fr, "#FFB347"), default));
        Assert.Equal(DomainErrors.TooManyProfiles, ex.Code);
    }

    [Fact]
    public async Task Parent_can_change_age_and_difficulty()
    {
        var app = new TestApp();
        var parent = app.NewAccount();
        var child = await app.PlayerService.CreateAsync(parent, new CreatePlayerRequest("Lina", 6, Lang.Fr, "#FF8FB1"), default);

        var settings = await app.PlayerService.UpdateSettingsAsync(parent, child.Id,
            new UpdatePlayerSettingsRequest("Lina", 10, Lang.En, DifficultyMode.Easier, 45, "#81C784"), default);
        var state = await app.PlayerService.GetStateAsync(parent, child.Id, default);

        Assert.Equal(10, settings.Age);
        Assert.Equal(DifficultyMode.Easier, settings.Difficulty);
        Assert.Equal(45, state.DailyLimitMinutes);
        Assert.Equal(5, state.Zones[0].CurrentDifficulty); // 7 (age 10) - 2 (easier)
    }
}

public class ChallengeServiceTests
{
    private static async Task<(TestApp App, Guid Parent, Guid Player)> SetupAsync(int age = 7)
    {
        var app = new TestApp();
        var parent = app.NewAccount();
        var child = await app.PlayerService.CreateAsync(parent, new CreatePlayerRequest("Lina", age, Lang.Fr, "#FF8FB1"), default);
        return (app, parent, child.Id);
    }

    [Fact]
    public async Task Full_challenge_flow_rewards_the_player()
    {
        var (app, parent, playerId) = await SetupAsync();
        var challenge = await app.Challenges.StartAsync(parent, playerId, new StartChallengeRequest("beach", 0), default);

        Assert.Equal(SubjectKind.Math, challenge.Subject);
        Assert.All(challenge.Questions, q => Assert.Equal(4, q.Options.Count));

        // The client never receives the answers: we read them from the server-side session.
        var session = app.Sessions.Items.Single();
        foreach (var q in session.Questions.ToList())
        {
            var answer = await app.Challenges.AnswerAsync(parent, playerId, challenge.SessionId,
                new AnswerRequest(q.Index, q.CorrectIndex), default);
            Assert.True(answer.IsCorrect);
        }

        var result = await app.Challenges.CompleteAsync(parent, playerId, challenge.SessionId, default);
        Assert.Equal(3, result.Stars);
        Assert.Equal(result.Total, result.Correct);
        Assert.True(result.CoinsEarned > 0);
        Assert.Contains(result.NewAchievements, a => a.Code == "perfect_run");

        var state = await app.PlayerService.GetStateAsync(parent, playerId, default);
        Assert.Equal(3, state.TotalStars);
        Assert.True(state.Zones[0].Stations[1].IsUnlocked);
    }

    [Fact]
    public async Task A_finished_challenge_cannot_be_answered_again()
    {
        var (app, parent, playerId) = await SetupAsync();
        var challenge = await app.Challenges.StartAsync(parent, playerId, new StartChallengeRequest("beach", 0), default);
        await app.Challenges.CompleteAsync(parent, playerId, challenge.SessionId, default);

        var ex = await Assert.ThrowsAsync<DomainException>(() =>
            app.Challenges.AnswerAsync(parent, playerId, challenge.SessionId, new AnswerRequest(0, 0), default));
        Assert.Equal(DomainErrors.SessionCompleted, ex.Code);
    }

    [Fact]
    public async Task Locked_zones_and_unknown_zones_are_refused()
    {
        var (app, parent, playerId) = await SetupAsync();
        var locked = await Assert.ThrowsAsync<DomainException>(() =>
            app.Challenges.StartAsync(parent, playerId, new StartChallengeRequest("castle", 0), default));
        Assert.Equal(DomainErrors.ZoneLocked, locked.Code);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            app.Challenges.StartAsync(parent, playerId, new StartChallengeRequest("moon", 0), default));
    }

    [Fact]
    public async Task Playtime_limit_blocks_new_challenges()
    {
        var (app, parent, playerId) = await SetupAsync();
        await app.PlayerService.UpdateSettingsAsync(parent, playerId,
            new UpdatePlayerSettingsRequest("Lina", 7, Lang.Fr, DifficultyMode.Normal, 15, "#FF8FB1"), default);
        for (var i = 0; i < 8; i++) await app.PlayerService.AddPlaytimeAsync(parent, playerId, new PlaytimeRequest(120), default);

        var ex = await Assert.ThrowsAsync<DomainException>(() =>
            app.Challenges.StartAsync(parent, playerId, new StartChallengeRequest("beach", 0), default));
        Assert.Equal(DomainErrors.PlaytimeExceeded, ex.Code);
    }

    [Fact]
    public async Task Another_family_cannot_use_a_session()
    {
        var (app, parent, playerId) = await SetupAsync();
        var challenge = await app.Challenges.StartAsync(parent, playerId, new StartChallengeRequest("beach", 0), default);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            app.Challenges.AnswerAsync(Guid.NewGuid(), playerId, challenge.SessionId, new AnswerRequest(0, 0), default));
    }

    [Fact]
    public async Task Stats_report_accuracy_per_subject()
    {
        var (app, parent, playerId) = await SetupAsync();
        var challenge = await app.Challenges.StartAsync(parent, playerId, new StartChallengeRequest("beach", 0), default);
        var session = app.Sessions.Items.Single();
        var first = session.Questions[0];
        await app.Challenges.AnswerAsync(parent, playerId, challenge.SessionId, new AnswerRequest(first.Index, first.CorrectIndex), default);
        await app.Challenges.CompleteAsync(parent, playerId, challenge.SessionId, default);

        var stats = await app.Stats.GetAsync(parent, playerId, default);
        var math = stats.Subjects.Single(s => s.Subject == SubjectKind.Math);
        Assert.Equal(1, stats.SessionsCompleted);
        Assert.Equal(1, math.Sessions);
        Assert.Equal(20, math.AccuracyPercent); // 1 correct out of 5
        Assert.Single(stats.RecentSessions);
    }
}

public class ShopServiceTests
{
    [Fact]
    public async Task Shop_lists_items_and_purchases_update_the_wallet()
    {
        var app = new TestApp();
        var parent = app.NewAccount();
        var child = await app.PlayerService.CreateAsync(parent, new CreatePlayerRequest("Lina", 6, Lang.Fr, "#FF8FB1"), default);

        var shop = await app.Shop.GetShopAsync(parent, child.Id, default);
        Assert.Equal(50, shop.Coins);
        Assert.Contains(shop.Items, i => i.Code == "crown_gold" && i.IsLevelLocked);
        Assert.Contains(shop.Items, i => i.Code == "cap_blue" && i.CanAfford && !i.IsOwned);

        var result = await app.Shop.PurchaseAsync(parent, child.Id, new PurchaseRequest("cap_blue"), default);
        Assert.Equal(30, result.Coins); // 50 - 30 + 10 (first purchase trophy)
        Assert.Contains(result.Equipped, e => e.Slot == SlotKind.Head && e.Code == "cap_blue");

        var unequipped = await app.Shop.UnequipAsync(parent, child.Id, new UnequipRequest(SlotKind.Head), default);
        Assert.Empty(unequipped.Equipped);

        await Assert.ThrowsAsync<NotFoundException>(() => app.Shop.PurchaseAsync(parent, child.Id, new PurchaseRequest("unicorn"), default));
    }
}
