using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using HisaabKitaab.App.ViewModels;

namespace HisaabKitaab.App.Views;

public partial class CustomersKhataView : UserControl
{
    public CustomersKhataView()
    {
        InitializeComponent();
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is CustomersKhataViewModel vm)
        {
            await vm.LoadCustomersAsync();
        }
    }

    private async void OnRowEditEnding(object sender, DataGridRowEditEndingEventArgs e)
    {
        if (e.EditAction != DataGridEditAction.Commit) return;
        if (e.Row.Item is not CustomerLedgerRowViewModel row) return;
        if (DataContext is not CustomersKhataViewModel vm) return;

        // Defer commit until DataGrid finishes pushing bindings to the row ViewModel
        await Dispatcher.InvokeAsync(async () =>
        {
            await vm.CommitLedgerRowAsync(row);
        });
    }

    private void OnGridPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;

        var cell = LedgerGrid.CurrentCell;
        if (!cell.IsValid || cell.Column is null) return;

        var colIndex = LedgerGrid.Columns.IndexOf(cell.Column);
        // Editable columns: 0 (Date), 1 (Details), 2 (Banam), 3 (Jama)
        if (colIndex < 3)
        {
            e.Handled = true;
            LedgerGrid.CommitEdit(DataGridEditingUnit.Cell, true);
            var nextCol = LedgerGrid.Columns[colIndex + 1];
            LedgerGrid.CurrentCell = new DataGridCellInfo(cell.Item, nextCol);
            LedgerGrid.BeginEdit();
        }
        else if (colIndex == 3)
        {
            e.Handled = true;
            LedgerGrid.CommitEdit(DataGridEditingUnit.Cell, true);
            LedgerGrid.CommitEdit(DataGridEditingUnit.Row, true);
            FocusDraftRow();
        }
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (Keyboard.Modifiers != ModifierKeys.Control) return;
        if (DataContext is not CustomersKhataViewModel vm) return;

        switch (e.Key)
        {
            case Key.F:
                CustomerSearchBox.Focus();
                e.Handled = true;
                break;
            case Key.N:
                if (vm.SelectedCustomer is null)
                    vm.OpenAddCustomerDialogCommand.Execute(null);
                else
                    DraftDetailsBox.Focus();
                e.Handled = true;
                break;
            case Key.S:
                if (vm.AddQuickEntryCommand.CanExecute(null))
                    vm.AddQuickEntryCommand.Execute(null);
                LedgerGrid.CommitEdit(DataGridEditingUnit.Row, true);
                e.Handled = true;
                break;
            case Key.P:
                if (vm.SelectedCustomer is null)
                    vm.PrintAllBalancesCommand.Execute(null);
                else if (vm.PrintStatementCommand.CanExecute(null))
                    vm.PrintStatementCommand.Execute(null);
                e.Handled = true;
                break;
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
        if (DataContext is CustomersKhataViewModel vm)
        {
            await vm.AddQuickEntryCommand.ExecuteAsync(null);
            DraftDetailsBox.Focus();
        }
    }

    private void FocusDraftRow()
    {
        if (LedgerGrid.Items.Count == 0) return;
        var lastItem = LedgerGrid.Items[^1];
        LedgerGrid.ScrollIntoView(lastItem);
        LedgerGrid.SelectedItem = lastItem;
        LedgerGrid.CurrentCell = new DataGridCellInfo(lastItem, LedgerGrid.Columns[1]);
        LedgerGrid.BeginEdit();
    }
}
