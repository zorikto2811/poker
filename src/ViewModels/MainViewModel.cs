using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Forms;
using PokerLogViewer.Models;
using PokerLogViewer.Services;

namespace PokerLogViewer.ViewModels;

public sealed class MainViewModel : ViewModelBase
{
    private readonly IPokerLogScannerService _scannerService;
    private readonly List<PokerHand> _allHands = new();

    private string _selectedFolder = string.Empty;
    private string _statusText = "Укажите папку и нажмите \"Начать сканирование\".";
    private bool _isScanning;
    private string? _selectedTableName;
    private long? _selectedHandId;
    private PokerHand? _selectedHand;
    private Thread? _scanThread;

    public MainViewModel()
        : this(new PokerLogScannerService())
    {
    }

    public MainViewModel(IPokerLogScannerService scannerService)
    {
        _scannerService = scannerService;
        BrowseFolderCommand = new RelayCommand(_ => BrowseFolder());
        StartScanCommand = new RelayCommand(_ => StartScan(), _ => !IsScanning);
    }

    public string SelectedFolder
    {
        get => _selectedFolder;
        set => SetProperty(ref _selectedFolder, value);
    }

    public string StatusText
    {
        get => _statusText;
        set => SetProperty(ref _statusText, value);
    }

    public bool IsScanning
    {
        get => _isScanning;
        set
        {
            if (SetProperty(ref _isScanning, value))
            {
                StartScanCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public ObservableCollection<string> TableNames { get; } = new();
    public ObservableCollection<long> HandIds { get; } = new();
    public ObservableCollection<string> Players { get; } = new();
    public ObservableCollection<string> Winners { get; } = new();

    public string? SelectedTableName
    {
        get => _selectedTableName;
        set
        {
            if (SetProperty(ref _selectedTableName, value))
            {
                RefreshHandIds();
                SelectedHandId = null;
                SelectedHand = null;
            }
        }
    }

    public long? SelectedHandId
    {
        get => _selectedHandId;
        set
        {
            if (SetProperty(ref _selectedHandId, value))
            {
                RefreshSelectedHand();
            }
        }
    }

    public PokerHand? SelectedHand
    {
        get => _selectedHand;
        set => SetProperty(ref _selectedHand, value);
    }

    public RelayCommand BrowseFolderCommand { get; }
    public RelayCommand StartScanCommand { get; }

    private void BrowseFolder()
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "Выберите папку с JSON-логами",
            UseDescriptionForTitle = true,
            ShowNewFolderButton = false
        };

        if (!string.IsNullOrWhiteSpace(SelectedFolder) && Directory.Exists(SelectedFolder))
        {
            dialog.InitialDirectory = SelectedFolder;
        }

        if (dialog.ShowDialog() == DialogResult.OK)
        {
            SelectedFolder = dialog.SelectedPath;
            StatusText = "Папка выбрана. Готово к сканированию.";
        }
    }

    private void StartScan()
    {
        if (IsScanning)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(SelectedFolder) || !Directory.Exists(SelectedFolder))
        {
            StatusText = "❌ Укажите корректную папку.";
            return;
        }

        IsScanning = true;
        StatusText = "Сканирование...";

        _scanThread = new Thread(() =>
        {
            try
            {
                var result = _scannerService.ScanDirectory(SelectedFolder, filePath =>
                {
                    Application.Current.Dispatcher.BeginInvoke(() =>
                    {
                        StatusText = $"Сканирование... {Path.GetFileName(filePath)}";
                    });
                });

                Application.Current.Dispatcher.BeginInvoke(() =>
                {
                    ApplyScanResult(result);
                });
            }
            catch (ThreadInterruptedException)
            {
                Application.Current.Dispatcher.BeginInvoke(() =>
                {
                    IsScanning = false;
                    StatusText = "❌ Сканирование прервано.";
                });
            }
            catch (Exception ex)
            {
                Application.Current.Dispatcher.BeginInvoke(() =>
                {
                    IsScanning = false;
                    StatusText = $"❌ Ошибка: {ex.Message}";
                });
            }
        })
        {
            IsBackground = true,
            Name = "PokerLogScannerThread"
        };

        _scanThread.Start();
    }

    private void ApplyScanResult(ScanResult result)
    {
        _allHands.Clear();
        _allHands.AddRange(result.Hands);

        TableNames.Clear();
        foreach (var tableName in _allHands
                     .Where(h => !string.IsNullOrWhiteSpace(h.TableName))
                     .Select(h => h.TableName.Trim())
                     .Distinct(StringComparer.OrdinalIgnoreCase)
                     .OrderBy(x => x, StringComparer.CurrentCultureIgnoreCase))
        {
            TableNames.Add(tableName);
        }

        HandIds.Clear();
        Players.Clear();
        Winners.Clear();
        SelectedTableName = null;
        SelectedHandId = null;
        SelectedHand = null;

        IsScanning = false;
        StatusText = result.Errors.Count == 0
            ? $"✅ Готово ({result.ProcessedFiles} файлов обработано)"
            : $"✅ Готово ({result.ProcessedFiles} файлов обработано, ошибок: {result.Errors.Count})";
    }

    private void RefreshHandIds()
    {
        HandIds.Clear();
        Players.Clear();
        Winners.Clear();

        if (string.IsNullOrWhiteSpace(SelectedTableName))
        {
            return;
        }

        foreach (var handId in _allHands
                     .Where(h => string.Equals(h.TableName, SelectedTableName, StringComparison.OrdinalIgnoreCase))
                     .Select(h => h.HandID)
                     .Distinct()
                     .OrderBy(x => x))
        {
            HandIds.Add(handId);
        }
    }

    private void RefreshSelectedHand()
    {
        Players.Clear();
        Winners.Clear();

        if (string.IsNullOrWhiteSpace(SelectedTableName) || SelectedHandId is null)
        {
            SelectedHand = null;
            return;
        }

        var hand = _allHands.FirstOrDefault(h =>
            string.Equals(h.TableName, SelectedTableName, StringComparison.OrdinalIgnoreCase) &&
            h.HandID == SelectedHandId.Value);

        SelectedHand = hand;
        if (hand is null)
        {
            return;
        }

        foreach (var player in hand.Players)
        {
            Players.Add(player);
        }

        foreach (var winner in hand.Winners)
        {
            Winners.Add(winner);
        }
    }
}
