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
    /// RG2 "Edit" (and "Save recipients as group…" with <paramref name="editPeople"/> false): the group's name and its
    /// To / Cc / Bcc. Returns the edited copy, or null on Cancel. <paramref name="problem"/> says what is wrong, "" = fine.
    /// </summary>
    public static RecipientGroup? Edit(Window? owner, string title, RecipientGroup group, string okText, Func<RecipientGroup, string> problem)
    {
        var w = Dialog(owner, title + " — Magpie", 560);
        var panel = new StackPanel { Margin = new Thickness(22, 18, 22, 18) };
        panel.Children.Add(new TextBlock { Text = title, Style = S("Text.Serif"), FontSize = 17, Margin = new Thickness(0, 0, 0, 10) });
        TextBox Field(string label, string value, bool wrap)
        {
            panel.Children.Add(new TextBlock { Text = label, Style = S("Text.Caption"), Margin = new Thickness(0, 8, 0, 4) });
            var box = new TextBox { Text = value, Padding = new Thickness(8, 5, 8, 5), TextWrapping = wrap ? TextWrapping.Wrap : TextWrapping.NoWrap, AcceptsReturn = false, MaxHeight = 90, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            System.Windows.Automation.AutomationProperties.SetName(box, label);
            panel.Children.Add(box);
            return box;
        }
        var name = Field("Name", group.Name, wrap: false);
        var to = Field("To", group.To, wrap: true);
        var cc = Field("Cc", group.Cc, wrap: true);
        var bcc = Field("Bcc", group.Bcc, wrap: true);
        panel.Children.Add(new TextBlock { Text = "Addresses separated by commas. Only the people are kept — never a subject, text or attachments.", Style = S("Text.Caption"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 10, 0, 0) });
        var hint = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0) };
        hint.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Warning");
        panel.Children.Add(hint);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 14, 0, 0) };
        var cancel = new Button { Content = "Cancel", IsCancel = true, Margin = new Thickness(0, 0, 8, 0), Style = S("Button.Secondary") };
        var ok = new Button { Content = okText, IsDefault = true, Style = S("Button.Primary") };
        buttons.Children.Add(cancel);
        buttons.Children.Add(ok);
        panel.Children.Add(buttons);

        RecipientGroup Read()
        {
            var g = group.Clone();
            g.Name = name.Text.Trim();
            g.To = to.Text;
            g.Cc = cc.Text;
            g.Bcc = bcc.Text;
            return g;
        }
        void Check()
        {
            var why = problem(Read());
            hint.Text = why;
            hint.Visibility = why.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
            ok.IsEnabled = why.Length == 0;
        }
        foreach (var box in new[] { name, to, cc, bcc }) box.TextChanged += (_, _) => Check();
        RecipientGroup? result = null;
        ok.Click += (_, _) =>
        {
            var g = Read();
            if (problem(g).Length > 0) return;
            g.To = RecipientGroups.Clean(g.To);
            g.Cc = RecipientGroups.Clean(g.Cc);
            g.Bcc = RecipientGroups.Clean(g.Bcc);
            result = g;
            w.DialogResult = true;
        };
        w.Content = panel;
        w.Loaded += (_, _) => { Check(); name.Focus(); name.SelectAll(); };
        w.ShowDialog();
        return result;
    }
}
