using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using HisaabKitaab.App.ViewModels;

namespace HisaabKitaab.App.Views;

public partial class HisaabRegisterView : UserControl
{
    private object? _editingItem;
    private Window? _hostWindow;

    public HisaabRegisterView()
    {
        InitializeComponent();
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        AttachHostWindowShortcuts();

        if (DataContext is HisaabRegisterViewModel vm)
        {
            await vm.LoadAsync();
        }
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        DetachHostWindowShortcuts();
    }

    private void AttachHostWindowShortcuts()
    {
        var window = Window.GetWindow(this);
        if (ReferenceEquals(_hostWindow, window)) return;

        DetachHostWindowShortcuts();
        _hostWindow = window;
        if (_hostWindow is not null)
            _hostWindow.PreviewKeyDown += OnHostWindowPreviewKeyDown;
    }

    private void DetachHostWindowShortcuts()
    {
        if (_hostWindow is not null)
        {
            _hostWindow.PreviewKeyDown -= OnHostWindowPreviewKeyDown;
            _hostWindow = null;
        }
    }

    private void OnHostWindowPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (!IsVisible || DataContext is not HisaabRegisterViewModel vm) return;
        if (Keyboard.Modifiers != ModifierKeys.Alt) return;

        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        var partyIndex = key switch
        {
            >= Key.D1 and <= Key.D9 => key - Key.D1,
            >= Key.NumPad1 and <= Key.NumPad9 => key - Key.NumPad1,
            _ => -1
        };

        if (partyIndex < 0) return;

        RegisterGrid.CommitEdit(DataGridEditingUnit.Cell, true);
        RegisterGrid.CommitEdit(DataGridEditingUnit.Row, true);

        if (vm.SelectPartyByIndex(partyIndex) && vm.SelectedParty is not null)
            PartiesListBox.ScrollIntoView(vm.SelectedParty);

