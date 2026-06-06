using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Aichat.Models;

namespace Aichat.Services;

public class ImageGenerationService
{
    private readonly HttpClient _httpClient;

    public ImageGenerationService()
    {
        _httpClient = new HttpClient();
        _httpClient.Timeout = TimeSpan.FromMinutes(5); // Image generation can take a long time
    }

    public async Task<byte[]> GenerateImageAsync(GenerationParameters parameters)
    {
        var jsonContent = JsonSerializer.Serialize(parameters, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower });
        var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

        var response = await _httpClient.PostAsync("http://127.0.0.1:8000/generate", content);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync();
            throw new Exception($"Backend Error ({(int)response.StatusCode}): {error}");
        }

        return await response.Content.ReadAsByteArrayAsync();
    }

    public async Task<byte[]> GenerateVideoAsync(VideoGenerationParameters parameters)
    {
        var jsonContent = JsonSerializer.Serialize(parameters, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower });
        var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

        var response = await _httpClient.PostAsync("http://127.0.0.1:8000/generate-video", content);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync();
            throw new Exception($"Backend Error ({(int)response.StatusCode}): {error}");
        }

        return await response.Content.ReadAsByteArrayAsync();
    }
}
