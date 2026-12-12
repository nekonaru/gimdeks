using System.Windows.Controls;
using GimDeks.App.ViewModels;

namespace GimDeks.App.Views;

public partial class SettingsPage : UserControl
{
    public SettingsPage()
    {
        InitializeComponent();
    }

    private void TagColor_OnChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is ComboBox combo && combo.DataContext is TagManagerRow row
            && DataContext is SettingsViewModel vm && combo.SelectedItem is string color)
        {
            row.Color = color;
            _ = vm.SetTagColorAsync(row);
        }
    }
}
