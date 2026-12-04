using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using EduQuest.Contracts;

namespace EduQuest.Web.Services;

public sealed class ApiException(HttpStatusCode status, string? code, string message) : Exception(message)
{
    public HttpStatusCode Status { get; } = status;
    public string? Code { get; } = code;
}

/// <summary>Typed client for the EduQuest REST API.</summary>
public sealed class ApiClient(HttpClient http, AuthSession auth)
{
    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    /// <summary>Raised when the server answers 401: the token expired or was revoked.</summary>
    public event Func<Task>? Unauthorized;

    // ---------------- auth
    public Task<AuthResponse> RegisterAsync(RegisterRequest r) => SendAsync<AuthResponse>(HttpMethod.Post, "api/auth/register", r, anonymous: true);
    public Task<AuthResponse> LoginAsync(LoginRequest r) => SendAsync<AuthResponse>(HttpMethod.Post, "api/auth/login", r, anonymous: true);

    // ---------------- players
    public Task<List<PlayerSummaryDto>> GetPlayersAsync() => SendAsync<List<PlayerSummaryDto>>(HttpMethod.Get, "api/players");
    public Task<PlayerSummaryDto> CreatePlayerAsync(CreatePlayerRequest r) => SendAsync<PlayerSummaryDto>(HttpMethod.Post, "api/players", r);
    public Task DeletePlayerAsync(Guid id) => SendAsync<object?>(HttpMethod.Delete, $"api/players/{id}");
    public Task<PlayerSettingsDto> GetSettingsAsync(Guid id) => SendAsync<PlayerSettingsDto>(HttpMethod.Get, $"api/players/{id}/settings");
    public Task<PlayerSettingsDto> UpdateSettingsAsync(Guid id, UpdatePlayerSettingsRequest r) => SendAsync<PlayerSettingsDto>(HttpMethod.Put, $"api/players/{id}/settings", r);
    public Task<GameStateDto> GetStateAsync(Guid id) => SendAsync<GameStateDto>(HttpMethod.Get, $"api/players/{id}/state");
    public Task<PlaytimeStatusDto> AddPlaytimeAsync(Guid id, int seconds) => SendAsync<PlaytimeStatusDto>(HttpMethod.Post, $"api/players/{id}/playtime", new PlaytimeRequest(seconds));
    public Task<DailyChestResultDto> ClaimDailyChestAsync(Guid id) => SendAsync<DailyChestResultDto>(HttpMethod.Post, $"api/players/{id}/daily-chest");
    public Task<CollectCoinResultDto> CollectCoinAsync(Guid id, string key) => SendAsync<CollectCoinResultDto>(HttpMethod.Post, $"api/players/{id}/world-coins", new CollectCoinRequest(key));
    public Task<List<AchievementDto>> GetAchievementsAsync(Guid id) => SendAsync<List<AchievementDto>>(HttpMethod.Get, $"api/players/{id}/achievements");
    public Task<PlayerStatsDto> GetStatsAsync(Guid id) => SendAsync<PlayerStatsDto>(HttpMethod.Get, $"api/players/{id}/stats");

    // ---------------- challenges
    public Task<ChallengeDto> StartChallengeAsync(Guid id, string zone, int station) =>
        SendAsync<ChallengeDto>(HttpMethod.Post, $"api/players/{id}/challenges", new StartChallengeRequest(zone, station));
    public Task<AnswerResultDto> AnswerAsync(Guid id, Guid session, int question, int answer) =>
        SendAsync<AnswerResultDto>(HttpMethod.Post, $"api/players/{id}/challenges/{session}/answers", new AnswerRequest(question, answer));
    public Task<ChallengeResultDto> CompleteChallengeAsync(Guid id, Guid session) =>
        SendAsync<ChallengeResultDto>(HttpMethod.Post, $"api/players/{id}/challenges/{session}/complete");

    public Task<HintDto> GetHintAsync(Guid id, Guid session, int question) =>
        SendAsync<HintDto>(HttpMethod.Post, $"api/players/{id}/challenges/{session}/hint", new HintRequest(question));

    // ---------------- teacher mode
    public Task<List<ClassroomSummaryDto>> GetClassroomsAsync() => SendAsync<List<ClassroomSummaryDto>>(HttpMethod.Get, "api/classrooms");
    public Task<ClassroomSummaryDto> CreateClassroomAsync(CreateClassroomRequest r) => SendAsync<ClassroomSummaryDto>(HttpMethod.Post, "api/classrooms", r);
    public Task DeleteClassroomAsync(Guid id) => SendAsync<object?>(HttpMethod.Delete, $"api/classrooms/{id}");
    public Task<List<PlayerSummaryDto>> AddStudentsAsync(Guid id, AddStudentsRequest r) => SendAsync<List<PlayerSummaryDto>>(HttpMethod.Post, $"api/classrooms/{id}/students", r);
    public Task RemoveStudentAsync(Guid id, Guid playerId) => SendAsync<object?>(HttpMethod.Delete, $"api/classrooms/{id}/students/{playerId}");
    public Task<AssignmentDto> AddAssignmentAsync(Guid id, CreateAssignmentRequest r) => SendAsync<AssignmentDto>(HttpMethod.Post, $"api/classrooms/{id}/assignments", r);
    public Task RemoveAssignmentAsync(Guid id, Guid assignmentId) => SendAsync<object?>(HttpMethod.Delete, $"api/classrooms/{id}/assignments/{assignmentId}");
    public Task<ClassReportDto> GetClassReportAsync(Guid id) => SendAsync<ClassReportDto>(HttpMethod.Get, $"api/classrooms/{id}/report");

