using System.Windows;
using System.Windows.Controls;
using Magpie.App.Services;
using Magpie.App.ViewModels;

namespace Magpie.App.Views;

/// <summary>Design B4: the Contacts page (its model is <see cref="ContactsViewModel"/>).</summary>
public partial class ContactsView : UserControl
{
    private ContactsViewModel? _vm;

    public ContactsView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => Attach(DataContext as ContactsViewModel);
        IsVisibleChanged += (_, _) => { if (IsVisible) _vm?.Refresh(); };
    }

    private void Attach(ContactsViewModel? vm)
    {
        if (_vm != null) { _vm.OpenThread -= OnOpenThread; _vm.OpenEvent -= OnOpenEvent; _vm.EditContact -= OnEdit; }
        _vm = vm;
        if (_vm != null) { _vm.OpenThread += OnOpenThread; _vm.OpenEvent += OnOpenEvent; _vm.EditContact += OnEdit; }
    }

    private MainViewModel? Main => Window.GetWindow(this)?.DataContext as MainViewModel;

    private void OnOpenThread(Magpie.Core.Models.ThreadRow row)
    {
        if (Main is { } main) ThreadWindow.Open(main, row);
    }

    private void OnOpenEvent(Magpie.Core.Models.CalendarEvent e)
    {
        if (Main is { } main) EventWindow.Open(Window.GetWindow(this), e, main.Cal);
    }

    private void OnEdit(Magpie.Core.Models.SavedContact c) => ContactEditWindow.Edit(Window.GetWindow(this), c);

    // ───────────────────────── recipient groups (design RG2) ─────────────────────────

    private static Magpie.Core.Settings.RecipientGroup? GroupOf(object sender) => (sender as FrameworkElement)?.Tag is EmailGroupItem item ? item.Group : null;

    // Design RG7: a group from a blank start, or from the ticked contacts (B, a setting).
    private void OnNewGroup(object sender, RoutedEventArgs e) => Main?.NewGroup(Window.GetWindow(this));
    private void OnGroupFromSelected(object sender, RoutedEventArgs e)
    {
        if (DataContext is not ContactsViewModel vm || vm.TickedCount == 0) return;
        Main?.NewGroup(Window.GetWindow(this), vm.TickedToLine());
        vm.ClearTicks();
    }
    private void OnClearTicks(object sender, RoutedEventArgs e) => (DataContext as ContactsViewModel)?.ClearTicks();

    private void OnGroupNewEmail(object sender, RoutedEventArgs e) { if (GroupOf(sender) is { } g) GroupActions.NewEmail(g); }
    private void OnGroupPin(object sender, RoutedEventArgs e) { if (GroupOf(sender) is { } g) GroupActions.SaveAs(Window.GetWindow(this), g, "Pin and name the group"); }
    private void OnGroupEdit(object sender, RoutedEventArgs e) { if (GroupOf(sender) is { } g) GroupActions.Edit(Window.GetWindow(this), g); }
    private void OnGroupUnpin(object sender, RoutedEventArgs e) { if (GroupOf(sender) is { } g) GroupActions.Unpin(g); }
    private void OnGroupDelete(object sender, RoutedEventArgs e) { if (GroupOf(sender) is { } g) GroupActions.Delete(Window.GetWindow(this), g); }

    private void OnSignInAgain(object sender, RoutedEventArgs e)
    {
        if (_vm == null || AppServices.Engine.AccountById(_vm.ProblemAccountId) is not { } account) return;
        AddAccountWindow.ShowReauth(Window.GetWindow(this), account);
    }
}
