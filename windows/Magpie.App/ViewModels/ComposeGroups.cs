using System.Windows;
using Magpie.App.Services;
using Magpie.App.Views;
using Magpie.Core.Mail;
using Magpie.Core.Models;
using Magpie.Core.Settings;

namespace Magpie.App.ViewModels;

/// <summary>Designs RG3 / RG4: a message started from a recipient group — its chip, and the question when the people changed.</summary>
public partial class ComposeViewModel
{
    /// <summary>The group this message was started from (New message ▾, Contacts › Groups, Same people); null otherwise.</summary>
    public RecipientGroup? Group { get; private set; }
    public bool HasGroup => Group != null;
    public string GroupChip => Group == null ? "" : "Group: " + RecipientGroups.DisplayName(Group);
    public string GroupTip => Group == null ? "" : GroupActions.Tip(Group);
    private bool _groupAsked;

    public void SetGroup(RecipientGroup group)
    {
        Group = group;
        OnPropertyChanged(nameof(Group));
        OnPropertyChanged(nameof(HasGroup));
        OnPropertyChanged(nameof(GroupChip));
        OnPropertyChanged(nameof(GroupTip));
    }

    /// <summary>
    /// Design RG4 C: asked once, at Send (and when the window closes as a draft), when the recipients differ from a
    /// saved group this message was started from. The email goes out whatever the answer.
    /// </summary>
    public void AskAboutGroupChanges(string to, string cc, string bcc)
    {
        var owner = Application.Current.Windows.OfType<ComposeWindow>().FirstOrDefault(w => ReferenceEquals(w.DataContext, this));
        if (_groupAsked || Group == null) return;
        try
        {
            var s = GroupActions.Settings;
            // Only a group that is saved (pinned or recent) and still there; a one-off "same people" has nothing to update.
            if (RecipientGroups.Find(s, Group.Id) is not { } saved || !saved.AskOnChange) return;
            var changes = RecipientGroups.Compare(saved, to, cc, bcc);
            if (!changes.Any) return;
            _groupAsked = true;
            var (answer, dontAsk) = GroupDialogs.AskChanges(owner, saved, changes);
            if (dontAsk) saved.AskOnChange = false;
            if (answer == GroupChangeAnswer.Update) RecipientGroups.Update(saved, to, cc, bcc);
            else if (answer == GroupChangeAnswer.SaveAsNew)
            {
                var people = new RecipientGroup { AccountId = From?.Id ?? saved.AccountId, SenderAddress = SelectedSender?.Address ?? "", To = to, Cc = cc, Bcc = bcc, LastSubject = Subject };
                if (GroupActions.SaveAs(owner, people, "Save as a new group") is { } created) SetGroup(created);
            }
            if (dontAsk || answer == GroupChangeAnswer.Update) AppServices.Engine.SaveRecipientGroups();
        }
        catch (Exception ex) { Magpie.Core.Log.Error("recipient groups: ask about changes", ex); }
    }

    /// <summary>The same question when the window closes and the message is kept as a draft.</summary>
    public void AskAboutGroupChangesNow() => AskAboutGroupChanges(To, Cc, Bcc);

    /// <summary>The people of the message just queued, for "Email them again" on the Sent bar (RG1, RG5 place 5).</summary>
    private static RecipientGroup PeopleOf(Draft d) =>
        new() { AccountId = d.AccountId, SenderAddress = d.SenderAddress, To = RecipientGroups.Clean(d.To), Cc = RecipientGroups.Clean(d.Cc), Bcc = RecipientGroups.Clean(d.Bcc), LastSubject = d.Subject };
}
