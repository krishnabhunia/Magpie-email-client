using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Magpie.Core.Mail;
using Magpie.Core.Settings;
using Magpie.Mac.Services;

namespace Magpie.Mac.Views;

/// <summary>
/// Design RG7 on the Mac: the window a group is made in from a blank start — a name, From (with more than one
/// account) and the people in To / Cc / Bcc, typed or pasted. A group needs a name and at least one person (RG8).
/// </summary>
public static class GroupDialog
{
    public static async Task<(RecipientGroup? Group, bool Write)> ShowAsync(Window? owner, string title, RecipientGroup start, Func<RecipientGroup, string> problem)
    {
        owner ??= Dialogs.ActiveWindow();
        var (dialog, result) = Create(owner, title, start, problem);
        if (owner != null && owner.IsVisible) await dialog.ShowDialog(owner);
        else
        {
            var done = new TaskCompletionSource();
            dialog.Closed += (_, _) => done.TrySetResult();
            dialog.Show();
            await done.Task;
        }
        return result();
    }

    /// <summary>The window, not shown yet, and what it was closed with (the headless test fills it in and presses its buttons).</summary>
    public static (Window Dialog, Func<(RecipientGroup? Group, bool Write)> Result) Create(Window? owner, string title, RecipientGroup start, Func<RecipientGroup, string> problem)
    {
        RecipientGroup? result = null;
        var write = false;
        var accounts = AppServices.Engine.Accounts.Where(a => a.Enabled).ToList();
        if (accounts.Count == 0) accounts = AppServices.Engine.Accounts.ToList();

        var name = new TextBox { Name = "GroupName", Text = start.Name, PlaceholderText = "Finance team" };
        var from = new ComboBox { Name = "GroupFrom", ItemsSource = accounts.Select(a => a.Email).ToList(), HorizontalAlignment = HorizontalAlignment.Stretch };
        from.SelectedIndex = Math.Max(0, accounts.FindIndex(a => a.Id == start.AccountId));
        TextBox Line(string field, string text) => new() { Name = "Group" + field, Text = text, PlaceholderText = "name@example.com, another@example.com", AcceptsReturn = false, TextWrapping = TextWrapping.Wrap };
        var to = Line("To", start.To);
        var cc = Line("Cc", start.Cc);
        var bcc = Line("Bcc", start.Bcc);
        var ask = new CheckBox { Content = "Ask me before a changed group is saved", IsChecked = start.AskOnChange };
        var count = new TextBlock { Opacity = 0.7, FontSize = 12 };
        var error = new TextBlock { Name = "GroupProblem", Foreground = Brushes.IndianRed, TextWrapping = TextWrapping.Wrap, IsVisible = false };

        RecipientGroup Read()
        {
            var g = start.Clone();
            g.Name = (name.Text ?? "").Trim();
            // A pasted column or a ;-separated line becomes separate people. Not cleaned yet: an entry that is not an
            // email address has to reach the check, which names it, instead of being dropped without a word.
            g.To = RecipientGroups.Tidy(to.Text);
            g.Cc = RecipientGroups.Tidy(cc.Text);
            g.Bcc = RecipientGroups.Tidy(bcc.Text);
            g.AskOnChange = ask.IsChecked == true;
            if (from.SelectedIndex >= 0 && from.SelectedIndex < accounts.Count && accounts[from.SelectedIndex].Id != g.AccountId)
            {
                g.AccountId = accounts[from.SelectedIndex].Id;
                g.SenderAddress = "";
            }
            g.Pinned = true;
            return g;
        }
        void Recount()
        {
            var n = RecipientGroups.Count(Read());
            count.Text = n == 0 ? "No people yet" : n == 1 ? "1 person" : $"{n} people";
            error.IsVisible = false;
        }
        foreach (var box in new[] { name, to, cc, bcc }) box.TextChanged += (_, _) => Recount();
        Recount();

        var dialog = new Window
        {
            Title = title, Width = 520, SizeToContent = SizeToContent.Height, CanResize = false, CanMinimize = false, CanMaximize = false,
            WindowStartupLocation = owner != null ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen, ShowInTaskbar = false,
        };
        bool Accept(bool andWrite)
        {
            var g = Read();
            var what = problem(g);
            if (what.Length > 0) { error.Text = what; error.IsVisible = true; return false; }
            g.To = RecipientGroups.Clean(g.To);
            g.Cc = RecipientGroups.Clean(g.Cc);
            g.Bcc = RecipientGroups.Clean(g.Bcc);
            result = g;
            write = andWrite;
            dialog.Close();
            return true;
        }
        var cancel = new Button { Content = "Cancel", MinWidth = 80, IsCancel = true, HorizontalContentAlignment = HorizontalAlignment.Center };
        var saveWrite = new Button { Name = "GroupSaveWrite", Content = "Save and write email", HorizontalContentAlignment = HorizontalAlignment.Center };
        var save = new Button { Name = "GroupSave", Content = "Save group", MinWidth = 100, IsDefault = true, HorizontalContentAlignment = HorizontalAlignment.Center };
        save.Classes.Add("accent");
        cancel.Click += (_, _) => dialog.Close();
        save.Click += (_, _) => Accept(false);
        saveWrite.Click += (_, _) => Accept(true);

        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("70,*"), RowDefinitions = new RowDefinitions("Auto,Auto,Auto,Auto,Auto") };
        void Row(int row, string label, Control box, bool show = true)
        {
            var text = new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center, IsVisible = show };
            box.Margin = new Thickness(0, 0, 0, 8);
            box.IsVisible = show;
            Grid.SetRow(text, row);
            Grid.SetRow(box, row);
            Grid.SetColumn(box, 1);
            grid.Children.Add(text);
            grid.Children.Add(box);
        }
        Row(0, "Name", name);
        Row(1, "From", from, accounts.Count > 1);
        Row(2, "To", to);
        Row(3, "Cc", cc);
        Row(4, "Bcc", bcc);
        dialog.Content = new StackPanel
        {
            Margin = new Thickness(20), Spacing = 8,
            Children =
            {
                new TextBlock { Text = title, FontWeight = FontWeight.SemiBold, FontSize = 15 },
                new TextBlock { Text = "A name and at least one person. Separate people with commas; a pasted list works too.", TextWrapping = TextWrapping.Wrap, Opacity = 0.7, FontSize = 12.5 },
                grid, count, ask, error,
                new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 6, 0, 0), Children = { cancel, saveWrite, save } },
            },
        };
        dialog.Opened += (_, _) => name.Focus();
        return (dialog, () => (result, write));
    }
}
