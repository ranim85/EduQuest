namespace EduQuest.Infrastructure.Ai;

/// <summary>
/// Bound from the "Ai" section. Any OpenAI-compatible chat/completions endpoint works (OpenAI, Azure OpenAI,
/// Mistral, a local Ollama/LM Studio...). When <see cref="Enabled"/> is false the offline templates are used.
/// </summary>
public sealed class AiHintOptions
{
    public const string SectionName = "Ai";

    public bool Enabled { get; set; }
    public string Endpoint { get; set; } = "https://api.openai.com/v1/chat/completions";
    public string Model { get; set; } = "gpt-4o-mini";
    public string? ApiKey { get; set; }
    public int TimeoutSeconds { get; set; } = 5;
    public int MaxTokens { get; set; } = 80;
}
