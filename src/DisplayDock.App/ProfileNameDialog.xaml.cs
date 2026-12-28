using System.Windows;

namespace DisplayDock.App;

public partial class ProfileNameDialog : Window
{
    public ProfileNameDialog()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            NameTextBox.Focus();
            NameTextBox.SelectAll();
        };
    }

    public string ProfileName => NameTextBox.Text.Trim();

    private void SaveClick(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(ProfileName))
        {
            NameTextBox.Focus();
            return;
        }

        DialogResult = true;
    }

    private void CancelClick(object sender, RoutedEventArgs e) => DialogResult = false;
}
