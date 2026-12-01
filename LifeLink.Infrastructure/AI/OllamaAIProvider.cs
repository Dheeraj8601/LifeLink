using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using LifeLink.Application.DTOs.AI;
using LifeLink.Application.Interfaces.Services;
using Microsoft.Extensions.Options;

namespace LifeLink.Infrastructure.AI;

public class OllamaAIProvider : IBloodRequestAIService
{
    private readonly HttpClient _httpClient;
    private readonly OllamaSettings _settings;

    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web)
        {
            PropertyNameCaseInsensitive = true
        };

    public OllamaAIProvider(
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

    public async Task<ExtractBloodRequestResponse>
        ExtractBloodRequestAsync(
            ExtractBloodRequestRequest request,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.Description))
        {
            throw new ArgumentException(
                "Blood request description cannot be empty.",
                nameof(request));
        }

        var currentDate = DateOnly.FromDateTime(DateTime.Today);

        var systemPrompt = BuildSystemPrompt(currentDate);

        var ollamaRequest = new
        {
            model = _settings.Model,

            messages = new[]
            {
                new
                {
                    role = "system",
                    content = systemPrompt
                },
                new
                {
                    role = "user",
                    content = request.Description
                }
            },

            stream = false,
            format = "json"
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

        if (string.IsNullOrWhiteSpace(
                ollamaResponse?.Message?.Content))
        {
            throw new InvalidOperationException(
                "Ollama returned an empty response.");
        }

        ExtractBloodRequestResponse? extractedResponse;

        try
        {
            extractedResponse =
                JsonSerializer.Deserialize<ExtractBloodRequestResponse>(
                    ollamaResponse.Message.Content,
                    JsonOptions);
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException(
                "Ollama returned an invalid JSON response.",
                ex);
        }

        if (extractedResponse is null)
        {
            throw new InvalidOperationException(
                "Unable to extract blood request information.");
        }

        NormalizeResponse(extractedResponse);

        PopulateMissingFields(extractedResponse);

        extractedResponse.RequiresConfirmation = true;

        return extractedResponse;
    }

    private static string BuildSystemPrompt(DateOnly currentDate)
    {
        return $$"""
            You are a structured information extraction assistant
            for a blood donation coordination application.

            Your task is to extract information from a user's
            blood request description.

            Today's date is {{currentDate:yyyy-MM-dd}}.

            Return exactly these JSON properties:

            {
                "bloodGroup": null,
                "unitsRequired": null,
                "hospitalName": null,
                "hospitalAddress": null,
                "cityName": null,
                "urgency": null,
                "requiredDate": null
            }

            RULES:

            1. BloodGroup must be one of:
               A+, A-, B+, B-, AB+, AB-, O+, O-.

            2. Normalize blood group descriptions.
               Example: O positive becomes O+.

            3. UnitsRequired must be a positive integer.
               If not provided, return null.

            4. Urgency must be one of:
               Normal, Urgent, Critical.

            5. Only classify urgency when the user's wording
               provides sufficient information.
               Do not independently assess medical urgency.

            6. Interpret relative dates such as tomorrow,
               today, and next Monday using the supplied date.

            7. RequiredDate must use YYYY-MM-DD format.

            8. Do not invent hospital names, addresses,
               city names, blood groups, quantities, or dates.

            9. If information is missing, return null.

            10. Return valid JSON only.
                Do not include Markdown code fences or explanations.
            """;
    }

    private static void NormalizeResponse(
        ExtractBloodRequestResponse result)
    {
        if (result.BloodGroup is not null)
        {
            result.BloodGroup =
                result.BloodGroup.Trim().ToUpperInvariant();

            if (result.BloodGroup == "O POSITIVE")
                result.BloodGroup = "O+";
            else if (result.BloodGroup == "O NEGATIVE")
                result.BloodGroup = "O-";
        }

        if (result.Urgency is not null)
        {
            var urgency = result.Urgency.Trim();

            result.Urgency =
                urgency.Equals("normal", StringComparison.OrdinalIgnoreCase)
                    ? "Normal"
                : urgency.Equals("urgent", StringComparison.OrdinalIgnoreCase)
                    ? "Urgent"
                : urgency.Equals("critical", StringComparison.OrdinalIgnoreCase)
                    ? "Critical"
                : null;
        }

        if (result.UnitsRequired is <= 0)
        {
            result.UnitsRequired = null;
        }

        result.HospitalName =
            Clean(result.HospitalName);

        result.HospitalAddress =
            Clean(result.HospitalAddress);

        result.CityName =
            Clean(result.CityName);
    }

    private static string? Clean(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }

    private static void PopulateMissingFields(
        ExtractBloodRequestResponse result)
    {
        result.MissingFields = [];

        if (result.BloodGroup is null)
            result.MissingFields.Add("bloodGroup");

        if (result.UnitsRequired is null)
            result.MissingFields.Add("unitsRequired");

        if (result.HospitalName is null)
            result.MissingFields.Add("hospitalName");

        if (result.HospitalAddress is null)
            result.MissingFields.Add("hospitalAddress");

        if (result.CityName is null)
            result.MissingFields.Add("cityName");

        if (result.Urgency is null)
            result.MissingFields.Add("urgency");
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