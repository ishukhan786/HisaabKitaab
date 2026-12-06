using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using HisaabKitaab.App.ViewModels;

namespace HisaabKitaab.App.Views;

public partial class RoznamchaView : UserControl
{
    private object? _editingItem;

    public RoznamchaView()
    {
        InitializeComponent();
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is RoznamchaViewModel vm)
        {
            await vm.LoadDayAsync();
        }
    }

    private void OnGridBeginningEdit(object? sender, DataGridBeginningEditEventArgs e)
    {
        if (!ReferenceEquals(e.Row.Item, _editingItem))
            e.Cancel = true;
    }

    private void OnEditRowClick(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: { } row }) return;

        _editingItem = row;
        RoznamchaGrid.SelectedItem = row;
        RoznamchaGrid.CurrentCell = new DataGridCellInfo(row, RoznamchaGrid.Columns[1]);
        RoznamchaGrid.BeginEdit();
    }

    private async void OnRowEditEnding(object sender, DataGridRowEditEndingEventArgs e)
    {
        _editingItem = null;
        if (e.EditAction != DataGridEditAction.Commit) return;
        if (e.Row.Item is not RoznamchaRowViewModel row) return;
        if (DataContext is not RoznamchaViewModel vm) return;

        await Dispatcher.InvokeAsync(async () =>
        {
            await vm.CommitRowAsync(row);
        });
    }

    private void OnGridPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;

        var cell = RoznamchaGrid.CurrentCell;
        if (!cell.IsValid || cell.Column is null) return;

        var colIndex = RoznamchaGrid.Columns.IndexOf(cell.Column);
        // Editable columns: 1 (Details), 2 (Banam), 3 (Jama)
        if (colIndex is >= 1 and < 3)
        {
            e.Handled = true;
            RoznamchaGrid.CommitEdit(DataGridEditingUnit.Cell, true);
            var nextCol = RoznamchaGrid.Columns[colIndex + 1];
            RoznamchaGrid.CurrentCell = new DataGridCellInfo(cell.Item, nextCol);
            RoznamchaGrid.BeginEdit();
        }
        else if (colIndex == 3)
        {
            e.Handled = true;
            RoznamchaGrid.CommitEdit(DataGridEditingUnit.Cell, true);
            RoznamchaGrid.CommitEdit(DataGridEditingUnit.Row, true);
            FocusDraftRow();
        }
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (DataContext is not RoznamchaViewModel vm) return;

        if (Keyboard.Modifiers == ModifierKeys.Control)
        {
            switch (e.Key)
            {
                case Key.N:
                    DraftDetailsBox.Focus();
                    e.Handled = true;
                    break;
                case Key.S:
                    if (vm.AddQuickEntryCommand.CanExecute(null))
                        vm.AddQuickEntryCommand.Execute(null);
                    RoznamchaGrid.CommitEdit(DataGridEditingUnit.Row, true);
                    e.Handled = true;
                    break;
                case Key.P:
                    if (vm.PrintDailyCommand.CanExecute(null))
                        vm.PrintDailyCommand.Execute(null);
                    e.Handled = true;
                    break;
            }
        }
        else if (Keyboard.Modifiers == ModifierKeys.Alt)
        {
            if (e.SystemKey == Key.Left)
            {
                vm.NextDayCommand.Execute(null);
                e.Handled = true;
            }
            else if (e.SystemKey == Key.Right)
            {
                vm.PreviousDayCommand.Execute(null);
                e.Handled = true;
            }
        }
    }

    private void OnDraftKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        e.Handled = true;
        if (sender == DraftDetailsBox) DraftBanamBox.Focus();
        else if (sender == DraftBanamBox) DraftJamaBox.Focus();
    }

    private async void OnDraftJamaKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        e.Handled = true;
        if (DataContext is RoznamchaViewModel vm)
        {
            await vm.AddQuickEntryCommand.ExecuteAsync(null);
            DraftDetailsBox.Focus();
        }
    }

    private void FocusDraftRow()
    {
        if (RoznamchaGrid.Items.Count == 0) return;
        var lastItem = RoznamchaGrid.Items[^1];
        RoznamchaGrid.ScrollIntoView(lastItem);
        RoznamchaGrid.SelectedItem = lastItem;
        RoznamchaGrid.CurrentCell = new DataGridCellInfo(lastItem, RoznamchaGrid.Columns[1]);
        RoznamchaGrid.BeginEdit();
    }
}
