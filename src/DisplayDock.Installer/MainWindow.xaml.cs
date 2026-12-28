using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using System.Windows;

namespace DisplayDock.Installer;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        InstallPathTextBox.Text = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Programs",
            "Tesselware",
            "DisplayDock");
    }

    private async void InstallClick(object sender, RoutedEventArgs e)
    {
        var target = InstallPathTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(target))
        {
            StatusText.Text = "Choose an installation folder.";
            return;
        }

        InstallButton.IsEnabled = false;
        InstallProgress.Visibility = Visibility.Visible;
        StatusText.Text = "Extracting DisplayDock…";

        try
        {
            await Task.Run(() => InstallPayload(target));
            StatusText.Text = $"Installed to {target}";
        }
        catch (Exception exception)
        {
            StatusText.Text = $"Installation failed. {exception.Message}";
            InstallButton.IsEnabled = true;
        }
        finally
        {
            InstallProgress.Visibility = Visibility.Collapsed;
        }
    }

    private static void InstallPayload(string target)
    {
        Directory.CreateDirectory(target);
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("DisplayDockPayload.zip")
            ?? throw new InvalidOperationException("Installer payload is missing.");
        using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
        var root = Path.GetFullPath(target);

        foreach (var entry in archive.Entries)
        {
            var destination = Path.GetFullPath(Path.Combine(root, entry.FullName));
            if (!destination.StartsWith(root, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException("Installer payload contains an unsafe path.");
            }

            if (string.IsNullOrEmpty(entry.Name))
            {
                Directory.CreateDirectory(destination);
                continue;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            entry.ExtractToFile(destination, overwrite: true);
        }

        var uninstallPath = Path.Combine(root, "uninstall.ps1");
        var escapedRoot = root.Replace("'", "''", StringComparison.Ordinal);
        var uninstall = new StringBuilder()
            .AppendLine("Start-Sleep -Seconds 1")
            .AppendLine($"Remove-Item -LiteralPath '{escapedRoot}' -Recurse -Force")
            .ToString();
        File.WriteAllText(uninstallPath, uninstall, new UTF8Encoding(false));
    }

    private void CloseClick(object sender, RoutedEventArgs e) => Close();
}
