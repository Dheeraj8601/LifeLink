namespace LifeLink.Infrastructure.AI;

public class OllamaSettings
{
    public const string SectionName = "Ollama";

    public string BaseUrl { get; set; } =
        "http://localhost:11434";

    public string Model { get; set; } =
        "llama3.2:latest";

    public int TimeoutSeconds { get; set; } = 120;
}