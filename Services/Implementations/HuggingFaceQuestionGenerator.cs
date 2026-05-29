namespace WebApplication1.Services.Implementations;

using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using WebApplication1.Services.Interfaces;

public class HuggingFaceQuestionGenerator : IAIQuestionGenerator
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<HuggingFaceQuestionGenerator> _logger;
    private readonly string _apiKey;
    private readonly string _model;

    public HuggingFaceQuestionGenerator(HttpClient httpClient, IConfiguration configuration, ILogger<HuggingFaceQuestionGenerator> logger)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _logger = logger;
        _apiKey = _configuration["HuggingFace:ApiKey"] ?? throw new InvalidOperationException("HuggingFace:ApiKey not configured");
        _model = _configuration["HuggingFace:Model"] ?? "mistralai/Mistral-7B-Instruct";
    }

    public async Task<List<string>> GenerateQuestionsAsync(string memoryContent)
    {
        const int maxNewTokens = 300;
        const double temperature = 0.7;

        _logger.LogInformation("Starting question generation via Hugging Face. Model: {Model}. This may take 20-25 seconds.", _model);

        var promptTemplate = $@"<s>[INST]
You are a reflective journaling assistant.

Generate exactly 3 emotionally intelligent and specific follow-up questions
based on the journal entry below.

Rules:
- Return ONLY valid JSON.
- No markdown.
- No explanations.
- No extra text.
- No commentary.
- The JSON must match exactly this format:

{{
  ""questions"": [
    ""Question 1 text"",
    ""Question 2 text"",
    ""Question 3 text""
  ]
}}

Journal Entry:
""""""
{memoryContent}
""""""
[/INST]";

        var requestBody = new
        {
            inputs = promptTemplate,
            parameters = new
            {
                max_new_tokens = maxNewTokens,
                temperature = temperature,
                return_full_text = false
            }
        };

        var request = new HttpRequestMessage(HttpMethod.Post, $"https://router.huggingface.co/hf-inference/models/{_model}")
        {
            Content = new StringContent(
                JsonSerializer.Serialize(requestBody),
                System.Text.Encoding.UTF8,
                "application/json"
            )
        };

        request.Headers.Add("Authorization", $"Bearer {_apiKey}");

        _logger.LogInformation("Sending request to Hugging Face API. Waiting for response (may take 20-25 seconds)...");
        var response = await _httpClient.SendAsync(request);
        _logger.LogInformation("Received response from Hugging Face API with status {StatusCode}.", (int)response.StatusCode);
        
        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync();
            throw new InvalidOperationException(
                $"Hugging Face API returned {(int)response.StatusCode} {response.StatusCode}. " +
                $"Ensure your API key is valid and the model is available. " +
                $"Response: {errorContent}");
        }

        var responseContent = await response.Content.ReadAsStringAsync();
        var jsonResponse = JsonSerializer.Deserialize<JsonElement>(responseContent);

        if (jsonResponse.ValueKind != JsonValueKind.Array || jsonResponse.GetArrayLength() == 0)
            throw new InvalidOperationException("Unexpected Hugging Face response format.");

        var generatedText = jsonResponse[0]
            .GetProperty("generated_text")
            .GetString();

        if (string.IsNullOrWhiteSpace(generatedText))
            throw new InvalidOperationException("AI returned empty response.");

        var questions = ExtractQuestionsFromResponse(generatedText);
        return questions;
    }

    private List<string> ExtractQuestionsFromResponse(string response)
    {
        var trimmedResponse = response.Trim();

        // Extract JSON block from response (handles extra text before/after)
        var jsonMatch = Regex.Match(trimmedResponse, @"\{[\s\S]*\}", RegexOptions.Multiline);
        var jsonString = jsonMatch.Success ? jsonMatch.Value : trimmedResponse;

        AIQuestionResponse? parsedResponse;
        try
        {
            parsedResponse = JsonSerializer.Deserialize<AIQuestionResponse>(jsonString);
        }
        catch (JsonException)
        {
            throw new InvalidOperationException("Failed to parse AI response as JSON.");
        }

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
