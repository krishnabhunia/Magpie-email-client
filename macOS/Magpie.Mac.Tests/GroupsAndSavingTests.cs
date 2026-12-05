using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Magpie.Core.Mail;
using Magpie.Core.Models;
using Magpie.Core.Settings;
using Magpie.Mac.Services;
using Magpie.Mac.ViewModels;
using Magpie.Mac.Views;

namespace Magpie.Mac.Tests;

// The same test class keeps AppServices and Avalonia windows serial with the existing headless fixtures.
public partial class HeadlessTests
{
    /// <summary>Designs RG7 / RG8 on the Mac: a group from a blank start, and a group of one person.</summary>
    [AvaloniaFact]
    public void Mac_makes_a_group_from_a_blank_start_and_one_person_is_enough()
    {
        using var fixture = new MacComposeFixture(secondAccount: true);
        var settings = MacGroups.Settings;
        var menu = new MenuFlyout();
        MacGroups.FillMenu(menu, () => { }, null);
        Assert.Contains(menu.Items.OfType<MenuItem>(), i => HeaderText(i) == RecipientGroups.NewGroupWords);

        var (dialog, result) = GroupDialog.Create(null, RecipientGroups.NewGroupTitle, RecipientGroups.Blank(fixture.Engine.Accounts),
            g => RecipientGroups.SaveProblem(settings, g.Name, g.To, g.Cc, g.Bcc));
        dialog.Show();
        Dispatcher.UIThread.RunJobs();
        T Find<T>(string name) where T : Control => dialog.GetVisualDescendants().OfType<T>().First(c => c.Name == name);
        Assert.True(Find<ComboBox>("GroupFrom").IsVisible);   // two accounts: From is asked

        // No name, no people: the window says what is missing and stays open.
        Find<Button>("GroupSave").RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        Assert.True(Find<TextBlock>("GroupProblem").IsVisible);
        Assert.Null(result().Group);

        // An entry that is not an email address is named, not dropped without a word.
        Find<TextBox>("GroupName").Text = "Landlord";
        Find<TextBox>("GroupTo").Text = "rao@home.test, <broken";
        Find<Button>("GroupSave").RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        Assert.StartsWith("Not an email address", Find<TextBlock>("GroupProblem").Text);
        Assert.True(Find<TextBlock>("GroupProblem").IsVisible);
        Assert.Null(result().Group);

        // One person, pasted with a line break and a semicolon as a list from a sheet would be.
        Find<TextBox>("GroupName").Text = "Landlord";
        Find<TextBox>("GroupTo").Text = "Mr Rao <rao@home.test>;\n";
        Find<ComboBox>("GroupFrom").SelectedIndex = 1;
        Find<Button>("GroupSave").RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        var (made, write) = result();
        Assert.False(write);
        Assert.NotNull(made);
        Assert.Equal(("Landlord", 1, fixture.Second!.Id), (made!.Name, RecipientGroups.Count(made), made.AccountId));
        Assert.False(dialog.IsVisible);

        var saved = RecipientGroups.SaveAs(settings, made.Name, made, DateTimeOffset.Now);
        Assert.True(saved.Pinned);
        MacGroups.FillMenu(menu, () => { }, null);
        Assert.Contains(menu.Items.OfType<MenuItem>(), i => ToolTip.GetTip(i) as string == MacGroups.Tip(saved));

        // The Sending bar offers "Email again" for one person, "Email them again" for more (design RG8).
        var one = new ToastItem { People = MacGroups.PeopleOf(new Draft { AccountId = fixture.Account.Id, To = "rao@home.test" }) };
        var two = new ToastItem { People = MacGroups.PeopleOf(new Draft { AccountId = fixture.Account.Id, To = "rao@home.test, anita@x.test" }) };
        Assert.Equal(("Email again", "Email them again"), (one.AgainText, two.AgainText));
        var vm = new MainViewModel();
        vm.ShowUndo(7, 10, "Rent", one.People);
        Assert.True(Assert.Single(vm.Toasts).HasAgain);
    }

