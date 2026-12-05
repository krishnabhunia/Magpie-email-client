using System.Text.Json;
using Magpie.Core;
using Magpie.Core.Mail;
using Magpie.Core.Models;
using Magpie.Core.Settings;
using MimeKit;

namespace Magpie.Core.Tests;

/// <summary>
/// Designs RG6–RG8 (group icons, a group from a blank start, a group of one person), DR1 (drag to reorder) and
/// SE1–SE2 (an email saved as a file in a place you choose), with the other options as settings (OP1 / OP2).
/// </summary>
public class Release2500Tests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 6, 14, 32, 0, TimeSpan.FromHours(5.5));

    // ── RG6: the icon of saved groups ──

    [Fact]
    public void Saved_groups_have_the_pin_icon_by_default_and_the_other_two_are_settings()
    {
        var s = new RecipientGroupSettings();
        Assert.Equal(("pin", true), (s.Icon, s.IconsEverywhere));
        Assert.Equal("savegroup", RecipientGroups.SaveIcon(s));
        Assert.Equal(new[] { "pin", "bookmark", "arrow" }, RecipientGroups.IconChoices.Select(c => c.Id));
        s.Icon = "bookmark";
        Assert.Equal("savegroupmark", RecipientGroups.SaveIcon(s));
        s.Icon = "arrow";
        Assert.Equal("savegrouparrow", RecipientGroups.SaveIcon(s));
        // A value another version does not know falls back to the default.
        s.Icon = "sparkles";
        s.Normalise();
        Assert.Equal("pin", s.Icon);
        Assert.Equal("savegroup", RecipientGroups.SaveIcon(s));
    }

    // ── RG7: a group from a blank start ──

    [Fact]
    public void A_blank_group_starts_pinned_from_the_first_account_that_can_send()
    {
        var accounts = new List<Account> { new() { Id = "off", Email = "old@x.com", Enabled = false }, new() { Id = "on", Email = "me@x.com", Enabled = true } };
        var g = RecipientGroups.Blank(accounts);
        Assert.Equal(("on", true, "", ""), (g.AccountId, g.Pinned, g.Name, g.To));
        Assert.Equal("off", RecipientGroups.Blank(accounts.Take(1).ToList()).AccountId);
        Assert.Equal("", RecipientGroups.Blank(new List<Account>()).AccountId);
    }

    [Fact]
    public void A_pasted_list_becomes_separate_people()
    {
        Assert.Equal("rahul@client.com, Anita Rao <anita@client.com>, cfo@client.com",
            RecipientGroups.Tidy("rahul@client.com;\r\nAnita Rao <anita@client.com>\n\n cfo@client.com ;"));
        Assert.Equal("", RecipientGroups.Tidy(null));
        Assert.Equal("a@x.com, b@x.com", RecipientGroups.Tidy("a@x.com, b@x.com"));   // an ordinary line is left alone
        Assert.Equal(3, RecipientGroups.Count(RecipientGroups.Tidy("a@x.com;b@x.com\nc@x.com"), "", ""));
    }

    [Fact]
    public void Ticked_contacts_become_one_To_line_without_repeats()
    {
        var line = RecipientGroups.ToLine(new[] { ("Rahul Mehta", "rahul@client.com"), ("", "anita@client.com"), ("Rahul M", "RAHUL@client.com"), ("Nobody", " ") });
        Assert.Equal(2, RecipientGroups.Count(line, "", ""));
        Assert.Contains("Rahul Mehta", line);
        Assert.Contains("anita@client.com", line);
    }

    [Fact]
    public void A_new_group_needs_a_name_and_at_least_one_person_and_no_twin()
    {
        var s = new RecipientGroupSettings();
        Assert.NotEqual("", RecipientGroups.SaveProblem(s, "", "rahul@client.com", "", ""));
        Assert.Equal("Add at least one person.", RecipientGroups.SaveProblem(s, "Landlord", "", "", ""));
        Assert.Equal("", RecipientGroups.SaveProblem(s, "Landlord", "rahul@client.com", "", ""));
        var saved = RecipientGroups.SaveAs(s, "Landlord", new RecipientGroup { AccountId = "acc", To = "rahul@client.com" }, Now);
        Assert.True(saved.Pinned);
        Assert.Equal("Landlord", saved.Name);
        Assert.NotEqual("", RecipientGroups.SaveProblem(s, "Landlord", "anita@client.com", "", ""));   // the name is taken
    }

    [Fact]
    public void Undo_of_a_new_group_puts_back_a_group_that_already_held_those_people()
    {
        var s = new RecipientGroupSettings();
        var team = RecipientGroups.SaveAs(s, "Q3 review team", new RecipientGroup { AccountId = "work", SenderAddress = "me@work.com", To = "rahul@client.com, anita@client.com", AskOnChange = false }, Now);
        var other = RecipientGroups.SaveAs(s, "Landlord", new RecipientGroup { AccountId = "home", To = "rao@home.test" }, Now);

        // New group… with the same two people: the save renames the existing group instead of making a twin.
        var typed = new RecipientGroup { AccountId = "home", To = "Anita <anita@client.com>, rahul@client.com", Pinned = true, Name = "Friday people" };
        var before = RecipientGroups.Twins(s, typed);
        Assert.Equal("Q3 review team", Assert.Single(before).Name);
        var saved = RecipientGroups.SaveAs(s, typed.Name, typed, Now);
        saved.AccountId = typed.AccountId;
        saved.AskOnChange = true;
        Assert.Same(team, saved);
        Assert.Equal(("Friday people", "home"), (team.Name, team.AccountId));

        RecipientGroups.UndoSave(s, saved.Id, before);
        var back = Assert.Single(s.Groups, g => g.Id == team.Id);
        Assert.Equal(("Q3 review team", "work", "me@work.com", false, true), (back.Name, back.AccountId, back.SenderAddress, back.AskOnChange, back.Pinned));
        Assert.Contains(other, s.Groups);
        Assert.Equal(2, s.Groups.Count);

        // People who were only a recent group: Undo makes it recent again.
        var recent = RecipientGroups.Record(s, "work", "", "cfo@client.com, priya@client.com", "", "", "Budget", Now)!;
        var people = new RecipientGroup { AccountId = "work", To = "priya@client.com, cfo@client.com" };
        before = RecipientGroups.Twins(s, people);
        saved = RecipientGroups.SaveAs(s, "Finance", people, Now);
        Assert.True(saved.Pinned);
        RecipientGroups.UndoSave(s, saved.Id, before);
        Assert.Equal((false, ""), (s.Groups.Single(g => g.Id == recent.Id).Pinned, s.Groups.Single(g => g.Id == recent.Id).Name));

        // Nobody held these people: Undo just removes the new group.
        var fresh = new RecipientGroup { AccountId = "home", To = "new@person.test" };
        before = RecipientGroups.Twins(s, fresh);
        Assert.Empty(before);
        saved = RecipientGroups.SaveAs(s, "New person", fresh, Now);
        Assert.Equal(4, s.Groups.Count);
        RecipientGroups.UndoSave(s, saved.Id, before);
        Assert.Equal(3, s.Groups.Count);
        Assert.DoesNotContain(s.Groups, g => g.Name == "New person");
    }

    // ── RG8: a group of one person ──

    [Fact]
    public void One_person_is_remembered_only_when_the_setting_says_every_email()
    {
        var s = new RecipientGroupSettings();
        Assert.False(s.RememberSingle);
        Assert.Equal(2, RecipientGroups.MinToRemember(s));
        Assert.Null(RecipientGroups.Record(s, "acc", "", "rahul@client.com", "", "", "Rent", Now));
        Assert.Empty(s.Groups);

        s.RememberSingle = true;
        Assert.Equal(1, RecipientGroups.MinToRemember(s));
        var one = RecipientGroups.Record(s, "acc", "", "rahul@client.com", "", "", "Rent", Now);
        Assert.NotNull(one);
        Assert.Equal(1, RecipientGroups.Count(one!));
        Assert.False(one!.Pinned);
        Assert.Null(RecipientGroups.Record(s, "acc", "", "", "", "", "Nobody", Now));   // nobody is never a group

        // Switched off altogether, nothing is remembered whatever the number of people.
        var off = new RecipientGroupSettings { KeepRecent = false, RememberSingle = true };
        Assert.Null(RecipientGroups.Record(off, "acc", "", "rahul@client.com, anita@client.com", "", "", "Team", Now));
    }

    [Fact]
    public void The_words_follow_the_number_of_people()
    {
        Assert.Equal("New email to same person", RecipientGroups.SamePeopleWordsFor(1));
        Assert.Equal(RecipientGroups.SamePeopleWords, RecipientGroups.SamePeopleWordsFor(2));
        Assert.Equal("Same person", RecipientGroups.SamePeopleButtonFor(1));
        Assert.Equal(RecipientGroups.SamePeopleButton, RecipientGroups.SamePeopleButtonFor(5));
        Assert.Equal("Save recipient as group…", RecipientGroups.SaveWordsFor(1));
        Assert.Equal(RecipientGroups.SaveWords, RecipientGroups.SaveWordsFor(3));
        Assert.Equal("Email again", RecipientGroups.AgainWordsFor(1));
        Assert.Equal(RecipientGroups.AgainWords, RecipientGroups.AgainWordsFor(2));
    }

    [Fact]
    public void The_group_options_survive_settings_json_and_old_settings_get_the_defaults()
    {
        var s = new AppSettings();
        s.RecipientGroups.RememberSingle = true;
        s.RecipientGroups.Icon = "arrow";
        s.RecipientGroups.IconsEverywhere = false;
        s.RecipientGroups.ContactTickBoxes = true;
        s.Reorder = ReorderStyle.WholeRow;
        var back = JsonSerializer.Deserialize<AppSettings>(JsonSerializer.Serialize(s, AppSettings.Json), AppSettings.Json)!;
        Assert.Equal((true, "arrow", false, true), (back.RecipientGroups.RememberSingle, back.RecipientGroups.Icon, back.RecipientGroups.IconsEverywhere, back.RecipientGroups.ContactTickBoxes));
        Assert.Equal(ReorderStyle.WholeRow, back.Reorder);

        // settings.json of 24.0.0 has none of the new keys.
        var old = JsonSerializer.Deserialize<AppSettings>("""{"RecipientGroups":{"KeepRecent":true,"Groups":[]}}""", AppSettings.Json)!;
        old.RecipientGroups.Normalise();
        old.SaveEmails.Normalise();
        Assert.Equal((false, "pin", true, false), (old.RecipientGroups.RememberSingle, old.RecipientGroups.Icon, old.RecipientGroups.IconsEverywhere, old.RecipientGroups.ContactTickBoxes));
        Assert.Equal(ReorderStyle.Grip, old.Reorder);
        Assert.Equal((SaveFormat.Eml, SaveButtonMode.SaveMenu, true, true), (old.SaveEmails.Format, old.SaveEmails.Button, old.SaveEmails.DragOut, old.SaveEmails.ShowOpenFolder));
    }

    // ── DR1: drag to reorder ──

    [Fact]
    public void The_three_ways_to_reorder_show_the_grip_and_the_arrows_as_designed()
    {
        Assert.Equal(new[] { ReorderStyle.Grip, ReorderStyle.WholeRow, ReorderStyle.GripAndPreview }, Reorder.Choices.Select(c => c.Style));
        Assert.Equal((true, true, false), (Reorder.ShowsGrip(ReorderStyle.Grip), Reorder.ShowsArrows(ReorderStyle.Grip), Reorder.PreviewDrag(ReorderStyle.Grip)));
        Assert.Equal((false, false, false), (Reorder.ShowsGrip(ReorderStyle.WholeRow), Reorder.ShowsArrows(ReorderStyle.WholeRow), Reorder.PreviewDrag(ReorderStyle.WholeRow)));
        Assert.Equal((true, true, true), (Reorder.ShowsGrip(ReorderStyle.GripAndPreview), Reorder.ShowsArrows(ReorderStyle.GripAndPreview), Reorder.PreviewDrag(ReorderStyle.GripAndPreview)));
    }

    [Fact]
    public void The_insertion_line_is_at_the_gap_under_the_pointer()
    {
        var middles = new double[] { 20, 60, 100, 140 };   // four rows of 40
        Assert.Equal(0, Reorder.Gap(middles, 5));
        Assert.Equal(0, Reorder.Gap(middles, 20));
        Assert.Equal(1, Reorder.Gap(middles, 21));
        Assert.Equal(2, Reorder.Gap(middles, 99));
        Assert.Equal(4, Reorder.Gap(middles, 400));
        Assert.Equal(0, Reorder.Gap(Array.Empty<double>(), 50));
    }

    [Theory]
    [InlineData(0, 0, 0)]   // dropped where it was
    [InlineData(0, 1, 0)]   // the gap just below itself: no move
    [InlineData(0, 2, 1)]
    [InlineData(0, 4, 3)]   // to the very end
    [InlineData(3, 0, 0)]   // to the very start
    [InlineData(3, 2, 2)]
    [InlineData(2, 3, 2)]
    [InlineData(1, 9, 3)]   // a gap past the end is the end
    public void A_dropped_row_ends_at_the_index_of_its_gap(int from, int gap, int expected)
    {
        var to = Reorder.IndexAfterDrop(from, gap, count: 4);
        Assert.Equal(expected, to);
        // The lists move one step at a time: that many presses of ↑ or ↓ end at the same place.
        var list = new List<string> { "a", "b", "c", "d" };
        var item = list[from];
        var i = from;
        for (var n = Reorder.Steps(from, to); n != 0; n += n > 0 ? -1 : 1)
        {
            var next = i + Math.Sign(n);
            (list[i], list[next]) = (list[next], list[i]);
            i = next;
        }
        Assert.Equal(expected, list.IndexOf(item));
    }

    [Fact]
    public void In_a_strip_that_wraps_the_line_under_the_pointer_is_found_first()
    {
        // Seven buttons of 60 × 30 in a strip 240 wide: four on the first line, three on the second.
        var boxes = Enumerable.Range(0, 7).Select(i => ((double Start, double End, double Top, double Bottom)?)((i % 4) * 60, (i % 4) * 60 + 60, (i / 4) * 30, (i / 4) * 30 + 30)).ToList();
        Assert.Equal(0, Reorder.GapInWrap(boxes, 10, 15));
        Assert.Equal(2, Reorder.GapInWrap(boxes, 130, 15));
        Assert.Equal(4, Reorder.GapInWrap(boxes, 239, 15));    // the end of the first line …
        Assert.Equal(4, Reorder.GapInWrap(boxes, 10, 45));     // … and the start of the second are the same gap
        Assert.Equal(5, Reorder.GapInWrap(boxes, 80, 45));     // over the second button of the second line, not of the first
        Assert.Equal(6, Reorder.GapInWrap(boxes, 130, 45));
        Assert.Equal(7, Reorder.GapInWrap(boxes, 230, 45));    // past the last button
        Assert.Equal(7, Reorder.GapInWrap(boxes, 230, 400));   // below every line: the last line
        Assert.Equal(1, Reorder.GapInWrap(boxes, 80, -20));    // above every line: the first
        // One line only is the plain case, and a row that is not on screen is stepped over.
        var one = boxes.Take(3).ToList();
        Assert.Equal(Reorder.Gap(new double[] { 30, 90, 150 }, 100), Reorder.GapInWrap(one, 100, 10));
        one[1] = null;
        Assert.Equal(2, Reorder.GapInWrap(one, 100, 10));
        Assert.Equal(0, Reorder.GapInWrap(new List<(double, double, double, double)?>(), 5, 5));
    }

    [Fact]
    public void A_drop_in_the_preview_lands_beside_the_button_shown_there()
    {
        // Full list of 6; the preview shows only some of them.
        Assert.Equal(1, Reorder.IndexBesideShown(from: 4, before: 1, after: null, count: 6));   // up, before the one shown at index 1
        Assert.Equal(3, Reorder.IndexBesideShown(from: 0, before: 4, after: null, count: 6));   // down: its own leaving shifts the target by one
        Assert.Equal(5, Reorder.IndexBesideShown(from: 1, before: null, after: 5, count: 6));   // after the last one shown
        Assert.Equal(3, Reorder.IndexBesideShown(from: 5, before: null, after: 2, count: 6));
        Assert.Equal(2, Reorder.IndexBesideShown(from: 2, before: null, after: null, count: 6));
        Assert.Equal(0, Reorder.IndexBesideShown(from: 0, before: null, after: null, count: 0));
    }

    // ── SE1–SE2: an email saved as a file ──

    private static MessageRow Row(string subject = "Q3 report pack", string name = "Rahul Mehta", string address = "rahul@client.com") => new()
    {
        Id = 7, AccountId = "acc", FromName = name, FromAddress = address, To = "Krishna <me@krishna.dev>", Cc = "cfo@client.com",
        Subject = subject, Date = Now, MessageId = "m1",
    };

    private static MimeMessage Mime(bool html = true, bool attachment = true, bool inline = true)
    {
        var m = new MimeMessage();
        m.From.Add(new MailboxAddress("Rahul Mehta", "rahul@client.com"));
        m.To.Add(new MailboxAddress("Krishna", "me@krishna.dev"));
        m.Subject = "Q3 report pack";
        m.Date = Now;
        var b = new BodyBuilder { TextBody = "Hello Krishna,\nthe pack is attached." };
        if (html)
            b.HtmlBody = "<p>Hello <b>Krishna</b>,</p><script>alert(1)</script><p onclick=\"x()\">the pack is attached.</p>" + (inline ? "<img src=\"cid:logo1\">" : "");
        if (inline && html)
        {
            var img = b.LinkedResources.Add("logo.png", new byte[] { 0x89, 0x50, 0x4E, 0x47, 1, 2, 3 }, new ContentType("image", "png"));
            img.ContentId = "logo1";
        }
        if (attachment) b.Attachments.Add("Q3: pack?.csv", System.Text.Encoding.UTF8.GetBytes("a,b\n1,2\n"), new ContentType("text", "csv"));
        m.Body = b.ToMessageBody();
        return m;
    }

    [Fact]
    public void The_defaults_are_the_recommended_options()
    {
        var s = new SaveEmailSettings();
        Assert.Equal((SaveFormat.Eml, SaveNaming.DateSenderSubject, SaveSubFolders.None, SaveButtonMode.SaveMenu), (s.Format, s.Naming, s.SubFolders, s.Button));
        Assert.True(s.DragOut && s.ShowOpenFolder && s.AttachmentsBeside);
        Assert.Equal("", s.Folder);
        Assert.EndsWith("Magpie emails", EmailSaver.BaseFolder(s));
        s.Folder = "D:\\Emails";
        Assert.Equal("D:\\Emails", EmailSaver.BaseFolder(s));
        Assert.Equal(4, EmailSaver.Formats.Length);
        Assert.Equal(3, EmailSaver.ButtonChoices.Length);
        // The Save button is in the toolbar from the start, also in a toolbar saved by an older version.
        Assert.True(Appearance.DefaultToolbar().Single(b => b.Id == "save").Visible);
        var saved = new Appearance { Toolbar = new() { new() { Id = "archive", Visible = true }, new() { Id = "delete", Visible = false } } };
        saved.Normalise();
        Assert.True(saved.Toolbar.Single(b => b.Id == "save").Visible);
        Assert.False(saved.Toolbar.Single(b => b.Id == "delete").Visible);
    }

    [Fact]
    public void Settings_keep_at_most_five_places_each_once_and_name_the_unnamed()
    {
        var s = new SaveEmailSettings
        {
            Folder = "  D:\\Emails  ", Format = (SaveFormat)99, Naming = (SaveNaming)42, SubFolders = (SaveSubFolders)(-1), Button = (SaveButtonMode)7,
            Places = new()
            {
                new() { Name = "Tax", Path = "D:\\Tax 2026" }, new() { Name = "", Path = "D:\\Clients\\Acme\\" }, new() { Name = "Again", Path = "d:\\tax 2026" },
                new() { Name = "Empty", Path = "  " }, new() { Path = "E:\\1" }, new() { Path = "E:\\2" }, new() { Path = "E:\\3" }, new() { Path = "E:\\4" },
            },
        };
        s.Normalise();
        Assert.Equal("D:\\Emails", s.Folder);
        Assert.Equal((SaveFormat.Eml, SaveNaming.DateSenderSubject, SaveSubFolders.None, SaveButtonMode.SaveMenu), (s.Format, s.Naming, s.SubFolders, s.Button));
        Assert.Equal(SaveEmailSettings.MaxPlaces, s.Places.Count);
        Assert.Equal(new[] { "Tax", "Acme", "1", "2", "3" }, s.Places.Select(p => p.Name));
        var copy = s.Clone();
        copy.Places[0].Name = "Changed";
        Assert.Equal("Tax", s.Places[0].Name);
    }

    [Fact]
    public void A_file_name_has_the_date_the_sender_and_the_subject_and_nothing_a_folder_refuses()
    {
        var local = Now.ToLocalTime().ToString("yyyy-MM-dd HHmm");
        Assert.Equal($"{local} - Rahul Mehta - Q3 report pack.eml", EmailSaver.FileName(Row(), SaveNaming.DateSenderSubject, SaveFormat.Eml));
        Assert.Equal($"Q3 report pack - {local}.pdf", EmailSaver.FileName(Row(), SaveNaming.SubjectDate, SaveFormat.Pdf));
        Assert.Equal($"Rahul Mehta - Q3 report pack - {local}.txt", EmailSaver.FileName(Row(), SaveNaming.SenderSubjectDate, SaveFormat.Text));
        Assert.Equal($"{local} - rahul@client.com - (no subject).html", EmailSaver.FileName(Row(subject: " ", name: ""), SaveNaming.DateSenderSubject, SaveFormat.Html));

        var odd = EmailSaver.FileName(Row(subject: "Re: \"Q3\" <final>? a/b\\c | d*\t\u0001 end. . "), SaveNaming.SubjectDate, SaveFormat.Eml);
        Assert.DoesNotContain(odd, c => "<>:\"/\\|?*".Contains(c) || char.IsControl(c));
        Assert.StartsWith("Re Q3 final a b c d end - ", odd);
        Assert.Equal("_con", EmailSaver.Clean("con"));   // a name Windows keeps for itself
        Assert.Equal("", EmailSaver.Clean(" . . "));
        var longName = EmailSaver.FileName(Row(subject: new string('x', 400)), SaveNaming.DateSenderSubject, SaveFormat.Eml);
        Assert.True(longName.Length <= EmailSaver.MaxNameLength + 4);
        Assert.Equal("email", EmailSaver.BaseName(new MessageRow { Subject = "..." }, SaveNaming.SubjectDate));   // nothing usable at all
    }

    [Fact]
    public void Sub_folders_are_by_month_account_or_sender()
    {
        var root = Path.Combine(Path.GetTempPath(), "Emails");
        Assert.Equal(root, EmailSaver.FolderFor(root, SaveSubFolders.None, Row(), "me@krishna.dev"));
        Assert.Equal(Path.Combine(root, Now.ToLocalTime().ToString("yyyy-MM")), EmailSaver.FolderFor(root, SaveSubFolders.Month, Row(), "me@krishna.dev"));
        Assert.Equal(Path.Combine(root, "me@krishna.dev"), EmailSaver.FolderFor(root, SaveSubFolders.Account, Row(), "me@krishna.dev"));
        Assert.Equal(Path.Combine(root, "Rahul Mehta"), EmailSaver.FolderFor(root, SaveSubFolders.Sender, Row(), "me@krishna.dev"));
        Assert.Equal(Path.Combine(root, "rahul@client.com"), EmailSaver.FolderFor(root, SaveSubFolders.Sender, Row(name: ""), "me@krishna.dev"));
        Assert.Equal(root, EmailSaver.FolderFor(root, SaveSubFolders.Account, Row(), ""));   // nothing to name the folder by
    }

    [Fact]
    public void A_second_file_with_the_same_name_gets_a_number()
    {
        var root = Path.Combine(Path.GetTempPath(), "x");
        var taken = new HashSet<string> { Path.Combine(root, "a.eml"), Path.Combine(root, "a (2).eml") };
        Assert.Equal(Path.Combine(root, "b.eml"), EmailSaver.Unique(Path.Combine(root, "b.eml"), taken.Contains));
        Assert.Equal(Path.Combine(root, "a (3).eml"), EmailSaver.Unique(Path.Combine(root, "a.eml"), taken.Contains));
    }

    [Fact]
    public void The_type_follows_the_extension_chosen_in_the_save_window()
    {
        Assert.Equal(SaveFormat.Pdf, EmailSaver.FormatOf("C:\\x\\mail.PDF", SaveFormat.Eml));
        Assert.Equal(SaveFormat.Html, EmailSaver.FormatOf("mail.htm", SaveFormat.Eml));
        Assert.Equal(SaveFormat.Text, EmailSaver.FormatOf("mail.txt", SaveFormat.Eml));
        Assert.Equal(SaveFormat.Eml, EmailSaver.FormatOf("mail.docx", SaveFormat.Eml));
        Assert.Equal(".eml", EmailSaver.Extension(SaveFormat.Eml));
        // The save window can hand back the name with another type's extension, or with none we know.
        var name = Path.Combine(Path.GetTempPath(), "2026-12-06 1432 - Rahul - Re v1.2 notes");
        Assert.Equal(name + ".pdf", EmailSaver.WithExtension(name + ".eml", SaveFormat.Pdf));
        Assert.Equal(name + ".eml", EmailSaver.WithExtension(name + ".eml", SaveFormat.Eml));
        Assert.Equal(name + ".htm", EmailSaver.WithExtension(name + ".htm", SaveFormat.Html));
        Assert.Equal(name + ".txt", EmailSaver.WithExtension(name, SaveFormat.Text));   // "2 notes" is not an extension of ours: nothing is cut off
        Assert.StartsWith("PDF (*.pdf)|*.pdf|", EmailSaver.Filter(SaveFormat.Pdf));   // the type from Settings is offered first
        Assert.Equal(8, EmailSaver.Filter(SaveFormat.Eml).Split('|').Length);
    }

    [Fact]
    public async Task An_eml_file_is_the_whole_email_with_its_attachments_inside()
    {
        using var dir = new TempDir();
        var path = dir.File(EmailSaver.FileName(Row(), SaveNaming.DateSenderSubject, SaveFormat.Eml));
        var done = await EmailSaver.SaveAsync(Row(), Mime(), path, SaveFormat.Eml, attachmentsBeside: true, allowRemote: false, CancellationToken.None);
        Assert.Equal(path, done.Path);
        Assert.Null(done.AttachmentFolder);   // an email file needs no folder beside it
        var back = await MimeMessage.LoadAsync(done.Path);
        Assert.Equal("Q3 report pack", back.Subject);
        Assert.Single(back.Attachments);
        Assert.Contains("the pack is attached", back.TextBody);
        Assert.Equal(Now.LocalDateTime, File.GetLastWriteTime(done.Path), TimeSpan.FromSeconds(2));   // the file carries the email's date
        Assert.Empty(Directory.GetFiles(dir.Path, "*.part"));

        // Saving again never replaces: the copy gets (2).
        var again = await EmailSaver.SaveAsync(Row(), Mime(), path, SaveFormat.Eml, true, false, CancellationToken.None);
        Assert.EndsWith(" (2).eml", again.Path);
        Assert.Equal(2, Directory.GetFiles(dir.Path, "*.eml").Length);
        // A save window that already asked "Replace?" does replace.
        var replaced = await EmailSaver.SaveAsync(Row(), Mime(attachment: false), path, SaveFormat.Eml, true, false, CancellationToken.None, overwrite: true);
        Assert.Equal(path, replaced.Path);
        Assert.Empty((await MimeMessage.LoadAsync(path)).Attachments);
    }

    [Fact]
    public async Task Text_and_web_page_get_the_header_lines_and_the_attachments_in_a_folder_beside()
    {
        using var dir = new TempDir();
        var text = await EmailSaver.SaveAsync(Row(), Mime(), dir.File("mail.txt"), SaveFormat.Text, attachmentsBeside: true, allowRemote: false, CancellationToken.None);
        var content = await File.ReadAllTextAsync(text.Path);
        Assert.StartsWith("From: Rahul Mehta <rahul@client.com>\r\nTo: Krishna <me@krishna.dev>\r\nCc: cfo@client.com\r\nDate: ", content);
        Assert.Contains("Subject: Q3 report pack\r\n\r\nHello Krishna,\r\nthe pack is attached.", content);
        Assert.Contains("Attachments: Q3 pack.csv", content);
        Assert.Equal(1, text.Attachments);
        Assert.Equal(dir.File("mail attachments"), text.AttachmentFolder);
        Assert.Equal("a,b\n1,2\n", await File.ReadAllTextAsync(Path.Combine(text.AttachmentFolder!, "Q3 pack.csv")));   // the picture inside the text is not an attachment

        var page = await EmailSaver.SaveAsync(Row(), Mime(), dir.File("mail.html"), SaveFormat.Html, attachmentsBeside: false, allowRemote: false, CancellationToken.None);
        Assert.Null(page.AttachmentFolder);
        var html = await File.ReadAllTextAsync(page.Path);
        Assert.Contains("<title>Q3 report pack</title>", html);
        Assert.Contains("<b>Krishna</b>", html);
        Assert.DoesNotContain("<script", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("onclick", html, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("data:image/png;base64,", html);   // its own picture is inside the file
        Assert.DoesNotContain("cid:logo1", html);
        Assert.Contains("<td class=\"l\">Attachments</td><td>Q3 pack.csv</td>", html);
    }

    [Fact]
    public void An_emails_own_styles_stay_inside_that_email()
    {
        // A stylesheet that would hide every paragraph and restyle the header table of the page.
        var hostile = new MimeMessage { Subject = "x", Body = new TextPart("html") { Text = "<style>p{display:none} table.mp-head{display:none}</style><p>First email</p></template><p>after a stray end tag</p>" } };
        var page = EmailSaver.HtmlOf(Row(), hostile, allowRemote: false);
        var open = page.IndexOf("<template shadowrootmode=\"open\">", StringComparison.Ordinal);
        var close = page.LastIndexOf("</template>", StringComparison.Ordinal);
        Assert.True(open > 0 && close > open);
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(page, "</template"));   // the email cannot end its own scope early
        var style = page.IndexOf("display: none", StringComparison.Ordinal);   // as the sanitiser writes it
        Assert.True(style > open && style < close, "the email's stylesheet is inside its scope");
        Assert.True(page.IndexOf("<table class=\"mp-head\">", StringComparison.Ordinal) < open, "the header lines are outside it");
        Assert.True(page.IndexOf("after a stray end tag", StringComparison.Ordinal) < close);

        // In one page for a PDF every email has a scope of its own.
        var talk = EmailSaver.HtmlOfConversation(new[] { (Row(), hostile), (Row(subject: "Re: x"), Mime(attachment: false, inline: false)) }, allowRemote: false);
        Assert.Equal(2, System.Text.RegularExpressions.Regex.Matches(talk, "<template shadowrootmode=\"open\">").Count);
        Assert.Equal(2, System.Text.RegularExpressions.Regex.Matches(talk, "</template>").Count);
        // Plain text needs none.
        Assert.DoesNotContain("<template", EmailSaver.HtmlOf(Row(), Mime(html: false, attachment: false), false));
    }

    [Fact]
    public void A_document_linked_by_content_id_is_still_an_attachment()
    {
        var m = new MimeMessage { Subject = "Report" };
        var b = new BodyBuilder { HtmlBody = "<p><img src=\"cid:logo1\"> <a href=\"cid:report1\">Download report</a></p>" };
        var logo = b.LinkedResources.Add("logo.png", new byte[] { 1, 2, 3 }, new ContentType("image", "png"));
        logo.ContentId = "logo1";
        var report = b.Attachments.Add("report.pdf", new byte[] { 0x25, 0x50, 0x44, 0x46 }, new ContentType("application", "pdf"));
        report.ContentId = "report1";
        m.Body = b.ToMessageBody();
        Assert.Equal(new[] { "report.pdf" }, EmailSaver.Attachments(m).Select(a => a.Name));
        Assert.Equal(new[] { "logo1" }, EmailSaver.InlineImages(m).Keys);
    }

    [Fact]
    public void A_drag_that_leaves_emails_out_says_so()
    {
        Assert.Equal("", EmailSaver.DragNote(carried: 3, missing: 0, overLimit: 0));
        Assert.StartsWith("This email is not whole on this PC yet", EmailSaver.DragNote(0, 1, 0));
        Assert.StartsWith("These emails are not whole on this PC yet", EmailSaver.DragNote(0, 4, 0));
        Assert.Equal("1 email is not whole on this PC yet. Use Save for the rest.", EmailSaver.DragNote(2, 1, 0));
        Assert.Equal($"A drag carries at most {EmailSaver.MaxDragged} emails (12 more left out). Use Save for the rest.", EmailSaver.DragNote(EmailSaver.MaxDragged, 0, 12));
        Assert.Equal($"3 emails are not whole on this PC yet; a drag carries at most {EmailSaver.MaxDragged} emails (7 more left out). Use Save for the rest.", EmailSaver.DragNote(47, 3, 7));
        Assert.Contains("7 more left out", EmailSaver.DragNote(0, EmailSaver.MaxDragged, 7));   // nothing carried, and still told about the limit
    }

    [Fact]
    public void An_email_without_html_is_saved_as_its_text_and_html_only_becomes_readable_text()
    {
        var plain = EmailSaver.HtmlOf(Row(), Mime(html: false, attachment: false), allowRemote: false);
        Assert.Contains("<pre", plain);
        Assert.Contains("Hello Krishna,", plain);

        var m = new MimeMessage { Subject = "x", Body = new TextPart("html") { Text = "<style>p{color:red}</style><p>One &amp; two</p><div>Three<br>Four</div>" } };
        var text = EmailSaver.TextOf(Row(), m);
        Assert.Contains("One & two", text);
        Assert.Contains("Three\r\nFour", text);
        Assert.DoesNotContain("color:red", text);
        Assert.DoesNotContain("<p>", text);
    }

    [Fact]
    public void A_conversation_is_one_page_for_one_pdf_with_a_break_between_the_emails()
    {
        var first = Row(subject: "Q3 report pack");
        var second = Row(subject: "Re: Q3 report pack", name: "Krishna", address: "me@krishna.dev");
        var one = EmailSaver.HtmlOfConversation(new[] { (first, Mime(attachment: false, inline: false)) }, allowRemote: false);
        Assert.Equal(EmailSaver.HtmlOf(first, Mime(attachment: false, inline: false), false), one);
        var page = EmailSaver.HtmlOfConversation(new[] { (first, Mime(attachment: false, inline: false)), (second, Mime(html: false, attachment: false)) }, allowRemote: false);
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(page, "<body>"));
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(page, "</body>"));
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(page, "page-break-before:always"));
        Assert.Equal(2, System.Text.RegularExpressions.Regex.Matches(page, "<table class=\"mp-head\">").Count);
        Assert.True(page.IndexOf("Rahul Mehta", StringComparison.Ordinal) < page.IndexOf("Re: Q3 report pack", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_pdf_is_never_written_by_core_and_a_failed_save_leaves_nothing_behind()
    {
        using var dir = new TempDir();
        await Assert.ThrowsAsync<ArgumentException>(() => EmailSaver.SaveAsync(Row(), Mime(), dir.File("mail.pdf"), SaveFormat.Pdf, true, false, CancellationToken.None));
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => EmailSaver.SaveAsync(Row(), Mime(), dir.File("stop.eml"), SaveFormat.Eml, true, false, cancelled.Token));
        Assert.Empty(Directory.GetFiles(dir.Path));
        Assert.Equal("Saved to D:\\Emails", EmailSaver.SavedText(1, "D:\\Emails"));
        Assert.Equal("Saved 3 emails to D:\\Emails", EmailSaver.SavedText(3, "D:\\Emails"));
        Assert.Equal("Acme", EmailSaver.PlaceName("D:\\Clients\\Acme\\"));
    }
}
