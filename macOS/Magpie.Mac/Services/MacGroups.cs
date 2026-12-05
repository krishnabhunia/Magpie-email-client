using Avalonia.Controls;
using Magpie.Core;
using Magpie.Core.Mail;
using Magpie.Core.Models;
using Magpie.Core.Settings;

namespace Magpie.Mac.Services;

/// <summary>
/// Designs RG1–RG5 on the Mac: a new email to a recipient group or to the same people as a sent email, saving and
/// naming a group, and the menu under the ▾ next to New message. There is no Contacts page on the Mac yet, so pin,
/// rename, unpin and delete sit in that menu ("Manage groups").
/// </summary>
public static class MacGroups
{
    private static MailEngine E => AppServices.Engine;
    public static RecipientGroupSettings Settings => E.Config.RecipientGroups ??= new();

    /// <summary>⌥⌘N. ⇧⌘N (the Windows key for this) is "Get New Mail" on the Mac.</summary>
    public const string SamePeopleKey = "⌥⌘N";

    /// <summary>A new email to the group's people: subject and text empty, signature kept (RG3).</summary>
    public static void NewEmail(RecipientGroup group) => Views.ComposeWindow.OpenForGroup(group);

    /// <summary>The saved group with exactly these people, else <paramref name="people"/> itself (not saved).</summary>
    public static RecipientGroup Known(RecipientGroup people) => RecipientGroups.Known(Settings, people);

    /// <summary>A new email to these people from the account they were written to from (see <see cref="RecipientGroups.StartFrom"/>).</summary>
    public static void NewEmailTo(RecipientGroup people) => NewEmail(RecipientGroups.StartFrom(Settings, people));

    /// <summary>"New email to same people" for an email you sent (RG2, RG5).</summary>
    public static void SamePeople(MessageRow sent) => NewEmailTo(RecipientGroups.FromMessage(sent));

    /// <summary>The people of a message just queued, for "Email them again" on the Sending bar.</summary>
    public static RecipientGroup PeopleOf(Draft d) =>
        new() { AccountId = d.AccountId, SenderAddress = d.SenderAddress, To = RecipientGroups.Clean(d.To), Cc = RecipientGroups.Clean(d.Cc), Bcc = RecipientGroups.Clean(d.Bcc), LastSubject = d.Subject };

    /// <summary>"Save recipients as group…" / "Pin and name…": asks the name, then pins. Null when cancelled.</summary>
    public static async Task<RecipientGroup?> SaveAsAsync(RecipientGroup people, Window? owner = null, string title = "Save recipients as a group")
    {
        var s = Settings;
        var existing = Known(people);
        var name = existing.Pinned ? existing.Name
            : RecipientGroups.FreeName(s, string.IsNullOrWhiteSpace(people.LastSubject) ? RecipientGroups.DisplayName(people) : people.LastSubject.Trim());
        while (true)
        {
            var typed = await Dialogs.Prompt(title, $"A name for this group ({RecipientGroups.Summary(people)}):", name, owner);
            if (typed == null) return null;
            name = typed.Trim();
            var problem = RecipientGroups.SaveProblem(s, name, people.To, people.Cc, people.Bcc);
            if (problem.Length == 0) break;
            await Dialogs.Error(title, problem, owner);
        }
        var saved = RecipientGroups.SaveAs(s, name, people, DateTimeOffset.Now);
        E.SaveRecipientGroups();
        return saved;
    }

    /// <summary>
    /// Design RG7: a group from a blank start — a name and the people, typed or pasted. "Save and write email" also
    /// opens a new email to them.
    /// </summary>
    public static async Task<RecipientGroup?> NewGroupAsync(Window? owner = null)
    {
        var s = Settings;
        var (edited, write) = await Views.GroupDialog.ShowAsync(owner, RecipientGroups.NewGroupTitle, RecipientGroups.Blank(E.Accounts),
            g => RecipientGroups.SaveProblem(s, g.Name, g.To, g.Cc, g.Bcc));
        if (edited == null) return null;
        var saved = RecipientGroups.SaveAs(s, edited.Name, edited, DateTimeOffset.Now);
        saved.AccountId = edited.AccountId;
        saved.SenderAddress = edited.SenderAddress;
        saved.AskOnChange = edited.AskOnChange;
        E.SaveRecipientGroups();
        if (write) NewEmail(saved);
        return saved;
    }

    public static async Task RenameAsync(RecipientGroup group, Window? owner = null)
    {
        var s = Settings;
        var name = group.Name;
        while (true)
        {
            var typed = await Dialogs.Prompt("Rename group", "The group's name:", name, owner);
            if (typed == null) return;
            name = typed.Trim();
            var problem = RecipientGroups.Problem(s, name, group.To, group.Cc, group.Bcc, group.Id);
            if (problem.Length == 0) break;
            await Dialogs.Error("Rename group", problem, owner);
        }
        if (RecipientGroups.Find(s, group.Id) is not { } live) return;
        live.Name = name;
        live.Pinned = true;
        E.SaveRecipientGroups();
    }

