using System.ComponentModel;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;
using Museum.Data.Exceptions;
using Museum.Data.Managers;
using Museum.Data.Models;
using Museum.Infrastructure;

namespace Museum.ViewModels;

internal sealed class CatalogViewModel : INotifyPropertyChanged
{
    private readonly ExhibitManager _manager;
    private readonly HallManager _hallManager;
    private readonly MuseumStorage _storage;
    private readonly CatalogDialogs _dialogs;
    private readonly ILogger<CatalogViewModel> _logger;
    private IReadOnlyList<ExhibitRow> _allRows = [];
    private IReadOnlyList<ExhibitRow> _rows = [];
    private IReadOnlyList<ExhibitRow> _hallExhibits = [];
    private ExhibitRow? _selectedExhibit;
    private ExhibitDraft _form = new();
    private ExhibitKind _selectedKind;
    private ExhibitKindOption? _selectedFilter;
    private Hall? _selectedHall;
    private Hall? _browsedHall;
    private HallDraft? _hallForm;
    private Guid? _editingHallId;
    private string _search = "";
    private string _removalReason = "";
    private string _status = "Каталог готовий до роботи.";
    private bool _isError;
    private bool _busy;
    private bool _refreshingRows;

    public CatalogViewModel(ExhibitManager manager, HallManager hallManager, MuseumStorage storage, CatalogDialogs dialogs,
        ILogger<CatalogViewModel> logger)
    {
        _manager = manager;
        _hallManager = hallManager;
        _storage = storage;
        _dialogs = dialogs;
        _logger = logger;
        _selectedFilter = FilterOptions[0];

        SaveCommand = new(() => RunAsync("Збереження експоната", SaveAsync), () => !_busy);
        ClearCommand = new(() => RunAsync("Очищення форми", ClearAsync), () => !_busy);
        DeleteCommand = new(() => RunAsync("Видалення експоната", DeleteAsync), () => !_busy && SelectedExhibit is not null);
        PlaceCommand = new(() => RunAsync("Розміщення в залі", PlaceAsync),
            () => !_busy && SelectedExhibit is not null && SelectedHall is not null);
        RemoveFromDisplayCommand = new(() => RunAsync("Зняття з показу", RemoveFromDisplayAsync),
            () => !_busy && SelectedExhibit?.Exhibit.IsOnDisplay == true);
        LogCommand = new(() => RunAsync("Відкриття журналу", OpenLogAsync), () => !_busy);
        NewHallCommand = new(() => OpenHallFormAsync(null), () => !_busy && !IsEditingHall);
        EditHallCommand = new(() => OpenHallFormAsync(BrowsedHall), () => !_busy && !IsEditingHall && BrowsedHall is not null);
        DeleteHallCommand = new(() => RunAsync("Видалення зали", DeleteHallAsync), () => !_busy && !IsEditingHall && BrowsedHall is not null);
        SaveHallCommand = new(() => RunAsync("Збереження зали", SaveHallAsync), () => !_busy && IsEditingHall);
        CancelHallCommand = new(CancelHallEditAsync, () => !_busy && IsEditingHall);
    }

    public IReadOnlyList<ExhibitKindOption> Kinds { get; } =
    [
        new(ExhibitKind.Painting, "Картина"),
        new(ExhibitKind.Sculpture, "Скульптура"),
        new(ExhibitKind.Artifact, "Артефакт")
    ];

    public IReadOnlyList<ExhibitKindOption> FilterOptions { get; } =
    [
        new(null, "Усі типи"),
        new(ExhibitKind.Painting, "Картини"),
        new(ExhibitKind.Sculpture, "Скульптури"),
        new(ExhibitKind.Artifact, "Артефакти")
    ];

