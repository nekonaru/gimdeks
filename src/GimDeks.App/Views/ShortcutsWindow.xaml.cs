using System.Windows;
using GimDeks.App.Services;

namespace GimDeks.App.Views;

public sealed class ShortcutEntry(string key, string labelKey)
{
    public string Key { get; } = key;
    public string Label => Loc.Get(labelKey);
}

public partial class ShortcutsWindow : Window
{
    public ShortcutsWindow()
    {
        InitializeComponent();
        ItemsPanel.ItemsSource = new[]
        {
            new ShortcutEntry("Ctrl+1..9", "Ui_Shortcuts_Pages"),
            new ShortcutEntry("Ctrl+P", "Ui_Palette_Title"),
            new ShortcutEntry("Ctrl+M", "Ui_Mini_Title"),
            new ShortcutEntry("Ctrl+Shift+D", "Ui_Shortcuts_Detach"),
            new ShortcutEntry("Ctrl+F", "Ui_GameList_SearchHint"),
            new ShortcutEntry("Ctrl+N", "Ui_Button_Add"),
            new ShortcutEntry("Ctrl+E", "Ui_Import_Export"),
            new ShortcutEntry("Ctrl+T", "Ui_Theme_Toggle"),
            new ShortcutEntry("Ctrl+Z / Ctrl+Y", "Ui_Shortcuts_Undo"),
            new ShortcutEntry("Enter / Space", "Ui_Shortcuts_GridKeys"),
            new ShortcutEntry("F1", "Ui_Shortcuts_Title"),
        };
    }

    private void CloseButton_OnClick(object sender, RoutedEventArgs e) => Close();
}
