using System.Net.Http.Json;
using System.Text.Json.Serialization;
using EduQuest.Application.Abstractions;
using EduQuest.Domain.Enums;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EduQuest.Infrastructure.Ai;

/// <summary>
/// AI companion adapter. Privacy by design: the request carries only the question and the age band — never a
/// name, an id or an account. The result is untrusted: <c>HintService</c> runs it through the safety policy and
/// falls back to the offline templates on any failure, timeout or rejection.
/// </summary>
internal sealed class OpenAiCompatibleHintProvider(
    HttpClient http,
    IOptions<AiHintOptions> options,
    ILogger<OpenAiCompatibleHintProvider> logger) : IHintProvider
{
    public string Name => "ai";
    public int Order => 0;

    public async Task<string?> GetHintAsync(HintContext context, CancellationToken ct)
    {
        var o = options.Value;
        if (!o.Enabled || string.IsNullOrWhiteSpace(o.ApiKey)) return null;

        var request = new ChatRequest(
            o.Model,
            [
                new ChatMessage("system", SystemPrompt(context.Language)),
                new ChatMessage("user", UserPrompt(context))
            ],
            o.MaxTokens,
            0.4);

        try
        {
            using var message = new HttpRequestMessage(HttpMethod.Post, o.Endpoint) { Content = JsonContent.Create(request) };
            message.Headers.Authorization = new("Bearer", o.ApiKey);
            using var response = await http.SendAsync(message, ct);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("AI hint endpoint answered {Status}", (int)response.StatusCode);
                return null;
            }
            var body = await response.Content.ReadFromJsonAsync<ChatResponse>(ct);
            return body?.Choices?.FirstOrDefault()?.Message?.Content?.Trim();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            logger.LogWarning(ex, "AI hint provider unavailable, falling back");
            return null;
        }
    }

    internal static string SystemPrompt(GameLanguage language)
    {
        var lang = language switch
        {
            GameLanguage.French => "French",
            GameLanguage.Arabic => "Modern Standard Arabic",
            _ => "English"
        };
        return $"""
            You are a kind tutor in an educational game for young children.
            Give ONE short hint (max 2 sentences, under 200 characters) in {lang}.
            Never give or spell out the answer, never list the options, never include links, never ask personal questions.
            Use simple words suitable for the child's age. Encourage the child.
            """;
    }

    internal static string UserPrompt(HintContext c) =>
        $"""
        Child age: {c.Age}. Subject: {c.Subject}. Skill: {c.SkillCode}.
        Question: {c.Prompt}
        {(string.IsNullOrWhiteSpace(c.Visual) ? "" : "Picture: " + c.Visual)}
        (The correct answer is "{c.CorrectAnswer}" — it is given to you only so the hint points the right way. Do NOT reveal it.)
        """;

    private sealed record ChatRequest(
        [property: JsonPropertyName("model")] string Model,
        [property: JsonPropertyName("messages")] ChatMessage[] Messages,
        [property: JsonPropertyName("max_tokens")] int MaxTokens,
        [property: JsonPropertyName("temperature")] double Temperature);

    private sealed record ChatMessage(
        [property: JsonPropertyName("role")] string Role,
        [property: JsonPropertyName("content")] string Content);

    private sealed record ChatResponse([property: JsonPropertyName("choices")] Choice[]? Choices);
    private sealed record Choice([property: JsonPropertyName("message")] ChatMessage? Message);
}
