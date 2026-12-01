
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using LifeLink.Application.DTOs.DonorAgent;
using LifeLink.Application.Interfaces.Services;
using Microsoft.Extensions.Options;

namespace LifeLink.Infrastructure.AI;

public class OllamaDonorAgentProvider : IDonorAgentProvider
{
    private readonly HttpClient _httpClient;
    private readonly OllamaSettings _settings;

    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web)
        {
            PropertyNameCaseInsensitive = true
        };

    public OllamaDonorAgentProvider(
        HttpClient httpClient,
        IOptions<OllamaSettings> options)
    {
        _httpClient = httpClient;
        _settings = options.Value;

        if (!Uri.TryCreate(
                _settings.BaseUrl,
                UriKind.Absolute,
                out var baseUri) ||
            (baseUri.Scheme != Uri.UriSchemeHttp &&
             baseUri.Scheme != Uri.UriSchemeHttps))
        {
            throw new InvalidOperationException(
                "Ollama BaseUrl must be a valid HTTP or HTTPS URL.");
        }

        if (string.IsNullOrWhiteSpace(_settings.Model))
        {
            throw new InvalidOperationException(
                "Ollama model is not configured.");
        }

        if (_settings.TimeoutSeconds <= 0)
        {
            throw new InvalidOperationException(
                "Ollama timeout must be greater than zero.");
        }

        _httpClient.BaseAddress = baseUri;
        _httpClient.Timeout =
            TimeSpan.FromSeconds(_settings.TimeoutSeconds);
    }

    public async Task<DonorAgentDecision> GetDecisionAsync(
        IReadOnlyList<DonorAgentChatMessage> messages,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(messages);

        if (messages.Count == 0)
        {
            throw new ArgumentException(
                "Agent messages cannot be empty.",
                nameof(messages));
        }

        var ollamaMessages = messages.Select(message => new
        {
            role = message.Role,
            content = message.Content
        }).ToArray();

        var ollamaRequest = new
        {
            model = _settings.Model,
            messages = ollamaMessages,
            stream = false,
            format = "json",
            options = new
            {
                temperature = 0.0
            }
        };

        using var response = await _httpClient.PostAsJsonAsync(
            "/api/chat",
            ollamaRequest,
            cancellationToken);

        response.EnsureSuccessStatusCode();

        var ollamaResponse =
            await response.Content.ReadFromJsonAsync<OllamaChatResponse>(
                JsonOptions,
                cancellationToken);

        var content = ollamaResponse?.Message?.Content;

        if (string.IsNullOrWhiteSpace(content))
        {
            throw new InvalidOperationException(
                "Ollama returned an empty agent decision.");
        }

        DonorAgentDecision? decision;

        try
        {
            decision = JsonSerializer.Deserialize<DonorAgentDecision>(
                content,
                JsonOptions);
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException(
                "Ollama returned an invalid agent decision.",
                exception);
        }

        if (decision is null)
        {
            throw new InvalidOperationException(
                "Unable to deserialize the agent decision.");
        }

        ValidateDecision(decision);

        return decision;
    }

    private static void ValidateDecision(
        DonorAgentDecision decision)
    {
        decision.Type = decision.Type.Trim().ToLowerInvariant();

        switch (decision.Type)
        {
            case "tool_call":

                if (string.IsNullOrWhiteSpace(decision.ToolName))
                {
                    throw new InvalidOperationException(
                        "Agent selected a tool without providing its name.");
                }

                decision.ToolName = decision.ToolName.Trim();

                break;

            case "final":

                if (string.IsNullOrWhiteSpace(decision.Answer))
                {
                    throw new InvalidOperationException(
                        "Agent returned an empty final answer.");
                }

                decision.Answer = decision.Answer.Trim();

                break;

            default:

                throw new InvalidOperationException(
                    "Agent returned an unsupported decision type.");
        }
    }

    private sealed class OllamaChatResponse
    {
        [JsonPropertyName("message")]
        public OllamaMessage? Message { get; set; }
    }

    private sealed class OllamaMessage
    {
        [JsonPropertyName("content")]
        public string? Content { get; set; }
    }
}