        e.Handled = true;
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
        RegisterGrid.SelectedItem = row;
        RegisterGrid.CurrentCell = new DataGridCellInfo(row, RegisterGrid.Columns[1]);
        RegisterGrid.BeginEdit();
    }

    private void OnTransferRowClick(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement button) return;
        if (button.DataContext is not HisaabRegisterRowViewModel row || row.IsNewDraft) return;
        if (DataContext is not HisaabRegisterViewModel vm) return;

        var otherParties = vm.Parties
            .Where(p => p.Id != vm.SelectedParty?.Id)
            .ToList();

        if (otherParties.Count == 0)
        {
            vm.ShowNoOtherPartyWarning();
            return;
        }

        var menu = new ContextMenu
        {
            FlowDirection = FlowDirection.RightToLeft,
            PlacementTarget = button,
            Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom
        };

        var header = new MenuItem
        {
            Header = "منتقل کریں ← پارٹی منتخب کریں",
            IsEnabled = false,
            FontWeight = FontWeights.Bold
        };
        menu.Items.Add(header);
        menu.Items.Add(new Separator());

        foreach (var targetParty in otherParties)
        {
            var party = targetParty;
            var item = new MenuItem
            {
                Header = $"{party.Name} ({party.Currency})"
            };
            item.Click += async (_, _) =>
            {
                RegisterGrid.CommitEdit(DataGridEditingUnit.Cell, true);
                RegisterGrid.CommitEdit(DataGridEditingUnit.Row, true);
                await vm.TransferRowToPartyAsync(row, party);
            };
            menu.Items.Add(item);
        }

        button.ContextMenu = menu;
        menu.IsOpen = true;
    }

    private async void OnRowEditEnding(object sender, DataGridRowEditEndingEventArgs e)
    {
        _editingItem = null;
        if (e.EditAction != DataGridEditAction.Commit) return;
        if (e.Row.Item is not HisaabRegisterRowViewModel row) return;
        if (DataContext is not HisaabRegisterViewModel vm) return;

        await Dispatcher.InvokeAsync(async () =>
        {
            await vm.CommitRowAsync(row);
        });
    }

    private void OnGridPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;

        var cell = RegisterGrid.CurrentCell;
        if (!cell.IsValid || cell.Column is null) return;

        var colIndex = RegisterGrid.Columns.IndexOf(cell.Column);
        // Editable columns: 1(Sender), 2(Receiver), 3(Address), 4(Baqaya), 5(Dirham), 6(PKR)
        if (colIndex is >= 1 and < 6)
        {
            e.Handled = true;
            RegisterGrid.CommitEdit(DataGridEditingUnit.Cell, true);
            RegisterGrid.CurrentCell = new DataGridCellInfo(cell.Item, RegisterGrid.Columns[colIndex + 1]);
            RegisterGrid.BeginEdit();
        }
        else if (colIndex == 6)
        {
            e.Handled = true;
            RegisterGrid.CommitEdit(DataGridEditingUnit.Cell, true);
            RegisterGrid.CommitEdit(DataGridEditingUnit.Row, true);
            FocusDraftRow();
        }
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (DataContext is not HisaabRegisterViewModel vm) return;

        if (Keyboard.Modifiers == ModifierKeys.Control)
        {
            switch (e.Key)
            {
                case Key.F:
                    RegisterSearchBox.Focus();
                    e.Handled = true;
                    break;
                case Key.N:
                    DraftSenderBox.Focus();
                    e.Handled = true;
                    break;
                case Key.S:
                    if (vm.AddQuickEntryCommand.CanExecute(null))
                        vm.AddQuickEntryCommand.Execute(null);
                    RegisterGrid.CommitEdit(DataGridEditingUnit.Row, true);
                    e.Handled = true;
                    break;
                case Key.P:
                    if (vm.PrintPreviewCommand.CanExecute(null))
                        vm.PrintPreviewCommand.Execute(null);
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

    private void OnDraftAddressPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (DataContext is not HisaabRegisterViewModel vm) return;
        if (!vm.IsAddressSuggestionsOpen || vm.AddressSuggestions.Count == 0) return;

        switch (e.Key)
        {
            case Key.Down:
                AddressSuggestionsList.SelectedIndex =
                    (AddressSuggestionsList.SelectedIndex + 1) % vm.AddressSuggestions.Count;
                AddressSuggestionsList.ScrollIntoView(AddressSuggestionsList.SelectedItem);
                e.Handled = true;
                break;

            case Key.Up:
                AddressSuggestionsList.SelectedIndex = AddressSuggestionsList.SelectedIndex <= 0
                    ? vm.AddressSuggestions.Count - 1
                    : AddressSuggestionsList.SelectedIndex - 1;
                AddressSuggestionsList.ScrollIntoView(AddressSuggestionsList.SelectedItem);
                e.Handled = true;
                break;

            case Key.Enter:
            case Key.Tab:
                if (AddressSuggestionsList.SelectedItem is string selected)
                {
                    vm.AcceptAddressSuggestion(selected);
                    DraftAddressBox.CaretIndex = DraftAddressBox.Text?.Length ?? 0;
                    if (e.Key == Key.Enter)
                    {
                        DraftBaqayaBox.Focus();
                        e.Handled = true;
                    }
                }
                else
                {
                    vm.CloseAddressSuggestions();
                }
                break;

            case Key.Escape:
                vm.CloseAddressSuggestions();
                e.Handled = true;
                break;
        }
    }

    private void OnDraftAddressLostFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (DataContext is HisaabRegisterViewModel vm)
            vm.CloseAddressSuggestions();
    }

    private void OnAddressSuggestionMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is not HisaabRegisterViewModel vm) return;
        var item = ItemsControl.ContainerFromElement(AddressSuggestionsList, e.OriginalSource as DependencyObject) as ListBoxItem;
        if (item?.Content is string suggestion)
        {
            vm.AcceptAddressSuggestion(suggestion);
            DraftBaqayaBox.Focus();
            e.Handled = true;
        }
    }

    private void OnDraftKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        e.Handled = true;
        if (sender == DraftSenderBox) DraftReceiverBox.Focus();
        else if (sender == DraftReceiverBox) DraftAddressBox.Focus();
        else if (sender == DraftAddressBox) DraftBaqayaBox.Focus();
        else if (sender == DraftBaqayaBox) DraftBaqayaNoteBox.Focus();
        else if (sender == DraftBaqayaNoteBox) DraftDirhamBox.Focus();
        else if (sender == DraftDirhamBox) DraftPkrBox.Focus();
    }

    private async void OnDraftPkrKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        e.Handled = true;
        if (DataContext is HisaabRegisterViewModel vm)
        {
            await vm.AddQuickEntryCommand.ExecuteAsync(null);
            DraftSenderBox.Focus();
        }
    }

    private void FocusDraftRow()
    {
        if (RegisterGrid.Items.Count == 0) return;
        var lastItem = RegisterGrid.Items[^1];
        RegisterGrid.ScrollIntoView(lastItem);
        RegisterGrid.SelectedItem = lastItem;
        RegisterGrid.CurrentCell = new DataGridCellInfo(lastItem, RegisterGrid.Columns[1]);
        RegisterGrid.BeginEdit();
    }

    private void OnPageScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        var topBarHeight = TopBarBorder.ActualHeight + TopBarBorder.Margin.Top + TopBarBorder.Margin.Bottom;
        StickyHeaderTransform.Y = Math.Max(0, e.VerticalOffset - topBarHeight);
    }
}
