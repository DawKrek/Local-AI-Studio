using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using Aichat.Models;
using Aichat.Services;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Aichat.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    private readonly ImageGenerationService _generationService;
    private readonly HardwareService _hardwareService;

    [ObservableProperty]
    private string _prompt = "";

    [ObservableProperty]
    private string _negativePrompt = "anime, cartoon, illustration, drawing, painting, digital art, comic, manga, CGI, 3d render, cel shading, stylized, unrealistic, blurry, low quality, bad anatomy, deformed face, poorly drawn face, asymmetrical eyes, mutated, extra fingers, watermark";

    [ObservableProperty]
    private int _imageWidth = 512;

    [ObservableProperty]
    private int _imageHeight = 512;

    private int _imageSteps = 4;
    public int ImageSteps
    {
        get => _imageSteps;
        set => SetProperty(ref _imageSteps, Math.Clamp(value, 1, 50));
    }

    private double _imageCfgScale = 1.5;
    public double ImageCfgScale
    {
        get => _imageCfgScale;
        set => SetProperty(ref _imageCfgScale, Math.Clamp(value, 1.0, 10.0));
    }

    private int _videoSteps = 20;
    public int VideoSteps
    {
        get => _videoSteps;
        set => SetProperty(ref _videoSteps, Math.Clamp(value, 1, 50));
    }

    private double _videoCfgScale = 7.5;
    public double VideoCfgScale
    {
        get => _videoCfgScale;
        set => SetProperty(ref _videoCfgScale, Math.Clamp(value, 1.0, 20.0));
    }

    [ObservableProperty]
    private int _seed = 123456789;

    [ObservableProperty]
    private bool _isRandomSeed = true;

    private int _videoLengthSeconds = 2;
    public int VideoLengthSeconds
    {
        get => _videoLengthSeconds;
        set => SetProperty(ref _videoLengthSeconds, Math.Clamp(value, 1, 4));
    }

    [ObservableProperty]
    private Bitmap? _generatedImage;

    [ObservableProperty]
    private bool _isGenerating;

    [ObservableProperty]
    private bool _showVramWarning;

    [ObservableProperty]
    private string _statusMessage = "Ready. Ensure the Python backend is running on port 8000.";

    public MainWindowViewModel()
    {
        _generationService = new ImageGenerationService();
        _hardwareService = new HardwareService();

        CheckHardware();
    }

    private void CheckHardware()
    {
        ulong vramBytes = _hardwareService.GetTotalVramBytes();
        if (vramBytes < 6L * 1024 * 1024 * 1024) // Less than 6GB
        {
            ShowVramWarning = true;
        }
    }

    [RelayCommand]
    private async Task GenerateImageAsync()
    {
        if (string.IsNullOrWhiteSpace(Prompt)) return;

        IsGenerating = true;
        StatusMessage = "Generating... (This may take a while depending on hardware)";

        try
        {
            var parameters = new GenerationParameters
            {
                Prompt = this.Prompt,
                NegativePrompt = this.NegativePrompt,
                Width = this.ImageWidth,
                Height = this.ImageHeight,
                Steps = this.ImageSteps,
                CfgScale = this.ImageCfgScale,
                Seed = this.IsRandomSeed ? -1 : this.Seed
            };

            var imageBytes = await _generationService.GenerateImageAsync(parameters);

            using var stream = new MemoryStream(imageBytes);
            GeneratedImage = new Bitmap(stream);

            // Save to disk with metadata
            SaveImage(imageBytes, parameters);

            StatusMessage = "Generation complete!";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
        }
        finally
        {
            IsGenerating = false;
        }
    }

    private void SaveImage(byte[] imageBytes, GenerationParameters parameters)
    {
        if (imageBytes == null || imageBytes.Length == 0)
        {
            StatusMessage = "Save failed: Image data is empty or invalid.";
            return;
        }

        try
        {
            // Save to Outputs/Images directory
            var directory = Path.Combine(Environment.CurrentDirectory, "Outputs", "Images");
            Directory.CreateDirectory(directory);

            var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            var filename = $"gen_{timestamp}.png";
            var path = Path.Combine(directory, filename);
            
            File.WriteAllBytes(path, imageBytes);
            
            // Save metadata alongside
            var metaPath = Path.Combine(directory, $"gen_{timestamp}.txt");
            var metaContent = $"Prompt: {parameters.Prompt}\nNegative: {parameters.NegativePrompt}\nSeed: {(parameters.Seed == -1 ? "Random" : parameters.Seed.ToString())}\nSteps: {parameters.Steps}\nCFG: {parameters.CfgScale}\nSize: {parameters.Width}x{parameters.Height}";
            File.WriteAllText(metaPath, metaContent);
        }
        catch (Exception ex)
        {
            StatusMessage = $"Saved failed: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task GenerateVideoAsync()
    {
        if (string.IsNullOrWhiteSpace(Prompt)) return;

        IsGenerating = true;
        StatusMessage = "Generating Video... (This takes a few minutes)";

        try
        {
            var parameters = new VideoGenerationParameters
            {
                Prompt = this.Prompt,
                NegativePrompt = this.NegativePrompt,
                Width = 256, // Fixed resolution for Text-to-Video-MS
                Height = 256,
                NumFrames = this.VideoLengthSeconds * 8, // 8 FPS
                Steps = this.VideoSteps,
                CfgScale = this.VideoCfgScale,
                Seed = this.IsRandomSeed ? -1 : this.Seed
            };

            var videoBytes = await _generationService.GenerateVideoAsync(parameters);
            SaveVideo(videoBytes, parameters);

            StatusMessage = "Video Generation complete!";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
        }
        finally
        {
            IsGenerating = false;
        }
    }

    private void SaveVideo(byte[] videoBytes, VideoGenerationParameters parameters)
    {
        if (videoBytes == null || videoBytes.Length == 0)
        {
            StatusMessage = "Save failed: Video data is empty or invalid.";
            return;
        }

        try
        {
            // Save to Outputs/Videos directory
            var directory = Path.Combine(Environment.CurrentDirectory, "Outputs", "Videos");
            Directory.CreateDirectory(directory);

            var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            var filename = $"video_{timestamp}.mp4";
            var path = Path.Combine(directory, filename);
            
            File.WriteAllBytes(path, videoBytes);
            
            var metaPath = Path.Combine(directory, $"video_{timestamp}.txt");
            var metaContent = $"Prompt: {parameters.Prompt}\nNegative: {parameters.NegativePrompt}\nSeed: {(parameters.Seed == -1 ? "Random" : parameters.Seed.ToString())}\nSteps: {parameters.Steps}\nCFG: {parameters.CfgScale}\nSize: {parameters.Width}x{parameters.Height}\nFrames: {parameters.NumFrames}";
            File.WriteAllText(metaPath, metaContent);

            // Open the video automatically
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            StatusMessage = $"Video saved but failed to open: {ex.Message}";
    }
}
}