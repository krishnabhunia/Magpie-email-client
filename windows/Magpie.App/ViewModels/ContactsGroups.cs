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

    /// <summary>Fills <see cref="EmailGroups"/>: pinned by name, then recent by last use; the search box filters names and addresses.</summary>
    public void BuildEmailGroups()
    {
        if (!_groupsHooked)
        {
            _groupsHooked = true;
            AppServices.Engine.RecipientGroupsChanged += () => Ui.Post(BuildEmailGroups);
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
