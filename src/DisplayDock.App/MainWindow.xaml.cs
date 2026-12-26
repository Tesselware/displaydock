using System.Windows;
using System.Windows.Media;

namespace DisplayDock.App;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    public void ApplyQaScale(double scale)
    {
        if (scale <= 0)
        {
            return;
        }

        RootLayout.LayoutTransform = new ScaleTransform(scale, scale);
    }
}