    /// <summary>Designs RG8 and SE1–SE2 on the Mac: the Groups &amp; saving tab, and Save Email As….</summary>
    [AvaloniaFact]
    public async Task Mac_settings_have_groups_and_saving_and_an_email_is_saved_as_a_file()
    {
        using var fixture = new MacComposeFixture();
        var config = fixture.Engine.Config;
        var settings = new SettingsWindow();
        settings.Show();
        settings.SelectTab("Groups & saving");
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("Groups & saving", (settings.FindControl<TabControl>("Tabs")!.SelectedItem as TabItem)?.Header as string);
        var vm = settings.ViewModel;
        Assert.Equal((true, 0, 0), (vm.KeepRecentGroups, vm.RememberWhoIndex, vm.SaveFormatIndex));
        Assert.Equal(new[] { RecipientGroups.RememberTwoWords, RecipientGroups.RememberOneWords }, vm.RememberWhoNames);
        Assert.Equal(new[] { "Email file (.eml)", "Text (.txt)" }, vm.SaveFormatNames);

        vm.RememberWhoIndex = 1;
        Assert.True(config.RecipientGroups.RememberSingle);
        Assert.NotNull(RecipientGroups.Record(config.RecipientGroups, fixture.Account.Id, "", "rao@home.test", "", "", "Rent", DateTimeOffset.Now));
        vm.SaveFormatIndex = 1;
        vm.SaveNamingIndex = (int)SaveNaming.SubjectDate;
        Assert.Equal((SaveFormat.Text, SaveNaming.SubjectDate), (config.SaveEmails.Format, config.SaveEmails.Naming));
        Assert.StartsWith("Example: Q3 report pack - ", vm.SaveExample);
        Assert.EndsWith(".txt", vm.SaveExample);
        // A type the Mac app does not write yet (chosen on Windows, the settings travel) falls back to an email file.
        config.SaveEmails.Format = SaveFormat.Pdf;
        Assert.Equal(SaveFormat.Eml, MacSaveEmail.Format);
        settings.Close();

        // The file itself: Core writes it; an email that cannot be fetched is counted, never written half.
        var folder = Path.Combine(Path.GetTempPath(), "magpie-mac-save-" + Guid.NewGuid().ToString("N")[..8]);
        try
        {
            var row = new MessageRow { AccountId = fixture.Account.Id, FromName = "Rahul Mehta", FromAddress = "rahul@client.test", To = "primary@example.com", Subject = "Q3: report/pack?", Date = DateTimeOffset.Now };
            var mime = new MimeKit.MimeMessage();
            mime.From.Add(new MimeKit.MailboxAddress("Rahul Mehta", "rahul@client.test"));
            mime.To.Add(new MimeKit.MailboxAddress("", "primary@example.com"));
            mime.Subject = row.Subject;
            mime.Body = new MimeKit.TextPart("plain") { Text = "The pack is attached." };
            var path = Path.Combine(folder, EmailSaver.FileName(row, SaveNaming.DateSenderSubject, SaveFormat.Eml));
            var done = await EmailSaver.SaveAsync(row, mime, path, SaveFormat.Eml, attachmentsBeside: true, allowRemote: false, CancellationToken.None, overwrite: true);
            Assert.Equal(path, done.Path);
            Assert.DoesNotContain(":", Path.GetFileName(done.Path));
            Assert.Equal("Q3: report/pack?", (await MimeKit.MimeMessage.LoadAsync(done.Path)).Subject);

            var (saved, failed, error) = await MacSaveEmail.SaveAsync(new[] { row }, r => Path.Combine(folder, "never.eml"), SaveFormat.Eml);
            Assert.Equal((0, 1), (saved, failed));
            Assert.NotEqual("", error);
            Assert.False(File.Exists(Path.Combine(folder, "never.eml")));
        }
        finally
        {
            try { Directory.Delete(folder, recursive: true); } catch (IOException) { }
        }
    }

    private static string? HeaderText(MenuItem item) =>
        item.Header as string ?? (item.Header as Panel)?.Children.OfType<TextBlock>().LastOrDefault()?.Text;
}
