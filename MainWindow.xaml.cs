using HotelDusk.Op3dEditor.Views;
using Microsoft.UI.Xaml;

namespace HotelDusk.Op3dEditor;

public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        ExtendsContentIntoTitleBar = false;
        WindowRegistry.Current = this;

        Closed += (_, __) =>
        {
            if (ReferenceEquals(WindowRegistry.Current, this))
                WindowRegistry.Current = null;
        };
    }
}
