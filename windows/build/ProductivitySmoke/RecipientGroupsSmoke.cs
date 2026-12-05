using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using Magpie.App.Services;
using Magpie.App.ViewModels;
using Magpie.App.Views;
using Magpie.Core;
using Magpie.Core.Mail;
using Magpie.Core.Models;

namespace ProductivitySmoke;

internal static partial class Program
{
    /// <summary>
    /// Designs RG1–RG5 (24.0.0): "Email the same people again" in the real WPF windows — the menu under New message ▾,
    /// a compose window started from a group (people filled, subject empty, its chip), and Contacts → Groups. No email
    /// is sent and no dialog is opened; the rules themselves are Core's (Release2400Tests).
    /// </summary>
    private static void CheckRecipientGroups(MainViewModel vm, MailEngine engine)
    {
        const string to = "Rahul Sharma <rahul@client.test>, Anita Rao <anita@client.test>";
        const string cc = "finance@client.test";
        var settings = GroupActions.Settings;
        settings.Groups.Clear();
        var now = DateTimeOffset.Now;
        ComposeWindow? compose = null;
        try
        {
            var menu = new ContextMenu();
            GroupActions.FillMenu(menu, () => { }, () => { });
            Assert(menu.Items.OfType<MenuItem>().Count(i => i.IsEnabled) == 2 && menu.Items.OfType<MenuItem>().Any(i => !i.IsEnabled),
                "With no groups the New message menu has New message, a line saying so, and Manage groups");

            Assert(RecipientGroups.Record(settings, "A", "me@example.test", "solo@client.test", "", "", "Just one", now) == null && settings.Groups.Count == 0,
                "An email to one person is not kept as a group");
            var recent = RecipientGroups.Record(settings, "A", "me@example.test", to, cc, "", "Q3 report pack", now);
            engine.SaveRecipientGroups();
            Assert(recent is { Pinned: false } && settings.Groups.Count == 1, "An email to several people is kept as a recent group");

            GroupActions.FillMenu(menu, () => { }, () => { });
            var line = menu.Items.OfType<MenuItem>().FirstOrDefault(i => i.IsEnabled && i.ToolTip as string == GroupActions.Tip(recent!));
            Assert(line != null && line.Header as string == RecipientGroups.DisplayName(recent!), "The recent group is one line of the New message menu, with its people as the tooltip");

            // What ComposeWindow.OpenForGroup builds, without showing the window (no editor in this check).
            var draft = RecipientGroups.NewDraft(recent!, engine.Accounts);
            draft.Html = "<p><br></p>" + Composer.SignatureHtml(engine.AccountById(draft.AccountId), reply: false);
            compose = new ComposeWindow(draft, null);
            var cvm = (ComposeViewModel)compose.DataContext;
            cvm.SetGroup(recent!);
            Flush(compose);
            Assert(cvm.To == recent!.To && cvm.Cc == recent.Cc && cvm.Subject == "" && draft.AccountId == "A",
                "A message for a group has its To and Cc and the same account, and an empty subject");
            Assert(cvm.HasGroup && cvm.GroupChip == "Group: " + RecipientGroups.DisplayName(recent)
                && compose.FindName("GroupChip") is FrameworkElement { Visibility: Visibility.Visible } && compose.FindName("SubjectBox") is TextBox,
                "The compose window shows which group it was started from (" + cvm.GroupChip + ")");
            cvm.Cc = "";
            Assert(RecipientGroups.Compare(recent, cvm.To, cvm.Cc, cvm.Bcc) is { Any: true } changed && changed.Removed.Count == 1,
                "Taking someone off is seen as a change to the group");

            vm.ShowGroups();
            Assert(vm.IsContactsView && vm.People.ShowEmailGroups && vm.People.EmailGroups.Count == 1 && vm.People.EmailGroups[0] is { IsRecent: true, Badge: "Recent" },
                "Manage groups opens Contacts on Groups with the recent group as a card");
            var page = new ContactsView { DataContext = vm.People };
            Assert(page.FindName("EmailGroupsPanel") is FrameworkElement { Visibility: Visibility.Visible } && page.FindName("EmailGroupList") is ItemsControl,
                "The Contacts page has the email groups above the list");

            var pinned = RecipientGroups.SaveAs(settings, "Q3 review team", recent, now);
            engine.SaveRecipientGroups();
            PumpUntil(() => vm.People.EmailGroups.Count == 1 && vm.People.EmailGroups[0].IsPinned);
            Assert(pinned.Pinned && settings.Groups.Count == 1 && vm.People.EmailGroups[0].Name == "Q3 review team",
                "Pin and name turns the recent group into the pinned one, and the page follows");
            var sent = new MessageRow { AccountId = "A", FromAddress = "me@example.test", To = to, Cc = cc, Subject = "Q3 report pack" };
            Assert(ReferenceEquals(GroupActions.Known(RecipientGroups.FromMessage(sent)), pinned), "Same people on an email you sent finds the saved group");
            vm.People.Search = "nobody-here";
            Assert(vm.People.EmailGroups.Count == 0 && vm.People.NoEmailGroupsText == "No group matches.", "The Contacts search box filters the groups");
            vm.People.Search = "";
        }
        finally
        {
            if (compose != null)
            {
                typeof(ComposeWindow).GetField("_forceClose", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(compose, true);
                compose.Close();
                ((ComposeViewModel)compose.DataContext).Detach();
            }
            settings.Groups.Clear();
            engine.SaveRecipientGroups();
            vm.People.Tab = "all";
            vm.NavigateCommand.Execute(vm.Smart.First(n => n.Kind == NavKind.Inbox));
        }
    }
}
