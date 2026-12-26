using System.Collections.ObjectModel;
using DisplayDock.Core.Contracts;
using DisplayDock.Core.Models;
using DisplayDock.Core.Services;

namespace DisplayDock.App.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private readonly IDisplayProbe _displayProbe;
    private readonly IProfileStore _profileStore;
    private readonly ISettingsStore _settingsStore;
    private NavigationItem _selectedNavigationItem;
    private bool _isBusy;
    private bool _hasError;
    private bool _isDarkTheme = true;
    private string _errorMessage = string.Empty;
    private string _statusTitle = "Проверяем рабочее место";
    private string _statusMessage = "Получаем список подключенных мониторов…";
    private string _lastScanLabel = "Сканирование еще не запускалось";
    private string _layoutLabel = "Схема рабочего места пока пуста";
    private string _profilesError = string.Empty;
    private DisplaySnapshot? _currentSnapshot;

    public MainViewModel(IDisplayProbe displayProbe, IProfileStore profileStore, ISettingsStore settingsStore)
    {
        _displayProbe = displayProbe;
        _profileStore = profileStore;
        _settingsStore = settingsStore;

        NavigationItems = new ObservableCollection<NavigationItem>
        {
            new("Обзор", "⌂", "Обзор", "Текущая конфигурация"),
            new("Профили", "▦", "Профили", "Сохраненные рабочие места"),
            new("Устройства", "◫", "Устройства", "Мониторы и док-станции"),
            new("Настройки", "⚙", "Настройки", "Поведение и оформление")
        };

        _selectedNavigationItem = NavigationItems[0];
        Monitors = new ObservableCollection<MonitorCardViewModel>();
        Devices = new ObservableCollection<DeviceRowViewModel>();
        Profiles = new ObservableCollection<ProfileSummary>();

        ScanCommand = new AsyncCommand(ScanAsync, () => !IsBusy);
        RefreshProfilesCommand = new AsyncCommand(LoadProfilesAsync);
        ToggleThemeCommand = new AsyncCommand(ToggleThemeAsync);
    }

    public event EventHandler<bool>? ThemeRequested;

    public ObservableCollection<NavigationItem> NavigationItems { get; }
    public ObservableCollection<MonitorCardViewModel> Monitors { get; }
    public ObservableCollection<DeviceRowViewModel> Devices { get; }
    public ObservableCollection<ProfileSummary> Profiles { get; }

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
            OnPropertyChanged(nameof(IsSettingsVisible));
        }
    }

    public bool IsDashboardVisible => SelectedNavigationItem.SectionKey == "Обзор";
    public bool IsProfilesVisible => SelectedNavigationItem.SectionKey == "Профили";
    public bool IsDevicesVisible => SelectedNavigationItem.SectionKey == "Устройства";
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

    public bool HasMonitors => Monitors.Count > 0;
    public bool IsEmptyStateVisible => !IsBusy && !HasError && !HasMonitors;
    public string ThemeLabel => IsDarkTheme ? "Включить светлую тему" : "Включить темную тему";
    public string ErrorMessage { get => _errorMessage; private set => SetProperty(ref _errorMessage, value); }
    public string StatusTitle { get => _statusTitle; private set => SetProperty(ref _statusTitle, value); }
    public string StatusMessage { get => _statusMessage; private set => SetProperty(ref _statusMessage, value); }
    public string LastScanLabel { get => _lastScanLabel; private set => SetProperty(ref _lastScanLabel, value); }
    public string LayoutLabel { get => _layoutLabel; private set => SetProperty(ref _layoutLabel, value); }
    public string ProfilesError { get => _profilesError; private set => SetProperty(ref _profilesError, value); }
    public bool HasProfilesError => !string.IsNullOrWhiteSpace(ProfilesError);

    public AsyncCommand ScanCommand { get; }
    public AsyncCommand RefreshProfilesCommand { get; }
    public AsyncCommand ToggleThemeCommand { get; }

    public async Task InitializeAsync()
    {
        try
        {
            var settings = await _settingsStore.LoadAsync().ConfigureAwait(true);
            IsDarkTheme = settings.IsDarkTheme;
            var lastSection = NavigationItems.FirstOrDefault(item => item.SectionKey == settings.LastSection);
            if (lastSection is not null)
            {
                SelectedNavigationItem = lastSection;
            }

            ThemeRequested?.Invoke(this, IsDarkTheme);
        }
        catch (Exception exception)
        {
            ProfilesError = $"Настройки не загрузились: {exception.Message}";
            OnPropertyChanged(nameof(HasProfilesError));
        }

        await LoadProfilesAsync().ConfigureAwait(true);
        await ScanAsync().ConfigureAwait(true);
    }

    private async Task ScanAsync()
    {
        IsBusy = true;
        HasError = false;
        ErrorMessage = string.Empty;
        StatusTitle = "Сканируем рабочее место";
        StatusMessage = "Читаем текущую конфигурацию Windows в режиме только для чтения…";

        try
        {
            _currentSnapshot = await _displayProbe.ScanAsync().ConfigureAwait(true);
            Monitors.Clear();
            Devices.Clear();

            foreach (var (monitor, index) in _currentSnapshot.Monitors.Select((monitor, index) => (monitor, index)))
            {
                var card = new MonitorCardViewModel(monitor, index + 1);
                Monitors.Add(card);
                Devices.Add(new DeviceRowViewModel(
                    "Монитор",
                    monitor.Name,
                    $"{monitor.Resolution} · {monitor.ConnectionType}",
                    monitor.IsPrimary ? "Основной" : "Подключен",
                    "◫"));
            }

            LayoutLabel = DisplaySummaryService.BuildLayoutLabel(_currentSnapshot.Monitors);
            StatusTitle = DisplaySummaryService.BuildSummary(_currentSnapshot);
            StatusMessage = "Конфигурация прочитана безопасно. Изменения системы не выполнялись.";
            LastScanLabel = $"Обновлено {_currentSnapshot.ScannedAt.ToLocalTime():dd.MM.yyyy, HH:mm:ss}";
            OnPropertyChanged(nameof(HasMonitors));
            OnPropertyChanged(nameof(IsEmptyStateVisible));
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

    private async Task ToggleThemeAsync()
    {
        IsDarkTheme = !IsDarkTheme;
        ThemeRequested?.Invoke(this, IsDarkTheme);

        try
        {
            await _settingsStore.SaveAsync(new AppSettings(IsDarkTheme, SelectedNavigationItem.SectionKey))
                .ConfigureAwait(true);
        }
        catch (Exception exception)
        {
            ProfilesError = $"Тему применили, но сохранить ее не удалось: {exception.Message}";
            OnPropertyChanged(nameof(HasProfilesError));
        }
    }
}
