using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using EduQuest.Contracts;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace EduQuest.Api.Tests;

/// <summary>Boots the real API (controllers, JWT, EF Core + SQLite) on a throw-away database file.</summary>
public sealed class EduQuestApiFactory : WebApplicationFactory<Program>
{
    public const string AdminEmail = "root@test.local";

    private readonly string _databasePath = Path.Combine(Path.GetTempPath(), $"eduquest-tests-{Guid.NewGuid():N}.db");

    public EduQuestApiFactory()
    {
        // Environment variables are read by WebApplication.CreateBuilder before Program.cs runs.
        Environment.SetEnvironmentVariable("ConnectionStrings__Default", $"Data Source={_databasePath}");
        Environment.SetEnvironmentVariable("Database__SeedDemoData", "false");
        Environment.SetEnvironmentVariable("RateLimiting__AuthPermitPerMinute", "1000");
        Environment.SetEnvironmentVariable("Admin__Emails__0", AdminEmail);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Default", $"Data Source={_databasePath}");
        builder.UseSetting("Database:SeedDemoData", "false");
        builder.UseSetting("RateLimiting:AuthPermitPerMinute", "1000");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        try { File.Delete(_databasePath); } catch (IOException) { }
    }
}

public sealed class ApiIntegrationTests(EduQuestApiFactory factory) : IClassFixture<EduQuestApiFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private Task<HttpClient> AuthenticatedClientAsync(AccountKind kind = AccountKind.Parent) =>
        RegisterAsync($"{kind.ToString().ToLowerInvariant()}-{Guid.NewGuid():N}@test.local", kind);

    private async Task<HttpClient> RegisterAsync(string email, AccountKind kind = AccountKind.Parent)
    {
        var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("api/auth/register", new RegisterRequest(email, "Secret123", "Compte Test", kind), Json);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>(Json);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.Token);
        return client;
    }

    private static async Task<PlayerSummaryDto> CreatePlayerAsync(HttpClient client, int age = 7)
    {
        var response = await client.PostAsJsonAsync("api/players", new CreatePlayerRequest("Lina", age, Lang.Fr, "#FF8FB1"), Json);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<PlayerSummaryDto>(Json))!;
    }

    [Fact]
    public async Task Health_endpoint_is_up()
    {
        var response = await factory.CreateClient().GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Protected_endpoints_require_a_token()
    {
        var response = await factory.CreateClient().GetAsync("api/players");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Unknown_api_routes_return_404_not_the_spa()
    {
        var response = await factory.CreateClient().GetAsync("api/does-not-exist");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Complete_game_loop_through_http()
    {
        var client = await AuthenticatedClientAsync();
        var player = await CreatePlayerAsync(client);

        var state = await client.GetFromJsonAsync<GameStateDto>($"api/players/{player.Id}/state", Json);
        Assert.Equal(5, state!.Zones.Count);
        Assert.True(state.Zones.Single(z => z.Code == "beach").IsUnlocked);

        var start = await client.PostAsJsonAsync($"api/players/{player.Id}/challenges", new StartChallengeRequest("beach", 0), Json);
        Assert.Equal(HttpStatusCode.OK, start.StatusCode);
        var challenge = (await start.Content.ReadFromJsonAsync<ChallengeDto>(Json))!;
        Assert.NotEmpty(challenge.Questions);

        var correct = 0;
        foreach (var q in challenge.Questions)
        {
            var answer = await client.PostAsJsonAsync($"api/players/{player.Id}/challenges/{challenge.SessionId}/answers",
                new AnswerRequest(q.Index, 0), Json);
            var result = (await answer.Content.ReadFromJsonAsync<AnswerResultDto>(Json))!;
            Assert.InRange(result.CorrectIndex, 0, 3);
            if (result.IsCorrect) correct++;
        }

        var complete = await client.PostAsync($"api/players/{player.Id}/challenges/{challenge.SessionId}/complete", null);
        var outcome = (await complete.Content.ReadFromJsonAsync<ChallengeResultDto>(Json))!;
        Assert.Equal(correct, outcome.Correct);
        Assert.Equal(challenge.Questions.Count, outcome.Total);

        var after = await client.GetFromJsonAsync<GameStateDto>($"api/players/{player.Id}/state", Json);
        Assert.Equal(outcome.Stars, after!.TotalStars);
    }

    [Fact]
    public async Task Families_cannot_see_each_other()
    {
        var familyA = await AuthenticatedClientAsync();
        var familyB = await AuthenticatedClientAsync();
        var child = await CreatePlayerAsync(familyA);

        var response = await familyB.GetAsync($"api/players/{child.Id}/state");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Business_errors_are_problem_details_with_a_code()
    {
        var client = await AuthenticatedClientAsync();
        var child = await CreatePlayerAsync(client);

        var response = await client.PostAsJsonAsync($"api/players/{child.Id}/shop/purchase", new PurchaseRequest("pet_turtle"), Json);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ApiProblem>(Json);
        Assert.Equal("shop.not_enough_coins", problem!.Code);
    }

    [Fact]
    public async Task Buying_and_wearing_an_accessory()
    {
        var client = await AuthenticatedClientAsync();
        var child = await CreatePlayerAsync(client);

        var response = await client.PostAsJsonAsync($"api/players/{child.Id}/shop/purchase", new PurchaseRequest("cap_blue"), Json);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = (await response.Content.ReadFromJsonAsync<PurchaseResultDto>(Json))!;
        Assert.Contains(result.Equipped, e => e.Slot == SlotKind.Head && e.Code == "cap_blue");
    }

    // ----- v2: roles, teacher mode, admin bank, GDPR, hints, real-time

    [Fact]
    public async Task Parents_cannot_use_teacher_or_admin_endpoints()
    {
        var parent = await AuthenticatedClientAsync();
        Assert.Equal(HttpStatusCode.Forbidden, (await parent.GetAsync("api/classrooms")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await parent.GetAsync("api/admin/questions")).StatusCode);
    }

    [Fact]
    public async Task Administrator_role_cannot_be_self_registered()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("api/auth/register",
            new RegisterRequest($"x-{Guid.NewGuid():N}@test.local", "Secret123", "Pirate", AccountKind.Admin), Json);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Teacher_creates_a_class_students_homework_and_reads_the_report()
    {
        var teacher = await AuthenticatedClientAsync(AccountKind.Teacher);

        var created = await teacher.PostAsJsonAsync("api/classrooms", new CreateClassroomRequest("CE1 A", "CE1"), Json);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var classroom = (await created.Content.ReadFromJsonAsync<ClassroomSummaryDto>(Json))!;

        var students = await teacher.PostAsJsonAsync($"api/classrooms/{classroom.Id}/students",
            new AddStudentsRequest(["Nour", "Léo", "Aya"], 7, Lang.Fr), Json);
        Assert.Equal(3, (await students.Content.ReadFromJsonAsync<List<PlayerSummaryDto>>(Json))!.Count);

        var homework = await teacher.PostAsJsonAsync($"api/classrooms/{classroom.Id}/assignments",
            new CreateAssignmentRequest("Additions", SubjectKind.Math, 3, DateOnly.FromDateTime(DateTime.UtcNow.AddDays(7))), Json);
        Assert.Equal(HttpStatusCode.OK, homework.StatusCode);

        var report = await teacher.GetFromJsonAsync<ClassReportDto>($"api/classrooms/{classroom.Id}/report", Json);
        Assert.Equal(3, report!.Students.Count);
        Assert.Single(report.Assignments);
    }

    [Fact]
    public async Task Configured_admin_manages_the_question_bank_with_csv_import()
    {
        var admin = await RegisterAsync(EduQuestApiFactory.AdminEmail);
        // The admin role is applied at sign-in from configuration: log in again to get a token carrying it.
        var login = await factory.CreateClient().PostAsJsonAsync("api/auth/login", new LoginRequest(EduQuestApiFactory.AdminEmail, "Secret123"), Json);
        var auth = (await login.Content.ReadFromJsonAsync<AuthResponse>(Json))!;
        Assert.Equal(AccountKind.Admin, auth.Role);
        admin.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);

        const string csv = "subject;skill;language;min;max;prompt;visual;answer;wrong1;wrong2;wrong3;explanation\n" +
                           "Science;sci.space;En;1;5;Which star warms the Earth?;☀️;The Sun;The Moon;Mars;A comet;The Sun is a star.\n" +
                           "Science;sci.space;En;1;5;Broken row;;;;;;\n";
        var import = await admin.PostAsJsonAsync("api/admin/questions/import", new ImportCsvRequest(csv), Json);
        var report = (await import.Content.ReadFromJsonAsync<ImportReportDto>(Json))!;
        Assert.Equal(1, report.Created);
        Assert.Equal(1, report.Rejected);

        var page = await admin.GetFromJsonAsync<QuestionPageDto>("api/admin/questions?search=star", Json);
        Assert.Contains(page!.Items, q => q.CorrectAnswer == "The Sun");
    }

    [Fact]
    public async Task A_hint_can_be_requested_once_per_question()
    {
        var client = await AuthenticatedClientAsync();
        var player = await CreatePlayerAsync(client);
        var start = await client.PostAsJsonAsync($"api/players/{player.Id}/challenges", new StartChallengeRequest("beach", 0), Json);
        var challenge = (await start.Content.ReadFromJsonAsync<ChallengeDto>(Json))!;
        var url = $"api/players/{player.Id}/challenges/{challenge.SessionId}/hint";

        var first = await client.PostAsJsonAsync(url, new HintRequest(0), Json);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.False(string.IsNullOrWhiteSpace((await first.Content.ReadFromJsonAsync<HintDto>(Json))!.Text));

        var second = await client.PostAsJsonAsync(url, new HintRequest(0), Json);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task Gdpr_export_then_delete_the_account()
    {
        var client = await AuthenticatedClientAsync();
        await CreatePlayerAsync(client);

        var export = await client.GetFromJsonAsync<AccountExportDto>("api/account/export", Json);
        Assert.Single(export!.Players);

        // Erasure needs the password again; a wrong one is refused.
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await client.PostAsJsonAsync("api/account/delete", new DeleteAccountRequest("wrong-password"), Json)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent,
            (await client.PostAsJsonAsync("api/account/delete", new DeleteAccountRequest("Secret123"), Json)).StatusCode);

        // The (still unexpired) token now points to nothing.
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("api/account/export")).StatusCode);
    }

    [Fact]
    public async Task Live_hub_requires_authentication()
    {
        var response = await factory.CreateClient().PostAsync("hubs/live/negotiate?negotiateVersion=1", null);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Responses_carry_security_headers()
    {
        var response = await factory.CreateClient().GetAsync("/health");
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
    }
}
