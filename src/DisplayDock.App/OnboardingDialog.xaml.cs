using System.Windows;

namespace DisplayDock.App;

public partial class OnboardingDialog : Window
{
    public OnboardingDialog()
    {
        InitializeComponent();
    }

    private void StartClick(object sender, RoutedEventArgs e) => DialogResult = true;
}
