namespace WebApplication1.Services.Implementations;

using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using WebApplication1.Services.Interfaces;

public class GeminiQuestionGenerator : IAIQuestionGenerator
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<GeminiQuestionGenerator> _logger;
    private readonly string _apiKey;
    private readonly string _model;

    public GeminiQuestionGenerator(HttpClient httpClient, IConfiguration configuration, ILogger<GeminiQuestionGenerator> logger)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _logger = logger;
        _apiKey = _configuration["Gemini:ApiKey"] ?? throw new InvalidOperationException("Gemini:ApiKey not configured");
        _model = _configuration["Gemini:Model"] ?? "gemini-2.5-flash-lite";
    }

    public async Task<List<string>> GenerateQuestionsAsync(string memoryContent)
    {
        _logger.LogInformation("Starting question generation via Gemini API. Model: {Model}.", _model);

        var prompt = $@"You are a reflective journaling assistant.
Generate exactly 3 thoughtful follow-up questions based on the journal entry below.
Return EXACTLY valid JSON in this format:

{{
  ""questions"": [
    ""Question 1?"",
    ""Question 2?"",
    ""Question 3?""
  ]
}}

Journal Entry:
""""""
{memoryContent}
""""""";

        var requestBody = new
        {
            contents = new[]
            {
                new
                {
                    parts = new[]
                    {
                        new
                        {
                            text = prompt
                        }
                    }
                }
            }
        };

        var endpoint = $"https://generativelanguage.googleapis.com/v1beta/models/{_model}:generateContent";
        var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = new StringContent(
                JsonSerializer.Serialize(requestBody),
                System.Text.Encoding.UTF8,
                "application/json"
            )
        };

        request.Headers.Add("x-goog-api-key", _apiKey);

        _logger.LogInformation("Sending request to Gemini API endpoint: {Endpoint}", endpoint);
        var response = await _httpClient.SendAsync(request);
        _logger.LogInformation("Received response from Gemini API with status {StatusCode}.", (int)response.StatusCode);

        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync();
            throw new InvalidOperationException(
                $"Gemini API returned {(int)response.StatusCode} {response.StatusCode}. " +
                $"Ensure your API key is valid and has access to the Gemini model. " +
                $"Response: {errorContent}");
        }

        var responseContent = await response.Content.ReadAsStringAsync();
        var jsonResponse = JsonSerializer.Deserialize<JsonElement>(responseContent);

        var generatedText = ExtractGeneratedText(jsonResponse);

        if (string.IsNullOrWhiteSpace(generatedText))
            throw new InvalidOperationException("Gemini API returned empty response.");

        var questions = ExtractQuestionsFromResponse(generatedText);
        return questions;
    }

    private string ExtractGeneratedText(JsonElement jsonResponse)
    {
        try
        {
            var candidates = jsonResponse.GetProperty("candidates");
            if (candidates.GetArrayLength() == 0)
                throw new InvalidOperationException("Gemini API returned no candidates.");

            var content = candidates[0].GetProperty("content");
            var parts = content.GetProperty("parts");
            if (parts.GetArrayLength() == 0)
                throw new InvalidOperationException("Gemini API returned no parts in content.");

            var text = parts[0].GetProperty("text").GetString();
            return text ?? throw new InvalidOperationException("No text found in Gemini response.");
        }
        catch (KeyNotFoundException ex)
        {
            throw new InvalidOperationException($"Unexpected Gemini API response format: {ex.Message}");
        }
    }

    private List<string> ExtractQuestionsFromResponse(string response)
    {
        var trimmedResponse = response.Trim();
        
        _logger.LogInformation("Raw Gemini response received: {RawResponse}", trimmedResponse);

        // Remove markdown code block formatting if present (backticks)
        var jsonString = trimmedResponse;
        if (trimmedResponse.StartsWith("```"))
        {
            // Remove ```json or ``` at start
            var startIndex = trimmedResponse.IndexOf('\n');
            if (startIndex > 0)
            {
                jsonString = trimmedResponse[(startIndex + 1)..];
            }
        }
        
        // Remove closing ``` if present
        if (jsonString.EndsWith("```"))
        {
            jsonString = jsonString[..^3];
        }
        
        jsonString = jsonString.Trim();
        _logger.LogInformation("Cleaned JSON string for parsing: {CleanedJson}", jsonString);

        GeminiQuestionResponse? parsedResponse;
        try
        {
            parsedResponse = JsonSerializer.Deserialize<GeminiQuestionResponse>(jsonString);
        }
        catch (JsonException ex)
        {
            _logger.LogError("JSON parsing failed. Raw response was: {RawResponse}", trimmedResponse);
            throw new InvalidOperationException($"Failed to parse Gemini response as JSON: {ex.Message}");
        }

        ValidateAIResponse(parsedResponse);
        return parsedResponse!.Questions;
    }

    private void ValidateAIResponse(GeminiQuestionResponse? response)
    {
        if (response == null)
            throw new InvalidOperationException("Failed to parse Gemini response as JSON.");

        if (response.Questions == null)
            throw new InvalidOperationException("Gemini response missing 'questions' property.");

        if (response.Questions.Count != 3)
            throw new InvalidOperationException($"Gemini must generate exactly 3 questions, got {response.Questions.Count}.");

        foreach (var question in response.Questions)
        {
            if (string.IsNullOrWhiteSpace(question?.Trim()))
                throw new InvalidOperationException("Gemini generated empty question.");
        }
    }

    private class GeminiQuestionResponse
    {
        [JsonPropertyName("questions")]
        public List<string> Questions { get; set; } = new();
    }
}
