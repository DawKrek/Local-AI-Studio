using System.Threading.Tasks;

namespace Aichat.Services;

public interface IChatService
{
    Task<string> SendMessageAsync(string message, string apiKey);
    Task<(bool IsValid, string Message)> ValidateApiKeyAsync(string apiKey);
}