    public IReadOnlyList<Hall> Halls { get; private set; } = [];
    public int TotalCount => _allRows.Count;
    public int OnDisplayCount => _allRows.Count(row => row.Exhibit.IsOnDisplay);
    public int HallCount => Halls.Count;
    public string StorageLabel => $"Сховище · {_storage.Format}";
    public string VisibleCount => $"Показано {Rows.Count} із {TotalCount}";
    public string FormTitle => SelectedExhibit is null ? "Новий експонат" : $"Експонат №{SelectedExhibit.Id}";
    public string SaveLabel => SelectedExhibit is null ? "Додати експонат" : "Зберегти зміни";
    public string SelectedInsurance => SelectedExhibit is null ? "Оберіть експонат" : $"Страхова оцінка · {SelectedExhibit.Exhibit.CalculateInsuranceValue():N0} $";
    public bool IsReady => !_busy;
    public CatalogCommand SaveCommand { get; }
    public CatalogCommand ClearCommand { get; }
    public CatalogCommand DeleteCommand { get; }
    public CatalogCommand PlaceCommand { get; }
    public CatalogCommand RemoveFromDisplayCommand { get; }
    public CatalogCommand LogCommand { get; }
    public CatalogCommand NewHallCommand { get; }
    public CatalogCommand EditHallCommand { get; }
    public CatalogCommand DeleteHallCommand { get; }
    public CatalogCommand SaveHallCommand { get; }
    public CatalogCommand CancelHallCommand { get; }
    public bool IsEditingHall => HallForm is not null;
    public string HallFormTitle => _editingHallId is null ? "Нова зала" : "Редагування зали";
    public string HallSaveLabel => _editingHallId is null ? "Додати залу" : "Зберегти зміни";

    public IReadOnlyList<ExhibitRow> Rows
    {
        get => _rows;
        private set
        {
            if (Set(ref _rows, value))
                Notify(nameof(VisibleCount));
        }
    }

    public Hall? BrowsedHall
    {
        get => _browsedHall;
        set
        {
            if (Set(ref _browsedHall, value))
            {
                RefreshHallExhibits();
                EditHallCommand.Refresh();
                DeleteHallCommand.Refresh();
            }
        }
    }

    public HallDraft? HallForm
    {
        get => _hallForm;
        private set
        {
            if (!Set(ref _hallForm, value))
                return;

            Notify(nameof(IsEditingHall));
            Notify(nameof(HallFormTitle));
            Notify(nameof(HallSaveLabel));
            RefreshCommands();
        }
    }

    public IReadOnlyList<ExhibitRow> HallExhibits
    {
        get => _hallExhibits;
        private set => Set(ref _hallExhibits, value);
    }

    public ExhibitDraft Form
    {
        get => _form;
        private set => Set(ref _form, value);
    }

    public ExhibitKind SelectedKind
    {
        get => _selectedKind;
        set => Set(ref _selectedKind, value);
    }

    public ExhibitRow? SelectedExhibit
    {
        get => _selectedExhibit;
        set
        {
            if (_refreshingRows || !Set(ref _selectedExhibit, value))
                return;

            Form = value is null ? new ExhibitDraft() : ExhibitDraft.FromExhibit(value.Exhibit);
            SelectedKind = value?.Kind ?? ExhibitKind.Painting;
            RemovalReason = "";
            if (value is not null && ResolveHall(value.Exhibit) is Hall currentHall)
                SelectedHall = currentHall;

            Notify(nameof(FormTitle));
            Notify(nameof(SaveLabel));
            Notify(nameof(SelectedInsurance));
            RefreshCommands();
        }
    }

    public ExhibitKindOption? SelectedFilter
    {
        get => _selectedFilter;
        set
        {
            if (Set(ref _selectedFilter, value))
                ApplyFilter();
        }
    }

    public string Search
    {
        get => _search;
        set
        {
            if (Set(ref _search, value))
                ApplyFilter();
        }
    }

    public Hall? SelectedHall
    {
        get => _selectedHall;
        set
        {
            if (Set(ref _selectedHall, value))
            {
                Notify(nameof(HallConditions));
                RefreshCommands();
            }
        }
    }

    public string HallConditions => SelectedHall is Hall hall
        ? $"{hall.LightLux} лк  ·  {hall.Humidity}% вологості  ·  {hall.MaxWeightKg:G} кг  ·  {(hall.HasGlassCase ? "є вітрина" : "без вітрини")}"
        : "";

