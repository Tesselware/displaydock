using System.Windows;
using System.Windows.Media;
using System.Globalization;
using DisplayDock.App.ViewModels;
using DisplayDock.Infrastructure;

namespace DisplayDock.App;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var viewModel = new MainViewModel(
            new WindowsDisplayProbe(),
            new JsonProfileStore(),
            new JsonHistoryStore(),
            new JsonSettingsStore(),
            new WindowsDisplayConfigurator());

        var window = new MainWindow
        {
            DataContext = viewModel
        };

        var qaScaleArgument = e.Args.FirstOrDefault(argument => argument.StartsWith("--qa-scale=", StringComparison.OrdinalIgnoreCase));
        if (qaScaleArgument is not null
            && double.TryParse(qaScaleArgument["--qa-scale=".Length..], NumberStyles.Float, CultureInfo.InvariantCulture, out var qaScale))
        {
            window.ApplyQaScale(qaScale);
        }

        MainWindow = window;
        viewModel.ThemeRequested += (_, isDark) => ApplyTheme(isDark);
        viewModel.ProfileNameRequested += () =>
        {
            var dialog = new ProfileNameDialog
            {
                Owner = window
            };
            return Task.FromResult(dialog.ShowDialog() == true ? dialog.ProfileName : null);
        };
        viewModel.ApplyConfirmationRequested += (profile, preview) =>
        {
            var dialog = new ApplyPreviewDialog(profile, preview)
            {
                Owner = window
            };
            return Task.FromResult(dialog.ShowDialog() == true);
        };
        viewModel.FirstRunRequested += () =>
        {
            var dialog = new OnboardingDialog
            {
                Owner = window
            };
            dialog.ShowDialog();
            return Task.CompletedTask;
        };
        viewModel.DeleteConfirmationRequested += profile =>
        {
            var result = MessageBox.Show(
                window,
                $"Удалить профиль «{profile.Name}»? Это действие уберет только локальную запись профиля.",
                "Удаление профиля",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);
            return Task.FromResult(result == MessageBoxResult.Yes);
        };
        window.Show();

        _ = viewModel.InitializeAsync();
    }

    public static void ApplyTheme(bool isDark)
    {
        var resources = Current.Resources;
        SetBrush(resources, "WindowBackgroundBrush", isDark ? "#10151D" : "#F5F7FB");
        SetBrush(resources, "SidebarBackgroundBrush", isDark ? "#151B24" : "#EEF2F7");
        SetBrush(resources, "SurfaceBrush", isDark ? "#1B2430" : "#FFFFFF");
        SetBrush(resources, "SurfaceAltBrush", isDark ? "#202B39" : "#F4F7FB");
        SetBrush(resources, "TextPrimaryBrush", isDark ? "#F2F6FB" : "#122033");
        SetBrush(resources, "TextSecondaryBrush", isDark ? "#A6B4C4" : "#64748B");
        SetBrush(resources, "TextMutedBrush", isDark ? "#7D8B9B" : "#8A98AB");
        SetBrush(resources, "BorderBrush", isDark ? "#2D3A4A" : "#DCE4EF");
        SetBrush(resources, "AccentBrush", isDark ? "#7AD7D1" : "#227C8C");
        SetBrush(resources, "AccentTextBrush", isDark ? "#102022" : "#FFFFFF");
        SetBrush(resources, "AccentSubtleBrush", isDark ? "#173A3E" : "#D9F0F1");
        SetBrush(resources, "NavigationSelectedBrush", isDark ? "#22434A" : "#D7ECEF");
        SetBrush(resources, "NavigationSelectedForegroundBrush", isDark ? "#C8F6F1" : "#123A41");
    }

    private static void SetBrush(ResourceDictionary resources, string key, string hex)
    {
        resources[key] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
    }
}
