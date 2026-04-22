using PokerLogViewer.Models;

namespace PokerLogViewer.Services;

public interface IPokerLogScannerService
{
    ScanResult ScanDirectory(string rootPath, Action<string>? onFileProcessed = null);
}

public sealed class ScanResult
{
    public List<PokerHand> Hands { get; } = new();
    public int ProcessedFiles { get; set; }
    public List<string> Errors { get; } = new();
}