    public string RemovalReason
    {
        get => _removalReason;
        set => Set(ref _removalReason, value);
    }

    public string Status
    {
        get => _status;
        private set => Set(ref _status, value);
    }

    public bool IsError
    {
        get => _isError;
        private set => Set(ref _isError, value);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public async Task InitializeAsync()
    {
        await ReloadHallsAsync();
        await ReloadAsync();
        _logger.LogInformation("Відкрито каталог. Сховище {Storage}, записів {Count}.", _storage.Format, TotalCount);
    }

    private async Task ReloadAsync(int? selectId = null)
    {
        _allRows = (await _manager.GetAllAsync()).OrderBy(item => item.Id).Select(item => new ExhibitRow(item, ResolveHall)).ToList();
        Notify(nameof(TotalCount));
        Notify(nameof(OnDisplayCount));
        RefreshHallExhibits();
        ApplyFilter(selectId);
    }

    private void RefreshHallExhibits()
    {
        Guid? hallId = BrowsedHall?.Id;
        HallExhibits = hallId is null
            ? []
            : _allRows.Where(row => row.Exhibit.IsOnDisplay && ResolveHall(row.Exhibit)?.Id == hallId).ToList();
    }

    private Hall? ResolveHall(Exhibit exhibit) => _hallManager.Resolve(exhibit, Halls);

    private async Task ReloadHallsAsync(Guid? browsedHallId = null, Guid? placementHallId = null)
    {
        Halls = (await _hallManager.GetAllAsync()).ToList();
        Notify(nameof(Halls));
        Notify(nameof(HallCount));
        Hall? browsed = Halls.FirstOrDefault(hall => hall.Id == browsedHallId) ?? Halls.FirstOrDefault();
        SelectedHall = Halls.FirstOrDefault(hall => hall.Id == placementHallId) ?? browsed;
        BrowsedHall = browsed;
    }

    private void ApplyFilter(int? selectId = null)
    {
        int? id = selectId ?? SelectedExhibit?.Id;
        string query = Search.Trim();
        ExhibitKind? kind = SelectedFilter?.Kind;
        _refreshingRows = true;
        try
        {
            Rows = _allRows.Where(row => (kind is null || row.Kind == kind) &&
                (query.Length == 0 || row.Name.Contains(query, StringComparison.CurrentCultureIgnoreCase) ||
                    row.Id.ToString() == query)).ToList();
        }
        finally
        {
            _refreshingRows = false;
        }

        SelectedExhibit = Rows.FirstOrDefault(row => row.Id == id);
        Notify(nameof(SelectedExhibit));
    }

    private async Task SaveAsync()
    {
        int? id = SelectedExhibit?.Id;
        Exhibit saved = await _manager.SaveAsync(Form, SelectedKind, id);
        await ReloadAsync(saved.Id);
        ReportSuccess(id is null ? "Додано до каталогу." : "Зміни збережено.", saved.Id);
    }

    private Task ClearAsync()
    {
        SelectedExhibit = null;
        Form = new ExhibitDraft();
        SelectedKind = ExhibitKind.Painting;
        RemovalReason = "";
        IsError = false;
        Status = "Форму очищено. Можна додати новий експонат.";
        return Task.CompletedTask;
    }

    private async Task DeleteAsync()
    {
        ExhibitRow row = SelectedExhibit!;
        if (!_dialogs.ConfirmExhibitRemoval(row.Name))
            return;

        if (!await _manager.RemoveAsync(row.Id))
            throw new ExhibitValidationException("Експонат уже відсутній у каталозі.");

        await ReloadAsync();
        ReportSuccess("Експонат видалено.", row.Id);
    }

    private async Task PlaceAsync()
    {
        int id = SelectedExhibit!.Id;
        Hall hall = SelectedHall!;
        DisplayCheck check = await _manager.PlaceInHallAsync(id, hall);
        if (!check.CanDisplay)
            throw new ExhibitValidationException($"Розміщення неможливе: {check.Reason}.");

        await ReloadAsync(id);
        ReportSuccess($"Розміщено в залі «{hall.Name}».", id);
    }

    private async Task RemoveFromDisplayAsync()
    {
        int id = SelectedExhibit!.Id;
        await _manager.RemoveFromHallAsync(id, RemovalReason);
        await ReloadAsync(id);
        ReportSuccess("Експонат повернуто до фондів.", id);
    }

    private Task OpenHallFormAsync(Hall? hall)
    {
        _editingHallId = hall?.Id;
        HallForm = hall is null ? new HallDraft() : HallDraft.FromHall(hall);
        IsError = false;
        Status = "Укажіть назву й умови експонування.";
        return Task.CompletedTask;
    }

    private Task CancelHallEditAsync()
    {
        HallForm = null;
        IsError = false;
        Status = "Редагування зали скасовано.";
        return Task.CompletedTask;
    }

    private async Task SaveHallAsync()
    {
        Guid? placementHallId = SelectedHall?.Id;
        bool adding = _editingHallId is null;
        Hall saved = await _hallManager.SaveAsync(HallForm!, _editingHallId);
        HallForm = null;
        await ReloadHallsAsync(saved.Id, placementHallId);
        ApplyFilter();
        IsError = false;
        Status = adding ? $"Залу «{saved.Name}» додано." : $"Зміни в залі «{saved.Name}» збережено.";
        _logger.LogInformation("Зала {HallId}. {Result}", saved.Id, Status);
    }

    private async Task DeleteHallAsync()
    {
        Hall hall = BrowsedHall!;
        Guid? placementHallId = SelectedHall?.Id;
        if (!_dialogs.ConfirmHallRemoval(hall.Name))
            return;

        if (!await _hallManager.RemoveAsync(hall.Id))
            throw new HallValidationException("Зала вже відсутня в каталозі.");

        await ReloadHallsAsync(placementHallId: placementHallId);
        IsError = false;
        Status = $"Залу «{hall.Name}» видалено.";
        _logger.LogInformation("Залу {HallId} «{HallName}» видалено.", hall.Id, hall.Name);
    }

    private Task OpenLogAsync()
    {
        _dialogs.OpenLog();
        IsError = false;
        Status = "Журнал відкрито.";
        _logger.LogInformation("Користувач відкрив журнал.");
        return Task.CompletedTask;
    }

    private async Task RunAsync(string operation, Func<Task> action)
    {
        _busy = true;
        Notify(nameof(IsReady));
        RefreshCommands();
        try
        {
            await action();
        }
        catch (Exception ex) when (ex is ExhibitValidationException or HallValidationException)
        {
            IsError = true;
            Status = ex.Message;
            _logger.LogWarning("{Operation}: {Reason}", operation, ex.Message);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException
            or System.ComponentModel.Win32Exception)
        {
            IsError = true;
            Status = $"{operation}: {ex.Message}";
            _logger.LogError(ex, "Помилка операції {Operation}.", operation);
        }
        finally
        {
            _busy = false;
            Notify(nameof(IsReady));
            RefreshCommands();
        }
    }

    private void ReportSuccess(string message, int id)
    {
        IsError = false;
        Status = message;
        _logger.LogInformation("Експонат №{ExhibitId}. {Result}", id, message);
    }

    private void RefreshCommands()
    {
        SaveCommand.Refresh();
        ClearCommand.Refresh();
        DeleteCommand.Refresh();
        PlaceCommand.Refresh();
        RemoveFromDisplayCommand.Refresh();
        LogCommand.Refresh();
        NewHallCommand.Refresh();
        EditHallCommand.Refresh();
        DeleteHallCommand.Refresh();
        SaveHallCommand.Refresh();
        CancelHallCommand.Refresh();
    }

    private void Notify([CallerMemberName] string? property = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));

    private bool Set<T>(ref T field, T value, [CallerMemberName] string? property = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return false;

        field = value;
        Notify(property);
        return true;
    }
}
