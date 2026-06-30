using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;
using StorageLens.App.Views;
using StorageLens.Core.Abstractions;
using StorageLens.Core.Models;
using StorageLens.Core.Services;

namespace StorageLens.App.ViewModels;

public sealed partial class MainViewModel : ObservableObject
{
    private readonly IStorageScanner _scanner;
    private readonly IDriveInfoService _driveInfoService;
    private readonly IFileDeletionService _deletionService;
    private readonly IExplorerService _explorerService;
    private readonly ILogger<MainViewModel> _logger;

    private readonly StorageItemFilter _filter = new();
    private readonly StorageItemSorter _sorter = new();
    private readonly List<StorageItem> _allItems = [];
    private readonly Stack<string> _navigationStack = new();

    private CancellationTokenSource? _scanCancellation;
    private string _scanRootPath = string.Empty;
    private long _totalAnalyzedSize;

    public MainViewModel(
        IStorageScanner scanner,
        IDriveInfoService driveInfoService,
        IFileDeletionService deletionService,
        IExplorerService explorerService,
        ILogger<MainViewModel> logger)
    {
        _scanner = scanner;
        _driveInfoService = driveInfoService;
        _deletionService = deletionService;
        _explorerService = explorerService;
        _logger = logger;
    }

    public ObservableCollection<StorageItemViewModel> VisibleItems { get; } = [];

    [ObservableProperty]
    private bool _isScanning;

    [ObservableProperty]
    private bool _hasResults;

    [ObservableProperty]
    private string _currentPath = string.Empty;

    [ObservableProperty]
    private string _scanProgressText = string.Empty;

    [ObservableProperty]
    private double _scanProgressValue;

    [ObservableProperty]
    private bool _isScanProgressIndeterminate = true;

    [ObservableProperty]
    private string _driveName = "—";

    [ObservableProperty]
    private string _totalSpaceText = "—";

    [ObservableProperty]
    private string _usedSpaceText = "—";

    [ObservableProperty]
    private string _freeSpaceText = "—";

    [ObservableProperty]
    private string _usedPercentageText = "—";

    [ObservableProperty]
    private string _analyzedSpaceText = "—";

    [ObservableProperty]
    private string _unaccountedSpaceLabel = "—";

    [ObservableProperty]
    private string _unaccountedSpaceText = "—";

    [ObservableProperty]
    private string _unaccountedSpaceTooltip = string.Empty;

    [ObservableProperty]
    private string _inaccessibleItemsText = "—";

    [ObservableProperty]
    private string _reparsePointsText = "—";

    [ObservableProperty]
    private bool _showScanSummary;

    [ObservableProperty]
    private double _driveUsedPercentage;

    [ObservableProperty]
    private string _selectedSpaceText = "0 B";

    [ObservableProperty]
    private string _selectionSummaryText = "Nenhum item selecionado";

    [ObservableProperty]
    private int _selectedCount;

    [ObservableProperty]
    private string _nameFilter = string.Empty;

    [ObservableProperty]
    private string _extensionFilter = string.Empty;

    [ObservableProperty]
    private string _minimumSizeText = string.Empty;

    [ObservableProperty]
    private ItemTypeFilter _typeFilter = ItemTypeFilter.All;

    [ObservableProperty]
    private SortField _sortField = SortField.Size;

