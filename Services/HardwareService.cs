namespace Aichat.Services;

public class HardwareService
{
    public ulong GetTotalVramBytes()
    {
        // In a production app, we would use System.Management (WMI) to query Win32_VideoController AdapterRAM on Windows.
        // For this prototype, we return a simulated value.
        // To test the warning dialog, set this to 4L * 1024 * 1024 * 1024 (4GB).
        return 8L * 1024 * 1024 * 1024; // 8GB
    }
}
