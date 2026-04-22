using System.Diagnostics;
using System.Text.Json;
using PokerLogViewer.Models;

namespace PokerLogViewer.Services;

public sealed class PokerLogScannerService : IPokerLogScannerService
{
    public ScanResult ScanDirectory(string rootPath, Action<string>? onFileProcessed = null)
    {
        var result = new ScanResult();

        if (string.IsNullOrWhiteSpace(rootPath))
        {
            throw new ArgumentException("Путь к директории пуст.", nameof(rootPath));
        }

        if (!Directory.Exists(rootPath))
        {
            throw new DirectoryNotFoundException($"Папка не найдена: {rootPath}");
        }

        IEnumerable<string> files;
        try
        {
            files = Directory.EnumerateFiles(rootPath, "*.json", SearchOption.AllDirectories);
        }
        catch (Exception ex)
        {
            throw new IOException($"Не удалось получить список файлов: {ex.Message}", ex);
        }

        foreach (var file in files)
        {
            try
            {
                var json = File.ReadAllText(file);
                var hands = JsonSerializer.Deserialize<List<PokerHand>>(json, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                if (hands is not null && hands.Count > 0)
                {
                    foreach (var hand in hands)
                    {
                        hand.TableName ??= string.Empty;
                        hand.Players ??= new List<string>();
                        hand.Winners ??= new List<string>();
                        hand.WinAmount ??= string.Empty;
                    }

                    result.Hands.AddRange(hands);
                }

                result.ProcessedFiles++;
                onFileProcessed?.Invoke(file);
            }
            catch (JsonException ex)
            {
                var message = $"JSON ошибка в '{file}': {ex.Message}";
                result.Errors.Add(message);
                Debug.WriteLine(message);
            }
            catch (IOException ex)
            {
                var message = $"I/O ошибка в '{file}': {ex.Message}";
                result.Errors.Add(message);
                Debug.WriteLine(message);
            }
            catch (UnauthorizedAccessException ex)
            {
                var message = $"Нет доступа к '{file}': {ex.Message}";
                result.Errors.Add(message);
                Debug.WriteLine(message);
            }
            catch (Exception ex)
            {
                var message = $"Неожиданная ошибка в '{file}': {ex.Message}";
                result.Errors.Add(message);
                Debug.WriteLine(message);
            }
        }

        return result;
    }
}
