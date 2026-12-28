using System.Windows;
using DisplayDock.Core.Models;

namespace DisplayDock.App;

public partial class ApplyPreviewDialog : Window
{
    public ApplyPreviewDialog(StoredProfile profile, ApplyPreview preview)
    {
        InitializeComponent();
        ProfileNameText.Text = profile.Name;
        CompatibilityText.Text = preview.HasRiskyChanges
            ? $"Внимание. {preview.CompatibilityMessage} Некоторые изменения могут погасить экран на короткое время."
            : preview.CompatibilityMessage;
        ChangesList.ItemsSource = preview.Changes;
    }

    private void ApplyClick(object sender, RoutedEventArgs e) => DialogResult = true;

    private void CancelClick(object sender, RoutedEventArgs e) => DialogResult = false;
}
