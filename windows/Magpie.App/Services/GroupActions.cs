using System.Windows;
using System.Windows.Controls;
using Magpie.App.Views;
using Magpie.Core;
using Magpie.Core.Mail;
using Magpie.Core.Models;
using Magpie.Core.Settings;

namespace Magpie.App.Services;

/// <summary>
/// Designs RG1–RG5 on Windows: what the five places in the main window do with a recipient group — start a new
/// email, save, pin, rename, edit, delete — and the menu under New message ▾.
/// </summary>
public static class GroupActions
{
    private static MailEngine E => AppServices.Engine;
    public static RecipientGroupSettings Settings => E.Config.RecipientGroups ??= new();

    /// <summary>A new email to the group's people: subject and text empty, signature kept (RG3).</summary>
    public static void NewEmail(RecipientGroup group) => ComposeWindow.OpenForGroup(group);

    /// <summary>The saved group with exactly these people, else <paramref name="people"/> itself (not saved).</summary>
    public static RecipientGroup Known(RecipientGroup people) => RecipientGroups.Known(Settings, people);

    /// <summary>A new email to these people from the account they were written to from (see <see cref="RecipientGroups.StartFrom"/>).</summary>
    public static void NewEmailTo(RecipientGroup people) => NewEmail(RecipientGroups.StartFrom(Settings, people));

    /// <summary>"New email to same people" for an email you sent (RG2, RG5).</summary>
    public static void SamePeople(MessageRow sent) => NewEmailTo(RecipientGroups.FromMessage(sent));

    /// <summary>"Save recipients as group…" / "Pin and name…": asks the name (and lets the people be changed), then pins.</summary>
    public static RecipientGroup? SaveAs(Window? owner, RecipientGroup people, string title = "Save recipients as a group")
    {
        var s = Settings;
        var start = people.Clone();
        var existing = Known(people);
        start.Name = existing.Pinned ? existing.Name : RecipientGroups.FreeName(s, SuggestName(people));
        // The people can be changed in the dialog, so the name check looks at the people as they are then.
        var edited = GroupDialogs.Edit(owner, title, start, "Save group", g => RecipientGroups.SaveProblem(s, g.Name, g.To, g.Cc, g.Bcc));
        if (edited == null) return null;
        var saved = RecipientGroups.SaveAs(s, edited.Name, edited, DateTimeOffset.Now);
        E.SaveRecipientGroups();
        return saved;
    }

    /// <summary>
    /// Design RG7: "New group…" — the group window, empty (or with <paramref name="to"/> filled: "New group from
    /// selected"). The group is pinned at once; "Save and write email" also opens a blank email to it.
    /// </summary>
    /// <summary><paramref name="undo"/> is what Undo has to do: remove the group — or, when these people already were a
    /// group (which the save renamed or pinned), put that group back as it was.</summary>
    public static RecipientGroup? NewGroup(Window? owner, string to, out Action? undo)
    {
        undo = null;
        var s = Settings;
        var start = RecipientGroups.Blank(E.Accounts);
        start.To = to;
        var (edited, write) = GroupDialogs.EditFull(owner, RecipientGroups.NewGroupTitle, start, "Save group",
            g => RecipientGroups.SaveProblem(s, g.Name, g.To, g.Cc, g.Bcc), "Save and write email");
        if (edited == null) return null;
        var before = RecipientGroups.Twins(s, edited);
        var saved = RecipientGroups.SaveAs(s, edited.Name, edited, DateTimeOffset.Now);
        saved.AccountId = edited.AccountId;
        saved.SenderAddress = edited.SenderAddress;
        saved.AskOnChange = edited.AskOnChange;
        E.SaveRecipientGroups();
        undo = () =>
        {
            RecipientGroups.UndoSave(Settings, saved.Id, before);
            E.SaveRecipientGroups();
        };
        if (write) NewEmail(saved);
        return saved;
    }

    /// <summary>The icon of a group line, or null when Settings says only "Save recipients as group…" has one (RG6).</summary>
    public static string? LineIcon(RecipientGroup g) => !Settings.IconsEverywhere ? null : g.Pinned ? RecipientGroups.SaveIcon(Settings) : RecipientGroups.GroupIcon;

    private static string SuggestName(RecipientGroup people) =>
        string.IsNullOrWhiteSpace(people.LastSubject) ? RecipientGroups.DisplayName(people) : people.LastSubject.Trim();