    public static void Unpin(RecipientGroup group)
    {
        if (RecipientGroups.Find(Settings, group.Id) is not { } live) return;
        RecipientGroups.Unpin(Settings, live);
        E.SaveRecipientGroups();
    }

    public static async Task DeleteAsync(RecipientGroup group, Window? owner = null)
    {
        if (group.Pinned && !await Dialogs.ConfirmDanger("Delete group", $"Delete the group “{group.Name}”? Your emails are not touched.", "Delete", owner)) return;
        if (RecipientGroups.Delete(Settings, group.Id)) E.SaveRecipientGroups();
    }

    /// <summary>Every person of the group, field by field (tooltips).</summary>
    public static string Tip(RecipientGroup g)
    {
        var lines = new List<string>();
        if (g.To.Length > 0) lines.Add("To: " + g.To);
        if (g.Cc.Length > 0) lines.Add("Cc: " + g.Cc);
        if (g.Bcc.Length > 0) lines.Add("Bcc: " + g.Bcc);
        if (!g.Pinned && g.LastSubject.Length > 0) lines.Add("From “" + g.LastSubject + "”");
        return string.Join("\n", lines);
    }

    /// <summary>
    /// The menu under ▾ next to New message (RG2, RG5 place 1): New message, pinned groups, recent ones, then
    /// "Manage groups" with pin / rename / unpin / delete for each. Filled each time it opens.
    /// </summary>
    public static void FillMenu(MenuFlyout menu, Action newMessage, Window? owner)
    {
        menu.Items.Clear();
        menu.Items.Add(Entry("New message", newMessage, "⌘N"));
        var s = Settings;
        var now = DateTimeOffset.Now;
        var pinned = RecipientGroups.Pinned(s);
        var allRecent = RecipientGroups.Recent(s);
        var recent = allRecent.Take(8).ToList();   // the quick list; Manage groups below has every one that is kept
        void Section(string heading, IReadOnlyList<RecipientGroup> groups, bool showAgo)
        {
            if (groups.Count == 0) return;
            menu.Items.Add(new Separator());
            menu.Items.Add(new MenuItem { Header = heading.ToUpperInvariant(), IsEnabled = false, FontSize = 11 });
            foreach (var g in groups)
            {
                var group = g;
                var item = Entry(RecipientGroups.DisplayName(group), () => NewEmail(group), showAgo ? RecipientGroups.Ago(group.LastUsed, now) : RecipientGroups.CountText(group));
                ToolTip.SetTip(item, Tip(group));
                menu.Items.Add(item);
            }
        }
        Section(RecipientGroups.PinnedHeading, pinned, showAgo: false);
        Section(RecipientGroups.RecentHeading, recent, showAgo: true);
        menu.Items.Add(new Separator());
        menu.Items.Add(Entry(RecipientGroups.NewGroupWords, () => _ = NewGroupAsync(owner)));   // design RG7
        if (pinned.Count + allRecent.Count == 0)
        {
            menu.Items.Add(new MenuItem { Header = "No groups yet — send an email, or make one with New group", IsEnabled = false });
            return;
        }
        var manage = new MenuItem { Header = "Manage groups" };
        foreach (var g in pinned.Concat(allRecent))
        {
            var group = g;
            var one = new MenuItem { Header = RecipientGroups.DisplayName(group) };
            if (group.Pinned)
            {
                one.Items.Add(Entry("Rename…", () => _ = RenameAsync(group, owner)));
                one.Items.Add(Entry("Unpin", () => Unpin(group)));
            }
            else one.Items.Add(Entry("Pin and name…", () => _ = SaveAsAsync(group, owner, "Pin and name this group")));
            one.Items.Add(Entry("Delete", () => _ = DeleteAsync(group, owner)));
            manage.Items.Add(one);
        }
        menu.Items.Add(manage);
    }

    /// <summary>A menu line; <paramref name="hint"/> (a key, "5 people", "2 days ago") is shown muted after the words.</summary>
    private static MenuItem Entry(string header, Action run, string? hint = null)
    {
        var item = new MenuItem();
        if (string.IsNullOrEmpty(hint)) item.Header = header;
        else
        {
            var words = new TextBlock { Text = header, TextTrimming = Avalonia.Media.TextTrimming.CharacterEllipsis, MaxWidth = 300 };
            var side = new TextBlock { Text = hint, Opacity = 0.6, Margin = new Avalonia.Thickness(24, 0, 0, 0), HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right };
            DockPanel.SetDock(side, Dock.Right);
            item.Header = new DockPanel { Children = { side, words } };
        }
        item.Click += (_, _) => run();
        return item;
    }
}
