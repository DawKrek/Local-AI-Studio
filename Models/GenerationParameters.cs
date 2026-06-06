namespace Aichat.Models;

public class GenerationParameters
{
    public string Prompt { get; set; } = string.Empty;
    public string NegativePrompt { get; set; } = string.Empty;
    public int Width { get; set; } = 512;
    public int Height { get; set; } = 512;
    public int Steps { get; set; } = 20;
    public double CfgScale { get; set; } = 7.5;
    public int Seed { get; set; } = -1;
}
