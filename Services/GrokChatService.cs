using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace Aichat.Services;

public class GrokChatService : IChatService
{
    private readonly HttpClient _httpClient;

    public GrokChatService()
    {
        _httpClient = new HttpClient();
    }

    public async Task<string> SendMessageAsync(string message, string apiKey)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return "Error: API Key is required.";
        }

        try
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "https://api.x.ai/v1/chat/completions");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

            var payload = new
            {
                model = "grok-beta", // Default model, can be updated
                messages = new[]
                {
                    new { role = "user", content = message }
                }
            };

            var jsonContent = JsonSerializer.Serialize(payload);
            request.Content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

            var response = await _httpClient.SendAsync(request);
            var responseContent = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                return $"API Error ({response.StatusCode}): {responseContent}";
            }

            var result = JsonSerializer.Deserialize<JsonElement>(responseContent);
            return result.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString() ?? string.Empty;
        }
        catch (Exception ex)
        {
            return $"Exception: {ex.Message}";
        }
    }

    public async Task<(bool IsValid, string Message)> ValidateApiKeyAsync(string apiKey)
    {
        if (string.IsNullOrWhiteSpace(apiKey)) return (false, "Key is empty");

        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get, "https://api.x.ai/v1/models");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey.Trim());
            
            var response = await _httpClient.SendAsync(request);
            if (response.IsSuccessStatusCode)
            {
                return (true, "Valid Key!");
            }
            
            var responseContent = await response.Content.ReadAsStringAsync();
            return (false, $"{(int)response.StatusCode}: {responseContent}");
        }
        catch (Exception ex)
        {
            return (false, $"Exception: {ex.Message}");
        }
    }
}
