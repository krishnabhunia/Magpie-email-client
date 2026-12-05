using Magpie.Core;
using Magpie.Core.Mail;
using Magpie.Core.Models;
using Magpie.Core.Settings;

namespace Magpie.Core.Tests;

/// <summary>Designs RG1–RG5: "Email the same people again" — recipients of sent emails kept as groups.</summary>
public class Release2400Tests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 12, 0, 0, TimeSpan.FromHours(5.5));
    private const string To = "Rahul Mehta <rahul@client.com>, Anita Rao <anita@client.com>";
    private const string Cc = "cfo@client.com, Priya S <priya@client.com>";
    private const string Bcc = "me@krishna.dev";

    private static RecipientGroup? Record(RecipientGroupSettings s, string to, string cc = "", string bcc = "", string subject = "s", DateTimeOffset? at = null) =>
        RecipientGroups.Record(s, "acc", "", to, cc, bcc, subject, at ?? Now);

    // ── RG1 A: saved automatically ──

    [Fact]
    public void An_email_to_two_or_more_people_becomes_a_recent_group()
    {
        var s = new RecipientGroupSettings();
        Assert.Null(Record(s, "rahul@client.com"));
        Assert.Empty(s.Groups);
        var g = Record(s, To, Cc, Bcc, "Q3 report pack");
        Assert.NotNull(g);
        Assert.False(g!.Pinned);
        Assert.Equal(5, RecipientGroups.Count(g));
        Assert.Equal("Rahul, Anita +3", RecipientGroups.DisplayName(g));
        Assert.Equal("To 2 · Cc 2 · Bcc 1", RecipientGroups.Summary(g));
        Assert.Equal("5 people", RecipientGroups.CountText(g));
        Assert.Equal("Q3 report pack", g.LastSubject);
        Assert.Equal("acc", g.AccountId);
    }

    [Fact]
    public void The_same_people_again_are_one_group_whatever_the_order_or_spelling()
    {
        var s = new RecipientGroupSettings();
        var first = Record(s, To, Cc, Bcc, "one", Now.AddDays(-2));
        var again = Record(s, "ANITA@client.com; rahul@client.com", "Priya <priya@client.com>, cfo@client.com", Bcc, "two");
        Assert.Same(first, again);
        Assert.Single(s.Groups);
        Assert.Equal(Now, first!.LastUsed);
        Assert.Equal("two", first.LastSubject);
        // The same addresses in other fields are different people-in-places: a group of its own.
        Record(s, To + ", cfo@client.com", "priya@client.com", Bcc);
        Assert.Equal(2, s.Groups.Count);
    }

    [Fact]
    public void Only_the_newest_twenty_recent_groups_are_kept_and_pinned_ones_stay()
    {
        var s = new RecipientGroupSettings();
        var pinned = RecipientGroups.SaveAs(s, "Family", new RecipientGroup { To = "ma@home.in, baba@home.in" }, Now.AddYears(-1));
        for (var i = 0; i < 30; i++) Record(s, $"a{i}@x.com, b{i}@x.com", at: Now.AddMinutes(i));
        Assert.Equal(RecipientGroupSettings.MaxRecent, RecipientGroups.Recent(s).Count);
        Assert.Equal("a29@x.com, b29@x.com", RecipientGroups.Recent(s)[0].To);
        Assert.DoesNotContain(s.Groups, g => g.To.StartsWith("a9@"));
        Assert.Contains(pinned, s.Groups);
        Assert.Equal(new[] { "Family" }, RecipientGroups.Pinned(s).Select(g => g.Name));
    }

    [Fact]
    public void The_switch_stops_new_recent_groups_but_pinned_groups_are_still_marked_as_used()
    {
        var s = new RecipientGroupSettings { KeepRecent = false };
        Assert.Null(Record(s, To, Cc));
        var pinned = RecipientGroups.SaveAs(s, "Q3 board", new RecipientGroup { To = To, Cc = Cc }, Now.AddDays(-9));
        Assert.Same(pinned, Record(s, To, Cc, subject: "again"));
        Assert.Equal(Now, pinned.LastUsed);
        Assert.Single(s.Groups);
    }

    // ── pinning, naming ──

    [Fact]
    public void Pinning_a_recent_group_names_it_without_leaving_a_twin()
    {
        var s = new RecipientGroupSettings();
        var recent = Record(s, To, Cc, Bcc)!;
        var pinned = RecipientGroups.SaveAs(s, "  Q3 board ", recent, Now);
        Assert.Same(recent, pinned);
        Assert.True(pinned.Pinned);
        Assert.Equal("Q3 board", RecipientGroups.DisplayName(pinned));
        Assert.Single(s.Groups);
        Assert.Throws<ArgumentException>(() => RecipientGroups.SaveAs(s, " ", recent, Now));
        Assert.Equal("q3 BOARD (2)", RecipientGroups.FreeName(s, "q3 BOARD"));   // names differ by more than letter case
        Assert.Equal("Q3 board", RecipientGroups.FreeName(s, "Q3 board", exceptId: pinned.Id));
        RecipientGroups.Unpin(s, pinned);
        Assert.False(pinned.Pinned);
        Assert.Equal("Rahul, Anita +3", RecipientGroups.DisplayName(pinned));
        Assert.True(RecipientGroups.Delete(s, pinned.Id));
        Assert.Empty(s.Groups);
    }

    [Fact]
    public void The_edit_window_says_what_is_wrong()
    {
        var s = new RecipientGroupSettings();
        var g = RecipientGroups.SaveAs(s, "Family", new RecipientGroup { To = "ma@home.in, baba@home.in" }, Now);
        Assert.Equal("Give the group a name.", RecipientGroups.Problem(s, " ", To, "", ""));
        Assert.Equal("Another group already has this name.", RecipientGroups.Problem(s, "family", To, "", ""));
        Assert.Equal("", RecipientGroups.Problem(s, "family", To, "", "", exceptId: g.Id));
        Assert.StartsWith("Not an email address:", RecipientGroups.Problem(s, "New", "rahul@client.com, not-an-address", "", ""));
        Assert.Equal("Add at least one person.", RecipientGroups.Problem(s, "New", "", "", ""));
        Assert.Equal("", RecipientGroups.Problem(s, "New", To, Cc, Bcc));
    }

    // ── RG2 / RG3: the new email ──

    [Fact]
    public void The_new_email_has_the_same_people_and_nothing_else()
    {
        var accounts = new List<Account>
        {
            new() { Id = "a1", Email = "krishna@gmail.com" },
            new() { Id = "a2", Email = "k@work.in" },
        };
        var g = new RecipientGroup { AccountId = "a2", SenderAddress = "alias@work.in", To = To, Cc = Cc, Bcc = Bcc, LastSubject = "Q3 report pack" };
        var d = RecipientGroups.NewDraft(g, accounts);
        Assert.Equal(("a2", "alias@work.in", To, Cc, Bcc), (d.AccountId, d.SenderAddress, d.To, d.Cc, d.Bcc));
        Assert.Equal("", d.Subject);
        Assert.Equal(ComposeMode.New, d.Mode);
        Assert.Empty(d.AttachmentPaths);
        // The group's account was removed or switched off: the first account that can send, without the old alias.
        accounts[1].Enabled = false;
        var other = RecipientGroups.NewDraft(g, accounts);
        Assert.Equal(("a1", ""), (other.AccountId, other.SenderAddress));
    }

    [Fact]
    public void An_email_you_sent_gives_its_people_as_they_were()
    {
        var sent = new MessageRow
        {
            AccountId = "a1", FromAddress = "krishna@gmail.com", To = To + ", rahul@client.com", Cc = Cc, Bcc = Bcc,
            Subject = "Q3 report pack", Date = Now.AddDays(-40),
        };
        var g = RecipientGroups.FromMessage(sent);
        // Each person once, written the way Reply all writes them.
        Assert.Equal(Composer.FormatList(Composer.ParseAddresses(To)), g.To);
        Assert.Equal((Composer.FormatList(Composer.ParseAddresses(Cc)), Bcc, "a1"), (g.Cc, g.Bcc, g.AccountId));
        Assert.Equal(new[] { "rahul@client.com", "anita@client.com" }, Composer.ParseAddresses(g.To).Mailboxes.Select(m => m.Address));
        Assert.Equal(RecipientGroups.Key(To, Cc, Bcc), RecipientGroups.Key(g));
    }

    // ── RG4: the people changed ──

    [Fact]
    public void Changes_list_who_was_added_removed_and_moved()
    {
        var g = new RecipientGroup { Name = "Q3 board", Pinned = true, To = To, Cc = Cc, Bcc = Bcc };
        Assert.False(RecipientGroups.Compare(g, "anita@client.com, Rahul <RAHUL@client.com>", Cc, Bcc).Any);
        var changes = RecipientGroups.Compare(g, To + ", vikram@client.com, cfo@client.com", "legal@client.com", Bcc);
        Assert.Equal(new[] { "vikram@client.com", "legal@client.com" }, changes.Added.Select(c => c.Address));
        Assert.Equal(new[] { "priya@client.com" }, changes.Removed.Select(c => c.Address));
        var moved = Assert.Single(changes.Moved);
        Assert.Equal(("cfo@client.com", "Cc", "To"), (moved.Address, moved.WasField, moved.Field));
        Assert.Equal(new[]
        {
            ("Added", "vikram@client.com (To) · legal@client.com (Cc)"),
            ("Removed", "priya@client.com (Cc)"),
            ("Moved", "cfo@client.com: Cc → To"),
        }, changes.Lines());
        Assert.Equal("Save the changed recipients to “Q3 board”?", RecipientGroups.ChangeQuestion(g));
        Assert.Equal("Update “Q3 board”", RecipientGroups.UpdateButton(g));
        RecipientGroups.Update(g, To + ", vikram@client.com", "", "");
        Assert.Equal(3, RecipientGroups.Count(g));
        Assert.Equal("", g.Bcc);
    }

    // ── words, settings ──

    [Fact]
    public void Last_used_reads_as_plain_words()
    {
        Assert.Equal("today", RecipientGroups.Ago(Now.AddHours(-3), Now));
        Assert.Equal("yesterday", RecipientGroups.Ago(Now.AddDays(-1), Now));
        Assert.Equal("2 days", RecipientGroups.Ago(Now.AddDays(-2), Now));
        Assert.Equal("3 weeks", RecipientGroups.Ago(Now.AddDays(-21), Now));
        Assert.Equal("4 months", RecipientGroups.Ago(Now.AddDays(-120), Now));
        Assert.Equal("", RecipientGroups.Ago(default, Now));
    }

    [Fact]
    public void Old_settings_load_and_broken_groups_are_tidied()
    {
        var old = System.Text.Json.JsonSerializer.Deserialize<AppSettings>("{\"SchemaVersion\":1}")!;
        Assert.NotNull(old.RecipientGroups);
        Assert.True(old.RecipientGroups.KeepRecent);
        var s = new RecipientGroupSettings
        {
            Groups =
            {
                new RecipientGroup { Id = "x", To = To },
                new RecipientGroup { Id = "x", To = Cc, Pinned = true, Name = "  " },
                new RecipientGroup { Id = "y" },
            },
        };
        s.Normalise();
        Assert.Equal(2, s.Groups.Count);
        Assert.Equal(2, s.Groups.Select(g => g.Id).Distinct().Count());
        Assert.DoesNotContain(s.Groups, g => g.Pinned);   // a pinned group without a name is a recent one
    }

    [Fact]
    public void Same_people_is_a_toolbar_button_shown_by_default()
    {
        Assert.Contains("samepeople", Appearance.ToolbarIds);
        Assert.True(Appearance.DefaultToolbar().Single(b => b.Id == "samepeople").Visible);
        // A toolbar saved by an older version gets the button switched on, like New window.
        var saved = new Appearance { Toolbar = new List<ToolbarButton> { new() { Id = "archive", Visible = true }, new() { Id = "forward", Visible = false } } };
        saved.Normalise();
        Assert.True(saved.Toolbar.Single(b => b.Id == "samepeople").Visible);
        Assert.False(saved.Toolbar.Single(b => b.Id == "forward").Visible);
    }

    // ── review findings on PR #170 ──

    [Fact]
    public void Same_people_keeps_the_account_of_the_email_not_the_groups()
    {
        var s = new RecipientGroupSettings();
        var saved = RecipientGroups.Record(s, "personal", "me@home.test", To, Cc, Bcc, "Dinner", Now)!;
        // The same people were also written to from the work account: that email starts a work email.
        var work = RecipientGroups.FromMessage(new MessageRow { AccountId = "work", FromAddress = "me@work.test", To = To, Cc = Cc, Bcc = Bcc, Subject = "Budget" });
        var start = RecipientGroups.StartFrom(s, work);
        Assert.Equal((saved.Id, "work", "me@work.test"), (start.Id, start.AccountId, start.SenderAddress));
        Assert.Equal(("personal", "me@home.test"), (saved.AccountId, saved.SenderAddress));   // the saved group is not touched
        var accounts = new[] { new Account { Id = "personal", Email = "me@home.test" }, new Account { Id = "work", Email = "me@work.test" } };
        Assert.Equal("work", RecipientGroups.NewDraft(start, accounts).AccountId);
        // Same account: the saved group itself. People not saved: themselves.
        Assert.Same(saved, RecipientGroups.StartFrom(s, new RecipientGroup { AccountId = "personal", SenderAddress = "ME@home.test", To = To, Cc = Cc, Bcc = Bcc }));
        var strangers = new RecipientGroup { AccountId = "work", To = "x@example.com, y@example.com" };
        Assert.Same(strangers, RecipientGroups.StartFrom(s, strangers));
    }

    [Fact]
    public void A_group_name_is_checked_against_the_people_as_they_are_now()
    {
        var s = new RecipientGroupSettings();
        var family = RecipientGroups.SaveAs(s, "Family", new RecipientGroup { To = To, Cc = Cc }, Now);
        // The same people may keep the name (the group is renamed or kept)…
        Assert.Equal("", RecipientGroups.SaveProblem(s, "family", To, Cc, ""));
        // …but once the people were changed in the dialog it would be a second "Family".
        Assert.Equal("Another group already has this name.", RecipientGroups.SaveProblem(s, "Family", "x@example.com, y@example.com", "", ""));
        Assert.Equal("", RecipientGroups.SaveProblem(s, "Friends", "x@example.com, y@example.com", "", ""));
        // Editing a pinned group must not turn it into a twin of another one.
        var friends = RecipientGroups.SaveAs(s, "Friends", new RecipientGroup { To = "x@example.com, y@example.com" }, Now);
        Assert.Equal("The group “Family” already has these people.", RecipientGroups.EditProblem(s, friends, "Friends", To, Cc, ""));
        Assert.Equal("", RecipientGroups.EditProblem(s, friends, "Friends", "x@example.com, z@example.com", "", ""));
        Assert.Equal("Another group already has this name.", RecipientGroups.EditProblem(s, friends, "Family", "x@example.com, z@example.com", "", ""));
        Assert.Same(family, RecipientGroups.Known(s, new RecipientGroup { To = To, Cc = Cc }));
    }

    [Fact]
    public void A_draft_of_yours_is_not_the_latest_email_you_sent()
    {
        static bool Mine(MessageRow m) => m.FromAddress == "me@example.test";
        var drafts = new HashSet<long> { 9 };
        var sent = new MessageRow { Id = 1, FolderId = 2, FromAddress = "me@example.test", To = To };
        var theirs = new MessageRow { Id = 2, FolderId = 1, FromAddress = "rahul@client.com", To = "me@example.test" };
        var inDrafts = new MessageRow { Id = 3, FolderId = 9, FromAddress = "me@example.test", To = "someone@else.test" };
        var flagged = new MessageRow { Id = 4, FolderId = 2, FromAddress = "me@example.test", To = "someone@else.test", Flags = MessageFlags.Draft | MessageFlags.Seen };
        Assert.Same(sent, RecipientGroups.LatestSent(new[] { sent, theirs, inDrafts, flagged }, Mine, drafts));
        Assert.Null(RecipientGroups.LatestSent(new[] { theirs, inDrafts, flagged }, Mine, drafts));   // only a draft: nothing was sent
    }

    // ── engine: recorded when an email is queued ──

    [Fact]
    public void Queueing_an_email_records_its_people()
    {
        using var dir = new TempDir();
        using var engine = new MailEngine(new AppPaths(dir.Path), new FakeProtector());
        engine.Config.Accounts.Add(new Account { Id = "rg", Email = "me@example.test", Enabled = false });
        var raised = 0;
        engine.RecipientGroupsChanged += () => raised++;
        engine.QueueSend(new Draft { AccountId = "rg", To = "solo@example.com", Subject = "one", Html = "<p>x</p>" }, DateTimeOffset.Now.AddMinutes(10), null);
        Assert.Empty(engine.Config.RecipientGroups.Groups);
        engine.QueueSend(new Draft { AccountId = "rg", To = "a@example.com, b@example.com", Cc = "c@example.com", Subject = "plan", Html = "<p>x</p>" }, DateTimeOffset.Now.AddMinutes(10), null);
        var g = Assert.Single(engine.Config.RecipientGroups.Groups);
        Assert.Equal(("a@example.com, b@example.com", "c@example.com", "plan", "rg"), (g.To, g.Cc, g.LastSubject, g.AccountId));
        Assert.Equal(1, raised);
        // It is in settings.json: another start finds it.
        var again = new SettingsStore(new AppPaths(dir.Path).Settings).Load().RecipientGroups.Groups;
        Assert.Single(again);
    }
}
