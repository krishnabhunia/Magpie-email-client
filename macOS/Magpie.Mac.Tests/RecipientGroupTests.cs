using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Magpie.Core.Mail;
using Magpie.Mac.Services;

namespace Magpie.Mac.Tests;

// The same test class keeps AppServices and Avalonia windows serial with the existing headless fixtures.
public partial class HeadlessTests
{
    /// <summary>Designs RG1–RG5 on the Mac: the ▾ menu, a message started from a group, and sending to the same people.</summary>
    [AvaloniaFact]
    public async Task Mac_starts_a_message_from_a_recipient_group_and_keeps_the_group_when_it_is_sent()
    {
        using var fixture = new MacComposeFixture();
        const string to = "Rahul Sharma <rahul@client.test>, Anita Rao <anita@client.test>";
        var settings = MacGroups.Settings;
        var menu = new MenuFlyout();
        MacGroups.FillMenu(menu, () => { }, null);
        Assert.Equal(4, menu.Items.Count);   // New message, a line, New group… (design RG7), "No groups yet…"
        Assert.Contains(menu.Items.OfType<MenuItem>(), i => !i.IsEnabled);

        var group = Assert.IsType<Magpie.Core.Settings.RecipientGroup>(
            RecipientGroups.Record(settings, fixture.Account.Id, fixture.Account.Email, to, "finance@client.test", "", "Q3 report pack", DateTimeOffset.Now.AddDays(-2)));
        MacGroups.FillMenu(menu, () => { }, null);
        var line = Assert.Single(menu.Items.OfType<MenuItem>(), i => ToolTip.GetTip(i) as string == MacGroups.Tip(group));
        Assert.True(line.IsEnabled);
        var manage = Assert.Single(menu.Items.OfType<MenuItem>(), i => i.Header as string == "Manage groups");
        var actions = Assert.IsType<MenuItem>(Assert.Single(manage.Items));
        Assert.Equal(new[] { "Pin and name…", "Delete" }, actions.Items.OfType<MenuItem>().Select(i => i.Header as string));

        var draft = RecipientGroups.NewDraft(group, fixture.Engine.Accounts);
        draft.Html = "<p><br></p>";
        var (window, vm) = fixture.Open(draft);
        vm.SetGroup(group);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal((group.To, group.Cc, ""), (vm.To, vm.Cc, vm.Subject));
        Assert.Equal(fixture.Account.Id, draft.AccountId);
        Assert.True(vm.HasGroup);
        Assert.Equal("Group: " + RecipientGroups.DisplayName(group), vm.GroupChip);
        Assert.True(window.FindControl<Border>("GroupChip")!.IsEffectivelyVisible);
        Assert.NotNull(window.FindControl<TextBox>("SubjectBox"));

        // The same people: nothing to ask, the email is queued and the group is the one used again.
        vm.Subject = "Q4 plan";
        await vm.SendAsync(DateTimeOffset.UtcNow.AddDays(2));
        Assert.Single(fixture.Engine.Store.GetOutbox());
        var kept = Assert.Single(settings.Groups);
        Assert.Same(group, kept);
        Assert.Equal("Q4 plan", kept.LastSubject);
        // "Email them again" starts from the saved group, with the account the email went from.
        Assert.Same(kept, RecipientGroups.StartFrom(settings, MacGroups.PeopleOf(new Draft { AccountId = fixture.Account.Id, SenderAddress = kept.SenderAddress, To = to, Cc = "finance@client.test" })));
        var other = RecipientGroups.StartFrom(settings, MacGroups.PeopleOf(new Draft { AccountId = "another-account", To = to, Cc = "finance@client.test" }));
        Assert.Equal((kept.Id, "another-account"), (other.Id, other.AccountId));

        var pinned = RecipientGroups.SaveAs(settings, "Q3 review team", kept, DateTimeOffset.Now);
        MacGroups.FillMenu(menu, () => { }, null);
        manage = Assert.Single(menu.Items.OfType<MenuItem>(), i => i.Header as string == "Manage groups");
        actions = Assert.IsType<MenuItem>(Assert.Single(manage.Items));
        Assert.Equal("Q3 review team", actions.Header as string);
        Assert.Equal(new[] { "Rename…", "Unpin", "Delete" }, actions.Items.OfType<MenuItem>().Select(i => i.Header as string));
        Assert.True(pinned.Pinned);
    }
}