    /// <summary>RG2 "Edit" / "Rename": the name and people of a pinned group.</summary>
    public static void Edit(Window? owner, RecipientGroup group)
    {
        var s = Settings;
        var edited = GroupDialogs.Edit(owner, "Edit group", group, "Save", g => RecipientGroups.EditProblem(s, group, g.Name, g.To, g.Cc, g.Bcc));
        if (edited == null || RecipientGroups.Find(s, group.Id) is not { } live) return;
        live.Name = edited.Name;
        live.To = edited.To;
        live.Cc = edited.Cc;
        live.Bcc = edited.Bcc;
        live.AskOnChange = edited.AskOnChange;
        if (edited.AccountId != live.AccountId) { live.AccountId = edited.AccountId; live.SenderAddress = edited.SenderAddress; }
        live.Pinned = true;
        E.SaveRecipientGroups();
    }

    public static void Unpin(RecipientGroup group)
    {
        if (RecipientGroups.Find(Settings, group.Id) is not { } live) return;
        RecipientGroups.Unpin(Settings, live);
        E.SaveRecipientGroups();
    }

    public static void Delete(Window? owner, RecipientGroup group)
    {
        if (group.Pinned && !Ui.Confirm("Delete group", $"Delete the group “{group.Name}”? Your emails and contacts are not touched.", owner)) return;
        if (RecipientGroups.Delete(Settings, group.Id)) E.SaveRecipientGroups();
    }

    /// <summary>
    /// The menu under New message ▾ (RG2, RG5 place 1; icons RG6): New message, pinned groups, recent ones,
    /// New group… (RG7) and Manage groups….
    /// </summary>
    public static void FillMenu(ContextMenu menu, Action newMessage, Action manage, Action? newGroup = null)
    {
        menu.Items.Clear();
        menu.Items.Add(ReaderActions.IconItem("New message", "compose", newMessage, "Ctrl+N"));
        var s = Settings;
        var icons = s.IconsEverywhere;
        MenuItem Line(string header, string icon, Action run, string? hint = null) => icons ? ReaderActions.IconItem(header, icon, run, hint) : ReaderMenus.Item(header, run, hint);
        var now = DateTimeOffset.Now;
        var pinned = RecipientGroups.Pinned(s);
        var recent = RecipientGroups.Recent(s);
        void Section(string heading, IReadOnlyList<RecipientGroup> groups, bool showAgo)
        {
            if (groups.Count == 0) return;
            menu.Items.Add(new Separator());
            menu.Items.Add(new MenuItem { Header = heading.ToUpperInvariant(), IsEnabled = false, FontSize = 11, FontWeight = FontWeights.SemiBold });
            foreach (var g in groups)
            {
                var group = g;
                var item = Line(RecipientGroups.DisplayName(group), LineIcon(group) ?? RecipientGroups.GroupIcon, () => NewEmail(group), showAgo ? RecipientGroups.Ago(group.LastUsed, now) : RecipientGroups.CountText(group));
                item.ToolTip = Tip(group);
                menu.Items.Add(item);
            }
        }
        Section(RecipientGroups.PinnedHeading, pinned, showAgo: false);
        Section(RecipientGroups.RecentHeading, recent.Take(8).ToList(), showAgo: true);
        if (pinned.Count + recent.Count == 0)
        {
            menu.Items.Add(new Separator());
            menu.Items.Add(new MenuItem { Header = "No groups yet — send an email to two or more people, or make one here", IsEnabled = false });
        }
        menu.Items.Add(new Separator());
        if (newGroup != null) menu.Items.Add(Line(RecipientGroups.NewGroupWords, RecipientGroups.NewGroupIcon, newGroup));
        menu.Items.Add(Line(RecipientGroups.ManageWords, RecipientGroups.GroupIcon, manage));
    }

    /// <summary>Every person of the group, field by field (tooltips and the Contacts page).</summary>
    public static string Tip(RecipientGroup g)
    {
        var lines = new List<string>();
        if (g.To.Length > 0) lines.Add("To: " + g.To);
        if (g.Cc.Length > 0) lines.Add("Cc: " + g.Cc);
        if (g.Bcc.Length > 0) lines.Add("Bcc: " + g.Bcc);
        if (!g.Pinned && g.LastSubject.Length > 0) lines.Add("From “" + g.LastSubject + "”");
        return string.Join("\n", lines);
    }
}
