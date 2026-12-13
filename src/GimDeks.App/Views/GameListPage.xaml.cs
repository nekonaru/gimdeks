using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using GimDeks.App.Services;
using GimDeks.App.ViewModels;

namespace GimDeks.App.Views;

public partial class GameListPage : UserControl
{
    private bool _syncingSelection;
    private string? _editOldName;
    private string? _editOldVersion;
    private GameRow? _editingRow;
    private double _inlineOldSize;
    private int _inlineOldPriority;

    public GameListPage()
    {
        InitializeComponent();
        FocusService.SearchRequested += OnSearchRequested;
        Unloaded += OnUnloaded;
        Loaded += OnLoaded;
        DataContextChanged += OnDataContextChanged;
    }

    private void OnLoaded(object sender, RoutedEventArgs e) =>
        Dispatcher.BeginInvoke(new Action(OnRowsReloaded));

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.OldValue is GameListViewModel oldVm)
        {
            oldVm.RowsReloaded -= OnRowsReloaded;
        }

        if (e.NewValue is GameListViewModel vm)
        {
            vm.RowsReloaded -= OnRowsReloaded;
            vm.RowsReloaded += OnRowsReloaded;
            Dispatcher.BeginInvoke(new Action(OnRowsReloaded));
        }
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        FocusService.SearchRequested -= OnSearchRequested;
        if (DataContext is GameListViewModel vm)
        {
            vm.RowsReloaded -= OnRowsReloaded;
        }
    }

    private void GamesGrid_OnKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (DataContext is not GameListViewModel vm)
        {
            return;
        }
        if (e.Key == System.Windows.Input.Key.Enter && GamesGrid.SelectedItem is GameRow row)
        {
            vm.OpenGameCommand.Execute(row);
            e.Handled = true;
        }
        else if (e.Key == System.Windows.Input.Key.Space && GamesGrid.SelectedItem is GameRow selected)
        {
            if (GamesGrid.SelectedItems.Contains(selected))
            {
                GamesGrid.SelectedItems.Remove(selected);
            }
            else
            {
                GamesGrid.SelectedItems.Add(selected);
            }
            e.Handled = true;
        }
    }

    private void SizeTextBox_OnGotFocus(object sender, RoutedEventArgs e)
    {
        if (sender is TextBox box && box.DataContext is GameRow row)
        {
            _inlineOldSize = row.Game.UkuranGb;
        }
    }

    private void SizeTextBox_OnLostFocus(object sender, RoutedEventArgs e)
    {
        if (sender is TextBox box && box.DataContext is GameRow row && DataContext is GameListViewModel vm)
        {
            var value = GimDeks.Core.Rules.NumberParser.ParseGb(box.Text);
            if (value is { } size && size >= 0)
            {
                _ = vm.SaveInlineSizeAsync(row, size, _inlineOldSize);
            }
            else
            {
                box.Text = row.Game.UkuranGb.ToString("N1", Services.AppCulture.Current);
            }
        }
    }

    private void RatingCombo_OnChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is ComboBox combo && combo.DataContext is GameRow row
            && DataContext is GameListViewModel vm && combo.SelectedItem is int rating)
        {
            var oldRating = e.RemovedItems.Count > 0 && e.RemovedItems[0] is int removed ? removed : row.Game.Rating;
            _ = vm.SaveInlineRatingAsync(row, rating, oldRating);
        }
    }

    private void PriorityTextBox_OnGotFocus(object sender, RoutedEventArgs e)
    {
        if (sender is TextBox box && box.DataContext is GameRow row)
        {
            _inlineOldPriority = row.Game.Prioritas;
        }
    }

    private void PriorityTextBox_OnLostFocus(object sender, RoutedEventArgs e)
    {
        if (sender is not TextBox box || box.DataContext is not GameRow row || DataContext is not GameListViewModel vm)
        {
            return;
        }
        if (int.TryParse(box.Text, out var priority) && priority >= 0)
        {
            _ = vm.SaveInlinePriorityAsync(row, priority, _inlineOldPriority);
        }
        else
        {
            box.Text = row.Game.Prioritas.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
    }

    private void FavoriteCheckBox_OnChanged(object sender, RoutedEventArgs e)
    {
        if (sender is CheckBox { DataContext: GameRow row } && DataContext is GameListViewModel vm)
        {
            _ = vm.SaveFavoritAsync(row);
        }
    }

    private void OnRowsReloaded()
    {
        if (DataContext is not GameListViewModel vm || GamesGrid is null)
        {
            return;
        }

        _syncingSelection = true;
        try
        {
            GamesGrid.SelectedItems.Clear();
            foreach (var row in vm.SelectedRows)
            {
                GamesGrid.SelectedItems.Add(row);
            }

            if (vm.SelectedRows.Count > 0)
            {
                GamesGrid.ScrollIntoView(vm.SelectedRows[0], null);
            }
        }
        finally
        {
            _syncingSelection = false;
        }
    }

    private void OnSearchRequested()
    {
        if (SearchBox is null)
        {
            return;
        }

        Dispatcher.Invoke(() =>
        {
            SearchBox.Focus();
            if (SearchBox.Template.FindName("PART_EditableTextBox", SearchBox) is TextBox editable)
            {
                editable.SelectAll();
            }
        });
    }

    public void DataGrid_OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_syncingSelection)
        {
            return;
        }

        if (DataContext is not GameListViewModel viewModel || sender is not DataGrid grid)
        {
            return;
        }

        viewModel.SelectedRows.Clear();
        foreach (var item in grid.SelectedItems.OfType<GameRow>())
        {
            viewModel.SelectedRows.Add(item);
        }
    }

    private void DataGrid_OnPreviewDragOver(object sender, DragEventArgs e)
    {
        e.Effects = GetDroppedImage(e) is not null ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private async void DataGrid_OnDrop(object sender, DragEventArgs e)
    {
        if (FindRowFrom(e) is not { Item: GameRow row })
        {
            return;
        }

        var image = GetDroppedImage(e);
        if (image is null || DataContext is not GameListViewModel viewModel)
        {
            return;
        }

        try
        {
            new Services.CoverFileService().SaveCover(row.Game.Id, image);
            Views.GameIdToCoverConverter.Invalidate(row.Game.Id);
            viewModel.StatusText = Services.Loc.Format("Ui_Cover_DroppedSave", row.Game.Nama);
            await viewModel.RefreshAsync();
        }
        catch (Exception exception)
        {
            viewModel.StatusText = Services.Loc.Format("Ui_Cover_DroppedFailed", exception.Message);
        }
    }

    private static DataGridRow? FindRowFrom(DragEventArgs e)
    {
        var element = e.OriginalSource as DependencyObject;
        while (element is not null && element is not DataGridRow)
        {
            element = SafeParent(element);
        }

        return element as DataGridRow;
    }

    private static string? GetDroppedImage(DragEventArgs e)
    {
        if (!e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            return null;
        }

        if (e.Data.GetData(DataFormats.FileDrop) is not string[] files)
        {
            return null;
        }

        return files.FirstOrDefault(Services.CoverFileService.IsCoverImage);
    }


    public void GamesGrid_OnPreparingCellForEdit(object sender, DataGridPreparingCellForEditEventArgs e)
    {
        if (e.Row.Item is GameRow row)
        {
            _editingRow = row;
            _editOldName = row.Game.Nama;
            _editOldVersion = row.Game.Versi;
        }
    }

    public async void GamesGrid_OnCellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
    {
        if (e.Row.Item is not GameRow row || DataContext is not GameListViewModel vm)
        {
            return;
        }
        var box = FindTextBox(e.EditingElement);
        if (box is null)
        {
            return;
        }
        try
        {
        if (e.Column == NameColumn)
        {
            var value = box.Text.Trim();
            if (value.Length == 0)
            {
                e.Cancel = true;
                row.Game.Nama = _editOldName ?? row.Game.Nama;
                await vm.RefreshAsync();
                return;
            }
            await vm.SaveInlineNameAsync(row, value, _editOldName);
        }
        else if (e.Column == VersionColumn)
        {
            var value = box.Text.Trim();
            var normalized = value.Length == 0 ? null : value;
            await vm.SaveInlineVersionAsync(row, normalized, _editOldVersion);
        }
        _editingRow = null;
        }
        catch (Exception exception)
        {
            Services.CrashLog.Write(exception);
            vm.StatusText = Services.Loc.Get("Ui_Inline_SaveFailed");
        }
    }


    private static TextBox? FindTextBox(DependencyObject? root)
    {
        if (root is TextBox direct)
        {
            return direct;
        }
        if (root is null)
        {
            return null;
        }
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is TextBox found)
            {
                return found;
            }
            var nested = FindTextBox(child);
            if (nested is not null)
            {
                return nested;
            }
        }
        return null;
    }

    private bool IsInlineEditSource(DependencyObject? source)
    {
        var current = source;
        while (current is not null)
        {
            if (current is DataGridCell cell)
            {
                return cell.Column == NameColumn || cell.Column == VersionColumn;
            }
            current = SafeParent(current);
        }
        return false;
    }

    private static DependencyObject? SafeParent(DependencyObject? element)
    {
        if (element is null)
        {
            return null;
        }
        try
        {
            return element is Visual or System.Windows.Media.Media3D.Visual3D
                ? VisualTreeHelper.GetParent(element)
                : LogicalTreeHelper.GetParent(element);
        }
        catch
        {
            return null;
        }
    }

    public void DataGrid_OnMouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (IsInlineEditSource(e.OriginalSource as DependencyObject))
        {
            return;
        }
        if (DataContext is not GameListViewModel viewModel)
        {
            return;
        }

        var element = e.OriginalSource as DependencyObject;
        while (element is not null && element is not DataGridRow)
        {
            element = VisualTreeHelper.GetParent(element);
        }

        if (element is DataGridRow row && row.Item is GameRow gameRow)
        {
            viewModel.SelectedRows.Clear();
            viewModel.SelectedRows.Add(gameRow);
            viewModel.EditGameCommand.Execute(null);
        }
    }
}
