using Magpie.Core.Mail;
using Magpie.Core.Settings;
using Magpie.Mac.Services;

namespace Magpie.Mac.ViewModels;

/// <summary>Designs RG3 / RG4 on the Mac: a message started from a recipient group — its line, and the question when the people changed.</summary>
public sealed partial class ComposeViewModel
{
    /// <summary>The group this message was started from (New message ▾, Same people, Email them again); null otherwise.</summary>
    public RecipientGroup? Group { get; private set; }
    public bool HasGroup => Group != null;
    public string GroupChip => Group == null ? "" : "Group: " + RecipientGroups.DisplayName(Group);
    public string GroupTip => Group == null ? "" : MacGroups.Tip(Group);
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
    /// Design RG4 C: asked once, at Send (and when the message is kept as a draft on closing), when the recipients
    /// differ from a saved group this message was started from. The email goes out whatever the answer.
    /// </summary>
    public async Task AskAboutGroupChangesAsync(string to, string cc, string bcc)
    {
        if (_groupAsked || Group == null) return;
        try
        {
            var s = MacGroups.Settings;
            // Only a group that is saved (pinned or recent) and still there; a one-off "same people" has nothing to update.
            if (RecipientGroups.Find(s, Group.Id) is not { } saved || !saved.AskOnChange) return;
            var changes = RecipientGroups.Compare(saved, to, cc, bcc);
            if (!changes.Any) return;
            _groupAsked = true;
            var update = RecipientGroups.UpdateButton(saved);
            const string asNew = "Save as new group…";
            var buttons = saved.Pinned ? new[] { "Don't save", asNew, update } : new[] { "Don't save", asNew };
            var text = string.Join("\n", changes.Lines().Select(l => $"{l.Kind}: {l.Text}")) + "\n\nThe email is sent whatever you choose.";
            var (answer, dontAsk) = await Dialogs.AskWithCheck(RecipientGroups.ChangeQuestion(saved), text, buttons, saved.Pinned ? "Don't ask again for this group" : null);
            if (dontAsk) saved.AskOnChange = false;
            if (answer == update && saved.Pinned) RecipientGroups.Update(saved, to, cc, bcc);
            else if (answer == asNew)
            {
                var people = new RecipientGroup { AccountId = From?.Id ?? saved.AccountId, SenderAddress = SelectedSender?.Address ?? "", To = RecipientGroups.Clean(to), Cc = RecipientGroups.Clean(cc), Bcc = RecipientGroups.Clean(bcc), LastSubject = Subject };
                if (await MacGroups.SaveAsAsync(people, null, "Save as a new group") is { } created) SetGroup(created);
            }
            if (dontAsk || (answer == update && saved.Pinned)) AppServices.Engine.SaveRecipientGroups();
        }
        catch (Exception ex) { Magpie.Core.Log.Error("recipient groups: ask about changes", ex); }
    }
}
