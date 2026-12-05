using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Magpie.Core.Mail;
using Magpie.Core.Settings;

namespace Magpie.App.Views;

/// <summary>Design RG4: what to do with recipients that differ from the group the email was started from.</summary>
public enum GroupChangeAnswer { DontSave, Update, SaveAsNew }

/// <summary>Designs RG2 / RG4: the two small windows of recipient groups, built in code.</summary>
public static class GroupDialogs
{
    private static Style S(string key) => (Style)Application.Current.FindResource(key);

    private static Window Dialog(Window? owner, string title, double width)
    {
        var w = new Window { Title = title, Width = width, SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.NoResize, Style = S("Window.Dialog") };
        if (owner is { IsVisible: true }) { w.Owner = owner; w.WindowStartupLocation = WindowStartupLocation.CenterOwner; }
        else w.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        return w;
    }

    /// <summary>
    /// RG4: "Save the changed recipients to "Q3 board"?" with who was added, removed or moved. A pinned group offers
    /// Update; a recent one only Save as new group… / Don't save. The email is sent whatever the answer.
    /// </summary>
    public static (GroupChangeAnswer Answer, bool DontAskAgain) AskChanges(Window? owner, RecipientGroup group, GroupChanges changes)
    {
        var w = Dialog(owner, "Recipients changed — Magpie", 600);
        var panel = new StackPanel { Margin = new Thickness(22, 18, 22, 18) };
        panel.Children.Add(new TextBlock { Text = RecipientGroups.ChangeQuestion(group), Style = S("Text.Serif"), FontSize = 17, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 12) });
        foreach (var (kind, text) in changes.Lines())
        {
            var row = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
            var label = new TextBlock { Text = kind, Width = 80, FontWeight = FontWeights.SemiBold };
            label.SetResourceReference(TextBlock.ForegroundProperty, kind == "Added" ? "Brush.Success" : kind == "Removed" ? "Brush.Danger" : "Brush.Text.Secondary");
            DockPanel.SetDock(label, Dock.Left);
            row.Children.Add(label);
            row.Children.Add(new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap });
            panel.Children.Add(row);
        }
        var dontAsk = new CheckBox { Content = "Don't ask again for this group", Margin = new Thickness(0, 8, 0, 0), Visibility = group.Pinned ? Visibility.Visible : Visibility.Collapsed };
        panel.Children.Add(dontAsk);
        panel.Children.Add(new TextBlock { Text = "The email is sent whatever you choose.", Style = S("Text.Caption"), Margin = new Thickness(0, 10, 0, 0) });

        var answer = GroupChangeAnswer.DontSave;
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };
        Button Add(string text, string style, GroupChangeAnswer a, bool isDefault = false, bool isCancel = false)
        {
            var b = new Button { Content = text, Style = S(style), Margin = new Thickness(8, 0, 0, 0), IsDefault = isDefault, IsCancel = isCancel };
            b.Click += (_, _) => { answer = a; w.DialogResult = true; };
            buttons.Children.Add(b);
            return b;
        }
        Add("Don't save", "Button.Secondary", GroupChangeAnswer.DontSave, isCancel: true);
        Add("Save as new group…", "Button.Secondary", GroupChangeAnswer.SaveAsNew, isDefault: !group.Pinned);
        if (group.Pinned) Add(RecipientGroups.UpdateButton(group), "Button.Primary", GroupChangeAnswer.Update, isDefault: true);
        panel.Children.Add(buttons);
        w.Content = panel;
        w.ShowDialog();
        return (answer, dontAsk.IsChecked == true);
    }

    /// <summary>
    /// RG2 "Edit", "Save recipients as group…" and RG7 "New group": the group's name, its From account and its
    /// To / Cc / Bcc. Returns the edited copy, or null on Cancel. <paramref name="problem"/> says what is wrong, "" = fine.
    /// </summary>
    public static RecipientGroup? Edit(Window? owner, string title, RecipientGroup group, string okText, Func<RecipientGroup, string> problem) =>
        EditFull(owner, title, group, okText, problem, null).Group;

    /// <summary>
    /// <see cref="Edit"/> with an optional second button (<paramref name="writeText"/>, "Save and write email"): Write is
    /// true when that one was pressed. Typing in To / Cc / Bcc suggests contacts and people you emailed, as in a new
    /// message; a pasted list (commas, semicolons or one address per line) becomes separate people.
    /// </summary>
    public static (RecipientGroup? Group, bool Write) EditFull(Window? owner, string title, RecipientGroup group, string okText, Func<RecipientGroup, string> problem, string? writeText)
    {
        var w = Dialog(owner, title + " — Magpie", 560);
        var panel = new StackPanel { Margin = new Thickness(22, 18, 22, 18) };
        panel.Children.Add(new TextBlock { Text = title, Style = S("Text.Serif"), FontSize = 17, Margin = new Thickness(0, 0, 0, 10) });
        void Label(string label) => panel.Children.Add(new TextBlock { Text = label, Style = S("Text.Caption"), Margin = new Thickness(0, 8, 0, 4) });
        TextBox Field(string label, string value, bool wrap)
        {
            Label(label);
            var box = new TextBox { Text = value, Padding = new Thickness(8, 5, 8, 5), TextWrapping = wrap ? TextWrapping.Wrap : TextWrapping.NoWrap, AcceptsReturn = false, MaxHeight = 90, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            System.Windows.Automation.AutomationProperties.SetName(box, label);
            panel.Children.Add(box);
            return box;
        }
        var name = Field("Name", group.Name, wrap: false);
        // From: the account a new email to this group starts from.
        var accounts = AppServices.Engine.Accounts.ToList();
        ComboBox? from = null;
        if (accounts.Count > 1)
        {
            Label("From");
            from = new ComboBox { ItemsSource = accounts.Select(a => a.Email).ToList(), Padding = new Thickness(8, 4, 8, 4) };
            from.SelectedIndex = Math.Max(0, accounts.FindIndex(a => a.Id == group.AccountId));
            System.Windows.Automation.AutomationProperties.SetName(from, "From");
            panel.Children.Add(from);
        }
        var to = Field("To", group.To, wrap: true);
        var cc = Field("Cc", group.Cc, wrap: true);
        var bcc = Field("Bcc", group.Bcc, wrap: true);
        panel.Children.Add(new TextBlock { Text = "Type a name to pick from your contacts, or paste a list: commas, semicolons or one address per line. Only the people are kept — never a subject, text or attachments.", Style = S("Text.Caption"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 10, 0, 0) });
        var ask = new CheckBox { Content = "Ask me before a changed group is saved", IsChecked = group.AskOnChange, Margin = new Thickness(0, 10, 0, 0) };
        panel.Children.Add(ask);
        var hint = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0) };
        hint.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Warning");
        panel.Children.Add(hint);
        var count = new TextBlock { Style = S("Text.Caption"), VerticalAlignment = VerticalAlignment.Center };
        var buttons = new DockPanel { Margin = new Thickness(0, 14, 0, 0), LastChildFill = true };
        var right = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        DockPanel.SetDock(right, Dock.Right);
        var cancel = new Button { Content = "Cancel", IsCancel = true, Margin = new Thickness(0, 0, 8, 0), Style = S("Button.Secondary") };
        var ok = new Button { Content = okText, IsDefault = writeText == null, Style = S(writeText == null ? "Button.Primary" : "Button.Secondary") };
        right.Children.Add(cancel);
        right.Children.Add(ok);
        Button? write = null;
        if (writeText != null)
        {
            write = new Button { Content = writeText, IsDefault = true, Margin = new Thickness(8, 0, 0, 0), Style = S("Button.Primary") };
            right.Children.Add(write);
        }
        buttons.Children.Add(right);
        buttons.Children.Add(count);
        panel.Children.Add(buttons);

        RecipientGroup Read()
        {
            var g = group.Clone();
            g.Name = name.Text.Trim();
            g.To = RecipientGroups.Tidy(to.Text);
            g.Cc = RecipientGroups.Tidy(cc.Text);
            g.Bcc = RecipientGroups.Tidy(bcc.Text);
            g.AskOnChange = ask.IsChecked == true;
            if (from is { SelectedIndex: >= 0 } && accounts[from.SelectedIndex].Id != g.AccountId)
            {
                g.AccountId = accounts[from.SelectedIndex].Id;
                g.SenderAddress = "";   // the other account's own address
            }
            return g;
        }
        void Check()
        {
            var g = Read();
            var why = problem(g);
            hint.Text = why;
            hint.Visibility = why.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
            ok.IsEnabled = why.Length == 0;
            if (write != null) write.IsEnabled = why.Length == 0;
            var n = RecipientGroups.Count(g);
            count.Text = n == 0 ? "" : RecipientGroups.CountText(g);
        }

        // Suggestions, as in a new message: contacts and people you emailed, under the box being typed in.
        var list = new ListBox { MaxHeight = 190, DisplayMemberPath = nameof(SuggestionLine.Text), Focusable = false };
        var popup = new System.Windows.Controls.Primitives.Popup { Child = new Border { Child = list, BorderThickness = new Thickness(1), Padding = new Thickness(2) }, StaysOpen = false, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom, AllowsTransparency = true };
        ((Border)popup.Child).SetResourceReference(Border.BackgroundProperty, "Brush.Card.Background");
        ((Border)popup.Child).SetResourceReference(Border.BorderBrushProperty, "Brush.Card.Border");
        TextBox? target = null;
        static string LastToken(string text) { var i = text.LastIndexOfAny(new[] { ',', ';' }); return (i >= 0 ? text[(i + 1)..] : text).Trim(); }
        void Suggest(TextBox box)
        {
            var token = LastToken(box.Text);
            if (!box.IsKeyboardFocused || token.Length < 2 || token.Contains('<') || token.Contains('@')) { popup.IsOpen = false; return; }
            List<SuggestionLine> hits;
            try { hits = AppServices.Engine.Contacts.Suggest(token).Select(h => new SuggestionLine(h.Name, h.Address)).ToList(); }
            catch { hits = new(); }
            if (hits.Count == 0) { popup.IsOpen = false; return; }
            list.ItemsSource = hits;
            list.SelectedIndex = 0;
            target = box;
            popup.PlacementTarget = box;
            popup.Width = Math.Max(320, box.ActualWidth);
            popup.IsOpen = true;
        }
        void Accept()
        {
            if (target == null || list.SelectedItem is not SuggestionLine pick) { popup.IsOpen = false; return; }
            var text = target.Text;
            var i = text.LastIndexOfAny(new[] { ',', ';' });
            var head = i >= 0 ? text[..(i + 1)].TrimEnd() + " " : "";
            target.Text = head + pick.Address() + ", ";
            target.CaretIndex = target.Text.Length;
            popup.IsOpen = false;
            target.Focus();
        }
        list.PreviewMouseLeftButtonUp += (_, _) => Accept();
        foreach (var box in new[] { to, cc, bcc })
        {
            var b = box;
            b.TextChanged += (_, _) => Suggest(b);
            b.LostKeyboardFocus += (_, _) => { if (!popup.IsMouseOver) popup.IsOpen = false; };
            b.PreviewKeyDown += (_, e) =>
            {
                if (!popup.IsOpen) return;
                switch (e.Key)
                {
                    case System.Windows.Input.Key.Down: list.SelectedIndex = Math.Min(list.Items.Count - 1, list.SelectedIndex + 1); e.Handled = true; break;
                    case System.Windows.Input.Key.Up: list.SelectedIndex = Math.Max(0, list.SelectedIndex - 1); e.Handled = true; break;
                    case System.Windows.Input.Key.Enter: case System.Windows.Input.Key.Tab: Accept(); e.Handled = true; break;
                    case System.Windows.Input.Key.Escape: popup.IsOpen = false; e.Handled = true; break;
                }
            };
            // A pasted column or a list with semicolons becomes "a, b, c" instead of losing everything after the first line.
            DataObject.AddPastingHandler(b, (_, e) =>
            {
                if (e.DataObject.GetData(DataFormats.UnicodeText) is not string pasted || (!pasted.Contains('\n') && !pasted.Contains(';'))) return;
                e.CancelCommand();
                var tidy = RecipientGroups.Tidy(pasted);
                var start = b.SelectionStart;
                var before = b.Text[..start].TrimEnd();
                var joined = (before.Length == 0 || before.EndsWith(',') ? before : before + ",") + (before.Length == 0 ? "" : " ") + tidy;
                b.Text = joined + b.Text[(start + b.SelectionLength)..];
                b.CaretIndex = joined.Length;
            });
        }

        foreach (var box in new[] { name, to, cc, bcc }) box.TextChanged += (_, _) => Check();
        RecipientGroup? result = null;
        var wrote = false;
        void Done(bool andWrite)
        {
            var g = Read();
            if (problem(g).Length > 0) return;
            g.To = RecipientGroups.Clean(g.To);
            g.Cc = RecipientGroups.Clean(g.Cc);
            g.Bcc = RecipientGroups.Clean(g.Bcc);
            result = g;
            wrote = andWrite;
            w.DialogResult = true;
        }
        ok.Click += (_, _) => Done(false);
        if (write != null) write.Click += (_, _) => Done(true);
        w.Content = panel;
        w.Loaded += (_, _) => { Check(); name.Focus(); name.SelectAll(); };
        w.Closed += (_, _) => popup.IsOpen = false;
        w.ShowDialog();
        return (result, wrote);
    }

    /// <summary>One line of the suggestion list in the group window.</summary>
    private sealed record SuggestionLine(string Name, string Email)
    {
        public string Text => string.IsNullOrWhiteSpace(Name) ? Email : $"{Name}  ·  {Email}";
        public string Address() => new MimeKit.MailboxAddress(string.IsNullOrWhiteSpace(Name) ? null : Name.Trim(), Email).ToString();
    }
}
