using System.Collections.ObjectModel;
using DisplayDock.Core.Contracts;
using DisplayDock.Core.Models;
using DisplayDock.Core.Services;

namespace DisplayDock.App.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private readonly IDisplayProbe _displayProbe;
    private readonly IProfileStore _profileStore;
    private readonly IHistoryStore _historyStore;
    private readonly ISettingsStore _settingsStore;
    private readonly IDisplayConfigurator _displayConfigurator;
    private NavigationItem _selectedNavigationItem;
    private bool _isBusy;
    private bool _hasError;
    private bool _isDarkTheme = true;
    private bool _confirmBeforeApply = true;
    private string _errorMessage = string.Empty;
    private string _statusTitle = "Проверяем рабочее место";
    private string _statusMessage = "Получаем список подключенных мониторов…";
    private string _lastScanLabel = "Сканирование еще не запускалось";
    private string _layoutLabel = "Схема рабочего места пока пуста";
    private string _profilesError = string.Empty;
    private string _historyError = string.Empty;
    private DisplaySnapshot? _currentSnapshot;
    private AppSettings _settings = new();

    public MainViewModel(
        IDisplayProbe displayProbe,
        IProfileStore profileStore,
        IHistoryStore historyStore,
        ISettingsStore settingsStore,
        IDisplayConfigurator displayConfigurator)
    {
        _displayProbe = displayProbe;
        _profileStore = profileStore;
        _historyStore = historyStore;
        _settingsStore = settingsStore;
        _displayConfigurator = displayConfigurator;

        NavigationItems = new ObservableCollection<NavigationItem>
        {
            new("Обзор", "⌂", "Обзор", "Текущая конфигурация"),
            new("Профили", "▦", "Профили", "Сохраненные рабочие места"),
            new("Устройства", "◫", "Устройства", "Мониторы и док-станции"),
            new("История", "↶", "История", "Применение и отмена"),
            new("Настройки", "⚙", "Настройки", "Поведение и оформление")
        };

        _selectedNavigationItem = NavigationItems[0];
        Monitors = new ObservableCollection<MonitorCardViewModel>();
        Devices = new ObservableCollection<DeviceRowViewModel>();
        Profiles = new ObservableCollection<ProfileSummary>();
        History = new ObservableCollection<ApplyHistoryEntry>();

        ScanCommand = new AsyncCommand(ScanAsync, () => !IsBusy);
        RefreshProfilesCommand = new AsyncCommand(LoadProfilesAsync);
        ToggleThemeCommand = new AsyncCommand(ToggleThemeAsync);
        SaveCurrentProfileCommand = new AsyncCommand(SaveCurrentProfileAsync, () => HasMonitors && !IsBusy);
        ApplyProfileCommand = new AsyncCommand<Guid>(ApplyProfileAsync, () => !IsBusy);
        DeleteProfileCommand = new AsyncCommand<Guid>(DeleteProfileAsync, () => !IsBusy);
        UndoLastApplyCommand = new AsyncCommand(UndoLastApplyAsync, () => CanUndo && !IsBusy);
        ToggleConfirmBeforeApplyCommand = new AsyncCommand(ToggleConfirmBeforeApplyAsync);
    }

    public event EventHandler<bool>? ThemeRequested;
    public event Func<Task<string?>>? ProfileNameRequested;
    public event Func<StoredProfile, ApplyPreview, Task<bool>>? ApplyConfirmationRequested;
    public event Func<Task>? FirstRunRequested;
    public event Func<StoredProfile, Task<bool>>? DeleteConfirmationRequested;

    public ObservableCollection<NavigationItem> NavigationItems { get; }
    public ObservableCollection<MonitorCardViewModel> Monitors { get; }
    public ObservableCollection<DeviceRowViewModel> Devices { get; }
    public ObservableCollection<ProfileSummary> Profiles { get; }
    public ObservableCollection<ApplyHistoryEntry> History { get; }

    public NavigationItem SelectedNavigationItem
    {
        get => _selectedNavigationItem;
        set
        {
            if (!SetProperty(ref _selectedNavigationItem, value))
            {
                return;
            }

            OnPropertyChanged(nameof(IsDashboardVisible));
            OnPropertyChanged(nameof(IsProfilesVisible));
            OnPropertyChanged(nameof(IsDevicesVisible));
            OnPropertyChanged(nameof(IsHistoryVisible));
            OnPropertyChanged(nameof(IsSettingsVisible));
            _ = PersistSettingsAsync();
        }
    }

    public bool IsDashboardVisible => SelectedNavigationItem.SectionKey == "Обзор";
    public bool IsProfilesVisible => SelectedNavigationItem.SectionKey == "Профили";
    public bool IsDevicesVisible => SelectedNavigationItem.SectionKey == "Устройства";
    public bool IsHistoryVisible => SelectedNavigationItem.SectionKey == "История";
    public bool IsSettingsVisible => SelectedNavigationItem.SectionKey == "Настройки";

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (!SetProperty(ref _isBusy, value))
            {
                return;
            }

            OnPropertyChanged(nameof(IsEmptyStateVisible));
            ScanCommand.NotifyCanExecuteChanged();
            SaveCurrentProfileCommand.NotifyCanExecuteChanged();
            ApplyProfileCommand.NotifyCanExecuteChanged();
            DeleteProfileCommand.NotifyCanExecuteChanged();
            UndoLastApplyCommand.NotifyCanExecuteChanged();
        }
    }

    public bool HasError
    {
        get => _hasError;
        private set
        {
            if (!SetProperty(ref _hasError, value))
            {
                return;
            }

            OnPropertyChanged(nameof(IsEmptyStateVisible));
        }
    }

    public bool IsDarkTheme
    {
        get => _isDarkTheme;
        private set
        {
            if (!SetProperty(ref _isDarkTheme, value))
            {
                return;
            }

            OnPropertyChanged(nameof(ThemeLabel));
        }
    }

    public bool ConfirmBeforeApply
    {
        get => _confirmBeforeApply;
        private set => SetProperty(ref _confirmBeforeApply, value);
    }

    public bool HasMonitors => Monitors.Count > 0;
    public bool IsEmptyStateVisible => !IsBusy && !HasError && !HasMonitors;
    public bool HasProfilesError => !string.IsNullOrWhiteSpace(ProfilesError);
    public bool HasHistoryError => !string.IsNullOrWhiteSpace(HistoryError);
    public bool HasHistory => History.Count > 0;
    public bool CanUndo => History.Any(entry => entry.Outcome == ApplyOutcome.Applied);
    public string ThemeLabel => IsDarkTheme ? "Включить светлую тему" : "Включить темную тему";
    public string ApplySafetyLabel => ConfirmBeforeApply ? "Подтверждение перед применением включено" : "Применение без дополнительного подтверждения";
    public string ErrorMessage { get => _errorMessage; private set => SetProperty(ref _errorMessage, value); }
    public string StatusTitle { get => _statusTitle; private set => SetProperty(ref _statusTitle, value); }
    public string StatusMessage { get => _statusMessage; private set => SetProperty(ref _statusMessage, value); }
    public string LastScanLabel { get => _lastScanLabel; private set => SetProperty(ref _lastScanLabel, value); }
    public string LayoutLabel { get => _layoutLabel; private set => SetProperty(ref _layoutLabel, value); }
    public string ProfilesError { get => _profilesError; private set => SetProperty(ref _profilesError, value); }
    public string HistoryError { get => _historyError; private set => SetProperty(ref _historyError, value); }

    public AsyncCommand ScanCommand { get; }
    public AsyncCommand RefreshProfilesCommand { get; }
    public AsyncCommand ToggleThemeCommand { get; }
    public AsyncCommand SaveCurrentProfileCommand { get; }
    public AsyncCommand<Guid> ApplyProfileCommand { get; }
    public AsyncCommand<Guid> DeleteProfileCommand { get; }
    public AsyncCommand UndoLastApplyCommand { get; }
    public AsyncCommand ToggleConfirmBeforeApplyCommand { get; }

    public async Task InitializeAsync()
    {
        try
        {
            _settings = await _settingsStore.LoadAsync().ConfigureAwait(true);
            IsDarkTheme = _settings.IsDarkTheme;
            ConfirmBeforeApply = _settings.ConfirmBeforeApply;
            var lastSection = NavigationItems.FirstOrDefault(item => item.SectionKey == _settings.LastSection);
            if (lastSection is not null)
            {
                _selectedNavigationItem = lastSection;
                OnPropertyChanged(nameof(SelectedNavigationItem));
                OnPropertyChanged(nameof(IsDashboardVisible));
                OnPropertyChanged(nameof(IsProfilesVisible));
                OnPropertyChanged(nameof(IsDevicesVisible));
                OnPropertyChanged(nameof(IsHistoryVisible));
                OnPropertyChanged(nameof(IsSettingsVisible));
            }

            ThemeRequested?.Invoke(this, IsDarkTheme);

            if (!_settings.HasCompletedOnboarding)
            {
                if (FirstRunRequested is not null)
                {
                    await FirstRunRequested.Invoke().ConfigureAwait(true);
                }

                _settings = _settings with { HasCompletedOnboarding = true };
                await PersistSettingsAsync().ConfigureAwait(true);
            }
        }
        catch (Exception exception)
        {
            ProfilesError = $"Настройки не загрузились: {exception.Message}";
            OnPropertyChanged(nameof(HasProfilesError));
        }

        await LoadHistoryAsync().ConfigureAwait(true);
        await ScanAsync().ConfigureAwait(true);
        await LoadProfilesAsync().ConfigureAwait(true);
    }

    private async Task ScanAsync()
    {
        IsBusy = true;
        HasError = false;
        ErrorMessage = string.Empty;
        StatusTitle = "Сканируем рабочее место";
        StatusMessage = "Читаем текущую конфигурацию Windows…";

        try
        {
            _currentSnapshot = await _displayProbe.ScanAsync().ConfigureAwait(true);
            Monitors.Clear();
            Devices.Clear();

            foreach (var (monitor, index) in _currentSnapshot.Monitors.Select((monitor, index) => (monitor, index)))
            {
                Monitors.Add(new MonitorCardViewModel(monitor, index + 1));
                Devices.Add(new DeviceRowViewModel(
                    "Монитор",
                    monitor.Name,
                    $"{monitor.Resolution} · {monitor.RefreshRateLabel}",
                    monitor.IsPrimary ? "Основной" : "Подключен",
                    "◫"));
            }

            LayoutLabel = DisplaySummaryService.BuildLayoutLabel(_currentSnapshot.Monitors);
            StatusTitle = DisplaySummaryService.BuildSummary(_currentSnapshot);
            StatusMessage = "Конфигурация прочитана. Изменения системы не выполнялись.";
            LastScanLabel = $"Обновлено {_currentSnapshot.ScannedAt.ToLocalTime():dd.MM.yyyy, HH:mm:ss}";
            OnPropertyChanged(nameof(HasMonitors));
            OnPropertyChanged(nameof(IsEmptyStateVisible));
            SaveCurrentProfileCommand.NotifyCanExecuteChanged();
        }
        catch (OperationCanceledException)
        {
            StatusTitle = "Сканирование отменено";
            StatusMessage = "Можно запустить проверку повторно.";
        }
        catch (Exception exception)
        {
            HasError = true;
            ErrorMessage = exception.Message;
            StatusTitle = "Не удалось прочитать конфигурацию";
            StatusMessage = "Проверьте доступ к системным данным и повторите попытку.";
            LastScanLabel = "Последняя попытка завершилась ошибкой";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task LoadProfilesAsync()
    {
        ProfilesError = string.Empty;
        OnPropertyChanged(nameof(HasProfilesError));

        try
        {
            var profiles = await _profileStore.LoadAsync().ConfigureAwait(true);
            Profiles.Clear();
            foreach (var profile in profiles)
            {
                Profiles.Add(profile);
            }
        }
        catch (Exception exception)
        {
            Profiles.Clear();
            ProfilesError = $"Профили недоступны: {exception.Message}";
            OnPropertyChanged(nameof(HasProfilesError));
        }
    }

    private async Task LoadHistoryAsync()
    {
        HistoryError = string.Empty;
        OnPropertyChanged(nameof(HasHistoryError));
        try
        {
            var history = await _historyStore.LoadAsync().ConfigureAwait(true);
            History.Clear();
            foreach (var entry in history.OrderByDescending(item => item.Timestamp))
            {
                History.Add(entry);
            }

            OnPropertyChanged(nameof(HasHistory));
            OnPropertyChanged(nameof(CanUndo));
            UndoLastApplyCommand.NotifyCanExecuteChanged();
        }
        catch (Exception exception)
        {
            History.Clear();
            HistoryError = $"История недоступна: {exception.Message}";
            OnPropertyChanged(nameof(HasHistoryError));
        }
    }

    private async Task SaveCurrentProfileAsync()
    {
        if (_currentSnapshot is null || !HasMonitors)
        {
            return;
        }

        var name = ProfileNameRequested is null
            ? $"Рабочее место {DateTime.Now:dd.MM HH:mm}"
            : await ProfileNameRequested.Invoke().ConfigureAwait(true);
        if (string.IsNullOrWhiteSpace(name))
        {
            return;
        }

        var now = DateTimeOffset.Now;
        var profile = new StoredProfile(
            Guid.NewGuid(),
            name.Trim(),
            "Рабочее место",
            "Совместим",
            DateTimeOffset.MinValue,
            now,
            now,
            ProfileMapper.FromSnapshot(_currentSnapshot));

        await _profileStore.SaveAsync(profile).ConfigureAwait(true);
        await LoadProfilesAsync().ConfigureAwait(true);
        StatusTitle = "Профиль сохранен";
        StatusMessage = $"Профиль «{profile.Name}» сохранен локально и готов к применению.";
    }

    private async Task ApplyProfileAsync(Guid profileId)
    {
        if (_currentSnapshot is null)
        {
            return;
        }

        var profile = await _profileStore.LoadDetailsAsync(profileId).ConfigureAwait(true);
        if (profile is null)
        {
            ProfilesError = "Профиль не найден.";
            OnPropertyChanged(nameof(HasProfilesError));
            return;
        }

        var preview = await _displayConfigurator.BuildPreviewAsync(profile, _currentSnapshot).ConfigureAwait(true);
        if (!preview.HasChanges)
        {
            StatusTitle = "Профиль уже активен";
            StatusMessage = "Текущая конфигурация совпадает с выбранным профилем.";
            return;
        }

        if (ConfirmBeforeApply && ApplyConfirmationRequested is not null)
        {
            var confirmed = await ApplyConfirmationRequested.Invoke(profile, preview).ConfigureAwait(true);
            if (!confirmed)
            {
                return;
            }
        }

        IsBusy = true;
        try
        {
            var result = await _displayConfigurator.ApplyAsync(profile, _currentSnapshot).ConfigureAwait(true);
            if (result.Success)
            {
                var verifiedSnapshot = await _displayProbe.ScanAsync().ConfigureAwait(true);
                if (!SnapshotMatchesProfile(verifiedSnapshot, profile))
                {
                    await _displayConfigurator.RestoreAsync(result.Before, verifiedSnapshot).ConfigureAwait(true);
                    result = result with
                    {
                        Success = false,
                        Message = "Windows вернула конфигурацию, которая не совпадает с профилем. Выполнено восстановление backup."
                    };
                }
            }
            var historyEntry = new ApplyHistoryEntry(
                Guid.NewGuid(),
                DateTimeOffset.Now,
                profile.Name,
                result.Success ? ApplyOutcome.Applied : ApplyOutcome.Failed,
                result.Message,
                result.Before,
                result.After,
                result.NativeResultCode);

            var history = (await _historyStore.LoadAsync().ConfigureAwait(true)).ToList();
            history.Insert(0, historyEntry);
            await _historyStore.SaveAsync(history).ConfigureAwait(true);
            await LoadHistoryAsync().ConfigureAwait(true);

            if (result.Success)
            {
                var updatedProfile = profile with
                {
                    Compatibility = "Совместим",
                    LastApplied = DateTimeOffset.Now,
                    UpdatedAt = DateTimeOffset.Now
                };
                await _profileStore.SaveAsync(updatedProfile).ConfigureAwait(true);
                _settings = _settings with { LastAppliedProfileId = profile.Id };
                await _settingsStore.SaveAsync(_settings).ConfigureAwait(true);
                StatusTitle = "Профиль применен";
                StatusMessage = result.Message;
            }
            else
            {
                StatusTitle = "Профиль не применен";
                StatusMessage = result.Message;
            }

            await ScanAsync().ConfigureAwait(true);
            await LoadProfilesAsync().ConfigureAwait(true);
        }
        catch (OperationCanceledException)
        {
            StatusTitle = "Применение отменено";
            StatusMessage = "Конфигурация Windows не изменена.";
        }
        catch (Exception exception)
        {
            HasError = true;
            ErrorMessage = exception.Message;
            StatusTitle = "Не удалось применить профиль";
            StatusMessage = "Предыдущая конфигурация сохранена в истории.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task DeleteProfileAsync(Guid profileId)
    {
        var profile = await _profileStore.LoadDetailsAsync(profileId).ConfigureAwait(true);
        if (profile is null)
        {
            return;
        }

        if (DeleteConfirmationRequested is not null
            && !await DeleteConfirmationRequested.Invoke(profile).ConfigureAwait(true))
        {
            return;
        }

        await _profileStore.DeleteAsync(profileId).ConfigureAwait(true);
        await LoadProfilesAsync().ConfigureAwait(true);
    }

    private async Task UndoLastApplyAsync()
    {
        if (_currentSnapshot is null)
        {
            return;
        }

        var entry = History.FirstOrDefault(item => item.Outcome == ApplyOutcome.Applied);
        if (entry is null)
        {
            return;
        }

        IsBusy = true;
        try
        {
            var result = await _displayConfigurator.RestoreAsync(entry.Before, _currentSnapshot).ConfigureAwait(true);
            var history = (await _historyStore.LoadAsync().ConfigureAwait(true)).ToList();
            var index = history.FindIndex(item => item.Id == entry.Id);
            var updated = entry with
            {
                Timestamp = DateTimeOffset.Now,
                Outcome = result.Success ? ApplyOutcome.Undone : ApplyOutcome.Failed,
                Message = result.Success ? "Последнее применение отменено." : result.Message,
                NativeResultCode = result.NativeResultCode
            };
            if (index >= 0)
            {
                history[index] = updated;
            }
            else
            {
                history.Insert(0, updated);
            }

            await _historyStore.SaveAsync(history).ConfigureAwait(true);
            await LoadHistoryAsync().ConfigureAwait(true);
            await ScanAsync().ConfigureAwait(true);
            StatusTitle = result.Success ? "Изменения отменены" : "Не удалось отменить изменения";
            StatusMessage = result.Message;
        }
        catch (Exception exception)
        {
            HistoryError = $"Undo не выполнен: {exception.Message}";
            OnPropertyChanged(nameof(HasHistoryError));
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ToggleThemeAsync()
    {
        IsDarkTheme = !IsDarkTheme;
        ThemeRequested?.Invoke(this, IsDarkTheme);
        _settings = _settings with { IsDarkTheme = IsDarkTheme };
        await PersistSettingsAsync().ConfigureAwait(true);
    }

    private async Task ToggleConfirmBeforeApplyAsync()
    {
        ConfirmBeforeApply = !ConfirmBeforeApply;
        OnPropertyChanged(nameof(ApplySafetyLabel));
        _settings = _settings with { ConfirmBeforeApply = ConfirmBeforeApply };
        await PersistSettingsAsync().ConfigureAwait(true);
    }

    private async Task PersistSettingsAsync()
    {
        try
        {
            _settings = _settings with
            {
                IsDarkTheme = IsDarkTheme,
                LastSection = SelectedNavigationItem.SectionKey,
                ConfirmBeforeApply = ConfirmBeforeApply
            };
            await _settingsStore.SaveAsync(_settings).ConfigureAwait(true);
        }
        catch (Exception exception)
        {
            ProfilesError = $"Настройки не сохранились: {exception.Message}";
            OnPropertyChanged(nameof(HasProfilesError));
        }
    }

    private static bool SnapshotMatchesProfile(DisplaySnapshot snapshot, StoredProfile profile)
    {
        var current = snapshot.Monitors.ToDictionary(monitor => monitor.DeviceName, StringComparer.OrdinalIgnoreCase);
        return profile.Displays.All(target =>
            current.TryGetValue(target.DeviceName, out var monitor)
            && monitor.Width == target.Width
            && monitor.Height == target.Height
            && monitor.PositionX == target.PositionX
            && monitor.PositionY == target.PositionY
            && monitor.Orientation == target.Orientation
            && (target.RefreshRate <= 0 || monitor.RefreshRate == target.RefreshRate));
    }
}