    [ObservableProperty]
    private bool _sortDescending = true;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(NavigateBackCommand))]
    private bool _canNavigateBack;

    [ObservableProperty]
    private bool _isDarkTheme;

    [ObservableProperty]
    private StorageItemViewModel? _selectedItem;

    partial void OnNameFilterChanged(string value) => RefreshVisibleItems();

    partial void OnExtensionFilterChanged(string value) => RefreshVisibleItems();

    partial void OnMinimumSizeTextChanged(string value) => RefreshVisibleItems();

    partial void OnTypeFilterChanged(ItemTypeFilter value) => RefreshVisibleItems();

    partial void OnSortFieldChanged(SortField value) => RefreshVisibleItems();

    partial void OnSortDescendingChanged(bool value) => RefreshVisibleItems();

    partial void OnIsDarkThemeChanged(bool value)
    {
        if (Application.Current.Resources is ResourceDictionary root && root.MergedDictionaries.Count > 0)
        {
            var themeUri = value
                ? new Uri("Themes/DarkTheme.xaml", UriKind.Relative)
                : new Uri("Themes/LightTheme.xaml", UriKind.Relative);
            root.MergedDictionaries[0] = new ResourceDictionary { Source = themeUri };
        }
    }

    [RelayCommand]
    private async Task SelectFolderAsync()
    {
        var dialog = new OpenFolderDialog
        {
            Title = "Selecionar pasta para análise",
            Multiselect = false
        };

        if (dialog.ShowDialog() != true)
            return;

        await StartScanAsync(dialog.FolderName);
    }

    [RelayCommand]
    private void CancelScan()
    {
        _scanCancellation?.Cancel();
        ScanProgressText = "Cancelando análise...";
    }

    [RelayCommand(CanExecute = nameof(CanNavigateBack))]
    private void NavigateBack()
    {
        if (_navigationStack.Count == 0)
            return;

        CurrentPath = _navigationStack.Pop();
        CanNavigateBack = _navigationStack.Count > 0;
        RefreshVisibleItems();
    }

    [RelayCommand(CanExecute = nameof(CanNavigateInto))]
    private void NavigateInto(StorageItemViewModel? item)
    {
        if (item is null || !item.IsFolder)
            return;

        _navigationStack.Push(CurrentPath);
        CurrentPath = item.Item.Path;
        CanNavigateBack = true;
        RefreshVisibleItems();
    }

    private bool CanNavigateInto(StorageItemViewModel? item) =>
        item is not null && item.IsFolder && !IsScanning;

    [RelayCommand(CanExecute = nameof(HasSelectedItem))]
    private void OpenInExplorer(StorageItemViewModel? item)
    {
        if (item is null)
            return;

        try
        {
            _explorerService.OpenInExplorer(item.Item.Path, item.Item.ItemType == StorageItemType.File);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Falha ao abrir o Explorador");
            MessageBox.Show(ex.Message, "Storage Lens", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    [RelayCommand(CanExecute = nameof(HasSelectedItem))]
    private void CopyPath(StorageItemViewModel? item)
    {
        if (item is null)
            return;

        _explorerService.CopyToClipboard(item.Path);
    }

    private bool HasSelectedItem(StorageItemViewModel? item) => item is not null;

    [RelayCommand(CanExecute = nameof(CanDelete))]
    private async Task MoveToRecycleBinAsync() =>
        await DeleteItemsAsync(DeletionMode.RecycleBin);

    [RelayCommand(CanExecute = nameof(CanDelete))]
    private async Task DeletePermanentlyAsync() =>
        await DeleteItemsAsync(DeletionMode.Permanent);

    private bool CanDelete() => SelectedCount > 0 && !IsScanning;

    [RelayCommand]
    private void ClearFilters()
    {
        NameFilter = string.Empty;
        ExtensionFilter = string.Empty;
        MinimumSizeText = string.Empty;
        TypeFilter = ItemTypeFilter.All;
    }

    private async Task StartScanAsync(string folderPath)
    {
        _scanCancellation?.Cancel();
        _scanCancellation = new CancellationTokenSource();

        var normalizedRoot = PathHelper.Normalize(folderPath);

        IsScanning = true;
        HasResults = false;
        ShowScanSummary = false;
        IsScanProgressIndeterminate = true;
        ScanProgressValue = 0;
        ScanProgressText = "Iniciando análise...";
        _allItems.Clear();
        VisibleItems.Clear();
        _navigationStack.Clear();
        CanNavigateBack = false;
        _scanRootPath = normalizedRoot;
        CurrentPath = normalizedRoot;

        UpdateDriveInfo(folderPath);

        var progress = new Progress<ScanProgress>(report =>
        {
            try
            {
                ScanProgressText = report.IsComplete
                    ? "Análise concluída."
                    : $"Analisando: {report.CurrentPath} | Itens: {report.ItemsProcessed:N0} | Ignorados: {report.SkippedItems:N0}";

                if (report.LatestItem is not null && VisibleItems.Count < 500)
                    RefreshVisibleItemsIncremental(report.LatestItem);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Erro ao atualizar progresso da análise");
            }
        });

        try
        {
            var result = await _scanner.ScanAsync(folderPath, progress, _scanCancellation.Token);

            _allItems.Clear();
            _allItems.AddRange(result.Items);

            _scanRootPath = result.RootPath;
            _totalAnalyzedSize = result.TotalSize;
            CurrentPath = result.RootPath;

            RefreshVisibleItems();
            HasResults = _allItems.Count > 0;
            UpdateDriveInfo(folderPath);
            UpdateScanSummary(result);

            if (result.WasCancelled)
                ScanProgressText = $"Análise cancelada. {result.TotalItems:N0} itens processados.";
            else
                ScanProgressText = $"Análise concluída. {result.TotalItems:N0} itens, {ByteFormatter.Format(result.TotalSize)}.";
        }
        catch (OperationCanceledException)
        {
            ScanProgressText = "Análise cancelada.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro durante a análise");
            MessageBox.Show($"Erro durante a análise:\n{ex.Message}", "Storage Lens", MessageBoxButton.OK, MessageBoxImage.Error);
            ScanProgressText = "Falha na análise.";
        }
        finally
        {
            IsScanning = false;
            IsScanProgressIndeterminate = false;
            ScanProgressValue = 100;
            UpdateSelectionSummary();
            MoveToRecycleBinCommand.NotifyCanExecuteChanged();
            DeletePermanentlyCommand.NotifyCanExecuteChanged();
        }
    }

    private void RefreshVisibleItemsIncremental(StorageItem item)
    {
        if (!PathHelper.IsDirectChild(CurrentPath, item.Path))
            return;

        Application.Current.Dispatcher.Invoke(() =>
        {
            if (VisibleItems.Any(v => v.Item.Path.Equals(item.Path, StringComparison.OrdinalIgnoreCase)))
                return;

            var vm = new StorageItemViewModel(item, _totalAnalyzedSize);
            vm.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName == nameof(StorageItemViewModel.IsSelected))
                    UpdateSelectionSummary();
            };
            VisibleItems.Add(vm);
        });
    }

    private void RefreshVisibleItems()
    {
        _filter.NameFilter = NameFilter;
        _filter.ExtensionFilter = ExtensionFilter;
        _filter.TypeFilter = TypeFilter;
        _filter.MinimumSizeBytes = ParseMinimumSize();

        _sorter.SortField = SortField;
        _sorter.SortDescending = SortDescending;

        var children = _allItems
            .Where(i => PathHelper.IsDirectChild(CurrentPath, i.Path));

        var filtered = _filter.Apply(children);
        var sorted = _sorter.Apply(filtered).ToList();

        VisibleItems.Clear();
        foreach (var item in sorted)
        {
            var vm = new StorageItemViewModel(item, _totalAnalyzedSize);
            vm.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName == nameof(StorageItemViewModel.IsSelected))
                    UpdateSelectionSummary();
            };
            VisibleItems.Add(vm);
        }

        UpdateSelectionSummary();
    }

    private long? ParseMinimumSize()
    {
        if (string.IsNullOrWhiteSpace(MinimumSizeText))
            return null;

        if (long.TryParse(MinimumSizeText, out var bytes))
            return bytes;

        return null;
    }

    private void UpdateScanSummary(ScanResult result)
    {
        var driveInfo = _driveInfoService.GetDriveInfo(_scanRootPath);
        if (driveInfo is null)
        {
            ShowScanSummary = false;
            return;
        }

        ShowScanSummary = true;
        var analyzedBytes = result.TotalSize;
        var driveUsedBytes = driveInfo.UsedBytes;

        AnalyzedSpaceText = ByteFormatter.Format(analyzedBytes);
        InaccessibleItemsText = result.InaccessibleItems.ToString("N0");
        ReparsePointsText = result.ReparsePointsSkipped.ToString("N0");

        if (analyzedBytes > driveUsedBytes)
        {
            UnaccountedSpaceLabel = "Diferença de medição";
            UnaccountedSpaceText = ByteFormatter.Format(analyzedBytes - driveUsedBytes);
            UnaccountedSpaceTooltip =
                "Os arquivos analisados somam mais que o espaço utilizado no volume. " +
                "Isso pode ocorrer por hard links contados mais de uma vez, arquivos compactados ou esparsos, " +
                "ou diferenças entre tamanho lógico e espaço físico alocado.";
        }
        else
        {
            var unaccounted = DeletionResultBuilder.CalculateUnaccountedBytes(driveUsedBytes, analyzedBytes);
            UnaccountedSpaceLabel = "Não atribuído/protegido (aprox.)";
            UnaccountedSpaceText = $"aproximadamente {ByteFormatter.Format(unaccounted)}";
            UnaccountedSpaceTooltip =
                "Valor aproximado do espaço usado no volume que não foi atribuído aos arquivos analisados. " +
                "Pode incluir arquivos e pastas protegidas, System Volume Information, restauração do sistema/VSS, " +
                "metadados NTFS, pagefile.sys, hiberfil.sys, swapfile.sys e conteúdo de outros usuários sem permissão. " +
                "O scanner usa tamanho lógico (FileInfo.Length), que não equivale necessariamente ao espaço físico alocado.";
        }
    }

    private void UpdateDriveInfo(string path)
    {
        var info = _driveInfoService.GetDriveInfo(path);
        if (info is null)
        {
            DriveName = "—";
            TotalSpaceText = "—";
            UsedSpaceText = "—";
            FreeSpaceText = "—";
            UsedPercentageText = "—";
            DriveUsedPercentage = 0;
            return;
        }

        DriveName = info.VolumeLabel;
        TotalSpaceText = ByteFormatter.Format(info.TotalBytes);
        UsedSpaceText = ByteFormatter.Format(info.UsedBytes);
        FreeSpaceText = ByteFormatter.Format(info.FreeBytes);
        UsedPercentageText = ByteFormatter.FormatPercentage(info.UsedPercentage);
        DriveUsedPercentage = info.UsedPercentage;
    }

    private void UpdateSelectionSummary()
    {
        var selected = VisibleItems.Where(i => i.IsSelected).Select(i => i.Item).ToList();
        SelectedCount = selected.Count;

        if (SelectedCount == 0)
        {
            SelectionSummaryText = "Nenhum item selecionado";
            SelectedSpaceText = "0 B";
        }
        else
        {
            var bytes = SelectedSizeCalculator.Calculate(selected, _allItems);
            SelectionSummaryText = $"{SelectedCount:N0} item(ns) selecionado(s)";
            SelectedSpaceText = ByteFormatter.Format(bytes);
        }

        MoveToRecycleBinCommand.NotifyCanExecuteChanged();
        DeletePermanentlyCommand.NotifyCanExecuteChanged();
    }

    private async Task DeleteItemsAsync(DeletionMode mode)
    {
        var selected = VisibleItems
            .Where(i => i.IsSelected)
            .Where(i => !i.Item.Path.Equals(_scanRootPath, StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (selected.Count == 0)
            return;

        var paths = selected.Select(i => i.Path).ToList();
        var estimatedBytes = SelectedSizeCalculator.Calculate(selected.Select(i => i.Item), _allItems);

        var confirmation = new DeletionConfirmationViewModel(paths, estimatedBytes, mode == DeletionMode.Permanent);
        var dialog = new DeletionConfirmationWindow(confirmation)
        {
            Owner = Application.Current.MainWindow
        };

        if (dialog.ShowDialog() != true)
            return;

        try
        {
            var result = await _deletionService.DeleteAsync(
                selected.Select(i => i.Item.Path)
                    .Where(p => !p.Equals(_scanRootPath, StringComparison.OrdinalIgnoreCase)),
                mode);

            ScanTreeUpdater.ApplyDeletionResults(_allItems, result);

            foreach (var vm in selected)
                VisibleItems.Remove(vm);

            RefreshVisibleItems();
            _totalAnalyzedSize = _allItems.FirstOrDefault(i =>
                i.Path.Equals(_scanRootPath, StringComparison.OrdinalIgnoreCase))?.Size ?? _totalAnalyzedSize;

            foreach (var vm in VisibleItems)
                vm.UpdateTotalSize(_totalAnalyzedSize);

            if (!string.IsNullOrEmpty(_scanRootPath))
                UpdateDriveInfo(_scanRootPath);

            var message = $"Sucesso: {result.SuccessCount}\nFalhas: {result.FailureCount}\nIgnorados: {result.IgnoredCount}";
            if (result.FailureCount > 0)
            {
                var failures = string.Join("\n", result.ItemResults
                    .Where(r => !r.Success && !r.Ignored)
                    .Take(10)
                    .Select(r => $"• {r.Path}: {r.ErrorMessage}"));
                message += $"\n\nDetalhes:\n{failures}";
            }

            MessageBox.Show(message, "Resultado da exclusão", MessageBoxButton.OK,
                result.FailureCount > 0 ? MessageBoxImage.Warning : MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro durante a exclusão");
            MessageBox.Show($"Erro durante a exclusão:\n{ex.Message}", "Storage Lens", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            UpdateSelectionSummary();
        }
    }
}