    // ---------------- admin question bank
    public Task<QuestionPageDto> SearchQuestionsAsync(SubjectKind? subject, Lang? language, string? search, int page, int pageSize = 20)
    {
        var query = new List<string> { $"page={page}", $"pageSize={pageSize}" };
        if (subject is { } s) query.Add($"subject={s}");
        if (language is { } l) query.Add($"language={l}");
        if (!string.IsNullOrWhiteSpace(search)) query.Add($"search={Uri.EscapeDataString(search)}");
        return SendAsync<QuestionPageDto>(HttpMethod.Get, "api/admin/questions?" + string.Join('&', query));
    }
    public Task<CustomQuestionDto> CreateQuestionAsync(UpsertQuestionRequest r) => SendAsync<CustomQuestionDto>(HttpMethod.Post, "api/admin/questions", r);
    public Task<CustomQuestionDto> UpdateQuestionAsync(Guid id, UpsertQuestionRequest r) => SendAsync<CustomQuestionDto>(HttpMethod.Put, $"api/admin/questions/{id}", r);
    public Task DeleteQuestionAsync(Guid id) => SendAsync<object?>(HttpMethod.Delete, $"api/admin/questions/{id}");
    public Task<ImportReportDto> ImportQuestionsAsync(string csv) => SendAsync<ImportReportDto>(HttpMethod.Post, "api/admin/questions/import", new ImportCsvRequest(csv));
    public Task<List<SkillInfoDto>> GetSkillsAsync(Lang lang) => SendAsync<List<SkillInfoDto>>(HttpMethod.Get, $"api/skills?language={lang}");

    // ---------------- GDPR
    public Task<AccountExportDto> ExportAccountAsync() => SendAsync<AccountExportDto>(HttpMethod.Get, "api/account/export");
    public Task DeleteAccountAsync(string password) => SendAsync<object?>(HttpMethod.Post, "api/account/delete", new DeleteAccountRequest(password));

    // ---------------- shop
    public Task<ShopDto> GetShopAsync(Guid id) => SendAsync<ShopDto>(HttpMethod.Get, $"api/players/{id}/shop");
    public Task<PurchaseResultDto> PurchaseAsync(Guid id, string code) => SendAsync<PurchaseResultDto>(HttpMethod.Post, $"api/players/{id}/shop/purchase", new PurchaseRequest(code));
    public Task<PurchaseResultDto> EquipAsync(Guid id, string code) => SendAsync<PurchaseResultDto>(HttpMethod.Post, $"api/players/{id}/shop/equip", new EquipRequest(code));
    public Task<PurchaseResultDto> UnequipAsync(Guid id, SlotKind slot) => SendAsync<PurchaseResultDto>(HttpMethod.Post, $"api/players/{id}/shop/unequip", new UnequipRequest(slot));

    private async Task<T> SendAsync<T>(HttpMethod method, string url, object? body = null, bool anonymous = false)
    {
        using var request = new HttpRequestMessage(method, url);
        if (!anonymous && auth.Token is { } token)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null)
            request.Content = JsonContent.Create(body, body.GetType(), options: JsonOptions);

        HttpResponseMessage response;
        try
        {
            response = await http.SendAsync(request);
        }
        catch (HttpRequestException ex)
        {
            throw new ApiException(HttpStatusCode.ServiceUnavailable, "network", ex.Message);
        }

        using (response)
        {
            if (response.IsSuccessStatusCode)
            {
                if (response.StatusCode == HttpStatusCode.NoContent || typeof(T) == typeof(object)) return default!;
                return (await response.Content.ReadFromJsonAsync<T>(JsonOptions))!;
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized && !anonymous && Unauthorized is not null)
                await Unauthorized.Invoke();

            ApiProblem? problem = null;
            try { problem = await response.Content.ReadFromJsonAsync<ApiProblem>(JsonOptions); }
            catch (JsonException) { }
            catch (NotSupportedException) { }

            throw new ApiException(response.StatusCode, problem?.Code,
                problem?.Detail ?? problem?.Title ?? response.ReasonPhrase ?? "Request failed");
        }
    }
}
