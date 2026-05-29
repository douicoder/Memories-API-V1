namespace WebApplication1.Services.Implementations;

using System.Text.Json;
using Microsoft.Extensions.Configuration;
using WebApplication1.Services.Interfaces;

public class OpenAIQuestionGenerator : IAIQuestionGenerator
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly string _apiKey;

    public OpenAIQuestionGenerator(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _apiKey = _configuration["OpenAI:ApiKey"] ?? throw new InvalidOperationException("OpenAI:ApiKey not configured");
    }

    public async Task<List<string>> GenerateQuestionsAsync(string memoryContent)
    {
        const string model = "gpt-3.5-turbo";
        const double temperature = 0.7;
        const int maxTokens = 500;

        var systemPrompt = "You are a reflective journaling assistant. You generate emotionally intelligent, specific follow-up questions based on journal entries. You ALWAYS return strict JSON. You NEVER include explanations, formatting, or commentary.";

        var userPrompt = $@"Generate exactly 3 emotionally intelligent and specific reflective questions based on the journal entry below.

Return ONLY valid JSON in this format:

{{
  ""questions"": [
    ""question 1"",
    ""question 2"",
    ""question 3""
  ]
}}

Journal Entry:
""{memoryContent}""";

        var requestBody = new
        {
            model,
            temperature,
            max_tokens = maxTokens,
            messages = new[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user", content = userPrompt }
            }
        };

        var request = new HttpRequestMessage(HttpMethod.Post, "https://api.openai.com/v1/chat/completions")
        {
            Content = new StringContent(
                JsonSerializer.Serialize(requestBody),
                System.Text.Encoding.UTF8,
                "application/json"
            )
        };

        request.Headers.Add("Authorization", $"Bearer {_apiKey}");

        var response = await _httpClient.SendAsync(request);
        response.EnsureSuccessStatusCode();

        var responseContent = await response.Content.ReadAsStringAsync();
        var jsonResponse = JsonSerializer.Deserialize<JsonElement>(responseContent);

        var messageContent = jsonResponse.GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString();

        if (string.IsNullOrWhiteSpace(messageContent))
            throw new InvalidOperationException("AI returned empty response.");

        var parsedResponse = JsonSerializer.Deserialize<AIQuestionResponse>(messageContent);

        ValidateAIResponse(parsedResponse);

        return parsedResponse!.Questions;
    }

    private void ValidateAIResponse(AIQuestionResponse? response)
    {
        if (response == null)
            throw new InvalidOperationException("Failed to parse AI response as JSON.");

        if (response.Questions == null)
            throw new InvalidOperationException("AI response missing 'questions' property.");

        if (response.Questions.Count != 3)
            throw new InvalidOperationException($"AI must generate exactly 3 questions, got {response.Questions.Count}.");

        foreach (var question in response.Questions)
        {
            if (string.IsNullOrWhiteSpace(question?.Trim()))
                throw new InvalidOperationException("AI generated empty question.");
        }
    }

    private class AIQuestionResponse
    {
        public List<string> Questions { get; set; } = new();
    }
}
