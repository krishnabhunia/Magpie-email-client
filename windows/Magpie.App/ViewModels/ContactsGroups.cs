using System.Collections.ObjectModel;
using Magpie.App.Services;
using Magpie.Core.Mail;
using Magpie.Core.Settings;

namespace Magpie.App.ViewModels;

/// <summary>One recipient group on Contacts › Groups (design RG2).</summary>
public sealed class EmailGroupItem
{
    public required RecipientGroup Group { get; init; }
    public string Name => RecipientGroups.DisplayName(Group);
    public bool IsPinned => Group.Pinned;
    public bool IsRecent => !Group.Pinned;
    public string Badge => Group.Pinned ? "Pinned" : "Recent";
    /// <summary>"To 2 · Cc 2 · Bcc 1 · from krishna@gmail.com"</summary>
    public string Summary { get; init; } = "";
    /// <summary>"Last used today" for a pinned group; "From "Q3 report pack" · today" for a recent one.</summary>
    public string Detail { get; init; } = "";
    public string Tip => GroupActions.Tip(Group);
    /// <summary>Design RG6: the group's icon, when Settings shows icons on every group line.</summary>
    public string IconKey => GroupActions.LineIcon(Group) ?? "";
    public bool ShowIcon => IconKey.Length > 0;
    public string NewEmailName => "New email to " + Name;
}

/// <summary>Design RG2 / RG5 (place 4): the Groups tab of Contacts lists the recipient groups above Google's contact groups.</summary>
public partial class ContactsViewModel
{
    public ObservableCollection<EmailGroupItem> EmailGroups { get; } = new();
    public bool ShowEmailGroups => Tab == "groups";
    public bool NoEmailGroups => EmailGroups.Count == 0;
    public string NoEmailGroupsText => Search.Trim().Length > 0 ? "No group matches." : RecipientGroups.NothingYet;
    private bool _groupsHooked;

    // ── design RG7 B: tick boxes on the Contacts list → "New group from selected" (a setting, off by default) ──

    private readonly HashSet<string> _ticked = new(StringComparer.OrdinalIgnoreCase);
    public bool TickBoxes => GroupActions.Settings.ContactTickBoxes;
    public int TickedCount => _ticked.Count;
    public bool HasTicked => TickBoxes && _ticked.Count > 0;
    public string TickedText => _ticked.Count == 1 ? "1 selected" : _ticked.Count + " selected";
    public bool IsTicked(string email) => _ticked.Contains(email);

    public void SetTicked(string email, bool on)
    {
        if (string.IsNullOrWhiteSpace(email)) return;
        if (on) _ticked.Add(email); else _ticked.Remove(email);
        TicksChanged();
    }

    public void ClearTicks()
    {
        _ticked.Clear();
        foreach (var item in Items) item.RefreshTick();
        TicksChanged();
    }

    private void TicksChanged()
    {
        OnPropertyChanged(nameof(TickedCount));
        OnPropertyChanged(nameof(HasTicked));
        OnPropertyChanged(nameof(TickedText));
    }

    /// <summary>The ticked people as a To line, by name, for the New group window.</summary>
    public string TickedToLine()
    {
        var known = _entries.Concat(Items.Where(i => i.Entry != null).Select(i => i.Entry!)).Where(e => _ticked.Contains(e.Email))
            .GroupBy(e => e.Email, StringComparer.OrdinalIgnoreCase).Select(g => g.First()).OrderBy(e => e.Name, StringComparer.CurrentCultureIgnoreCase);
        return RecipientGroups.ToLine(known.Select(e => (e.Name, e.Email)));
    }

    /// <summary>Settings changed: the tick boxes come or go, and the group icons follow the chosen style.</summary>
    public void RefreshGroupOptions()
    {
        if (!TickBoxes) _ticked.Clear();
        OnPropertyChanged(nameof(TickBoxes));
        TicksChanged();
        BuildList(Selected?.Entry?.Key);
    }

    /// <summary>Fills <see cref="EmailGroups"/>: pinned by name, then recent by last use; the search box filters names and addresses.</summary>
    public void BuildEmailGroups()
    {
        if (!_groupsHooked)
        {
            _groupsHooked = true;
            AppServices.Engine.RecipientGroupsChanged += () => Ui.Post(BuildEmailGroups);
            AppServices.Engine.Settings.Changed += () => Ui.Post(RefreshGroupOptions);   // designs RG6 / RG7 B: icons and tick boxes follow Settings
        }
        var s = GroupActions.Settings;
        var now = DateTimeOffset.Now;
        var q = Search.Trim();
        bool Matches(RecipientGroup g) => q.Length == 0 || (g.Name + " " + g.To + " " + g.Cc + " " + g.Bcc + " " + g.LastSubject).Contains(q, StringComparison.CurrentCultureIgnoreCase);
        EmailGroups.Clear();
        foreach (var g in RecipientGroups.Pinned(s).Concat(RecipientGroups.Recent(s)).Where(Matches))
        {
            var from = AppServices.Engine.AccountById(g.AccountId)?.Email;
            var ago = RecipientGroups.Ago(g.LastUsed, now);
            EmailGroups.Add(new EmailGroupItem
            {
                Group = g,
                Summary = RecipientGroups.Summary(g) + (string.IsNullOrEmpty(from) ? "" : " · from " + from),
                Detail = g.Pinned
                    ? (ago.Length > 0 ? "Last used " + (ago is "today" or "yesterday" ? ago : ago + " ago") : "Not used yet")
                    : (g.LastSubject.Length > 0 ? $"From “{g.LastSubject}”" : "Recent") + (ago.Length > 0 ? " · " + (ago is "today" or "yesterday" ? ago : ago + " ago") : ""),
            });
        }
        OnPropertyChanged(nameof(ShowEmailGroups));
        OnPropertyChanged(nameof(NoEmailGroups));
        OnPropertyChanged(nameof(NoEmailGroupsText));
    }
}
