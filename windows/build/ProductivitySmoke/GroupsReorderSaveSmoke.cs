using System.IO;
using System.Windows;
using System.Windows.Controls;
using Magpie.App.Services;
using Magpie.App.ViewModels;
using Magpie.App.Views;
using Magpie.Core;
using Magpie.Core.Mail;
using Magpie.Core.Models;
using Magpie.Core.Settings;
using MimeKit;

namespace ProductivitySmoke;

internal static partial class Program
{
    /// <summary>
    /// Designs RG6–RG8, DR1 and SE1–SE2 (25.0.0) in the real WPF windows: the icons and "New group…" of the New message
    /// menu, a group of one person, the reorder style and the Saving emails card in Settings, the Save button with its ▾,
    /// and an email written as .eml, text, web page and — through the web view — PDF, plus the files a drag out of the
    /// list carries. No dialog is opened and nothing leaves this PC; the rules themselves are Core's (Release2500Tests).
    /// </summary>
    private static async Task CheckGroupsReorderSaveAsync(Window owner, MainViewModel vm, MailEngine engine, string root, long inbox)
    {
        var groups = GroupActions.Settings;
        var save = EmailSaveActions.S;
        var loader = EmailSaveActions.Loader;
        var report = EmailSaveActions.ReportError;
        var problems = new List<string>();
        SettingsWindow? settings = null;
        var folder = Path.Combine(root, "saved emails");
        var now = DateTimeOffset.Now;
        try
        {
            // ── RG6 / RG7: the New message ▾ menu ──
            groups.Groups.Clear();
            var menu = new ContextMenu();
            var asked = false;
            GroupActions.FillMenu(menu, () => { }, () => { }, () => asked = true);
            var newGroup = menu.Items.OfType<MenuItem>().FirstOrDefault(i => i.Header as string == RecipientGroups.NewGroupWords);
            Assert(newGroup is { IsEnabled: true, Icon: IconChip { Icon: "newgroup" } }, "The New message menu has New group… with its icon");
            newGroup!.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Assert(asked, "New group… runs the action it was given");

            // ── RG8: one person is a group ──
            Assert(RecipientGroups.SaveProblem(groups, "Landlord", "Mr Rao <rao@home.test>", "", "") == "", "A group of one person is allowed");
            var pinned = RecipientGroups.SaveAs(groups, "Landlord", new RecipientGroup { AccountId = "A", To = "Mr Rao <rao@home.test>" }, now);
            Assert(pinned.Pinned && RecipientGroups.Count(pinned) == 1, "A group of one person can be saved by hand");
            MenuItem? Line()
            {
                GroupActions.FillMenu(menu, () => { }, () => { }, () => { });
                return menu.Items.OfType<MenuItem>().FirstOrDefault(i => i.ToolTip as string == GroupActions.Tip(pinned));
            }
            Assert(Line() is { Icon: IconChip { Icon: "savegroup" } }, "A saved group has the People + pin icon by default");
            groups.Icon = "bookmark";
            Assert(Line() is { Icon: IconChip { Icon: "savegroupmark" } } && RecipientGroups.SaveIcon(groups) == "savegroupmark", "The icon of saved groups follows Settings");
            groups.IconsEverywhere = false;
            Assert(Line() is { Icon: null }, "With icons on every group line off, the group lines have none");
            groups.Icon = "pin";
            groups.IconsEverywhere = true;
            groups.RememberSingle = true;
            Assert(RecipientGroups.Record(groups, "A", "me@example.test", "solo@client.test", "", "", "Just one", now) is { Pinned: false },
                "With “Every email, also to one person” an email to one person is kept as a recent group");
            groups.RememberSingle = false;
            groups.Groups.Clear();

            // ── Settings: the recommended options are the defaults; the others are there ──
            settings = new SettingsWindow("General") { Owner = owner, ShowActivated = false };
            settings.Show();
            var svm = (SettingsViewModel)settings.DataContext;
            Assert(settings.FindName("RowSaveEmails") is Border && settings.FindName("RowSavePlaces") is Border && settings.FindName("RowGroupOptions") is Border
                && settings.FindName("RowReorder") is FrameworkElement && settings.FindName("RowGroupIcons") is FrameworkElement,
                "Settings has the Saving emails card, the group options, Reordering lists and Group icons");
            Assert(svm.SaveFormat == SaveFormat.Eml && svm.SaveButton == SaveButtonMode.SaveMenu && svm.SaveDragOut && svm.SaveShowOpenFolder && svm.SaveNaming == SaveNaming.DateSenderSubject
                && svm.ReorderStyle == ReorderStyle.Grip && svm.ShowReorderArrows && svm.GroupIcon == "pin" && svm.GroupIconsEverywhere && svm.RememberWho == "two" && !svm.ContactTickBoxes,
                "Every recommended option is the default");
            Assert(svm.SaveFormatChoices.Count == 4 && svm.SaveButtonChoices.Count == 3 && svm.SaveExample.EndsWith(".eml", StringComparison.Ordinal)
                && svm.SaveFolderShown == EmailSaver.DefaultFolder() && !svm.SaveAttachmentsBesideUsed, "The card offers the four types and the three kinds of Save button");

            // ── DR1 + the favourite places ──
            svm.SavePlaces.Add(new EditableSavePlace { Name = "Tax", Path = Path.Combine(root, "tax") });
            svm.SavePlaces.Add(new EditableSavePlace { Name = "Clients", Path = Path.Combine(root, "clients") });
            svm.MoveSavePlaceUpCommand.Execute(svm.SavePlaces[1]);
            svm.SaveFolder = folder;
            svm.ReorderStyle = ReorderStyle.WholeRow;
            PumpUntil(() => svm.HasChanges);
            Assert(!svm.ShowReorderArrows && DragReorder.Style == ReorderStyle.WholeRow, "Dragging the whole row hides the ↑ ↓ buttons, at once in the window");
            Assert(engine.Config.SaveEmails.Places.Count == 0 && engine.Config.Reorder == ReorderStyle.Grip && engine.Config.SaveEmails.Folder == "", "The choices are staged until Apply");
            svm.ReorderStyle = ReorderStyle.GripAndPreview;
            Assert(svm.ShowReorderArrows && Reorder.PreviewDrag(DragReorder.Style), "The third choice keeps the arrows and allows dragging in the preview");
            settings.UpdateLayout();
            Assert(settings.FindName("SavePlaceList") is ItemsControl places && DragReorder.GetUp(places) != null && DragReorder.GetDown(places) != null
                && Descendants(places).OfType<DragGrip>().Count() == 2, "My places is a reorderable list: a grip on each of its two rows");
            svm.ReorderStyle = ReorderStyle.Grip;
            svm.ApplyCommand.Execute(null);
            Assert(!svm.HasChanges && engine.Config.SaveEmails.Folder == folder && engine.Config.Reorder == ReorderStyle.Grip
                && engine.Config.SaveEmails.Places.Select(p => p.Name).SequenceEqual(new[] { "Clients", "Tax" }), "Apply saves the save folder and the places in their new order");
            settings.Close();
            settings = null;

            // ── SE1: the Save button and its ▾ ──
            vm.BuildToolbar();
            Assert(vm.ToolbarButtons.Any(b => b is { Id: "save", HasDropdown: true } && b.Name == EmailSaver.SaveWords && b.IconKey == "save"), "The reader's toolbar has Save with a ▾");
            var rows = engine.Store.InsertMessages(Enumerable.Range(1, 2).Select(i => new MessageRow
            {
                AccountId = "A", FolderId = inbox, Uid = 990 + i, MessageId = "save-" + i, ThreadKey = "save-talk", FromName = "Rahul Mehta", FromAddress = "rahul@client.test",
                To = "me@example.test", Subject = i == 1 ? "Q3: report/pack?" : "Re: Q3: report/pack?", Date = now.AddHours(-3 + i), SortDate = now.AddHours(-3 + i), Flags = MessageFlags.Seen,
            }).ToArray());
            var what = new List<List<MessageRow>> { engine.Store.GetThread("A", "save-talk").OrderBy(r => r.Date).ToList() };
            Assert(what[0].Count == 2, "The conversation to save has two emails");
            var saveMenu = EmailSaveActions.Menu(owner, vm, () => what);
            var lines = saveMenu.Items.OfType<MenuItem>().Select(i => i.Header as string).ToList();
            Assert(lines.Contains(EmailSaveActions.FolderLine) && lines.Contains(EmailSaver.SaveAsWords) && lines.Contains("Clients") && lines.Contains("Tax")
                && lines.IndexOf("Clients") < lines.IndexOf("Tax"), "Save ▾ has my folder, Save as… and my places in their order");
            Assert(EmailSaveActions.MenuLine(owner, vm, () => what, many: true) is { Header: "Save the ticked emails", HasItems: true }, "The right-click line for ticked emails opens the same choices");
            save.Button = SaveButtonMode.FolderOnly;
            vm.BuildToolbar();
            Assert(vm.ToolbarButtons.Any(b => b is { Id: "save", HasDropdown: false }) && EmailSaveActions.MenuLine(owner, vm, () => what) is { HasItems: false, Header: "Save email" },
                "With “Only save to my folder” the button and the right-click line have no menu");
            save.Button = SaveButtonMode.SaveMenu;
            vm.BuildToolbar();

            // ── SE2: the files ──
            EmailSaveActions.ReportError = (title, text) => problems.Add(title + ": " + text);
            EmailSaveActions.Loader = (row, _) => Task.FromResult<MimeMessage?>(SaveSmokeMime(row));
            await EmailSaveActions.ToFolderAsync(owner, vm, what, EmailSaver.BaseFolder(save));
            var eml = EmailSaveActions.LastSaved;
            Assert(problems.Count == 0 && eml.Count == 2 && eml.All(p => File.Exists(p) && Path.GetDirectoryName(p) == folder && p.EndsWith(".eml", StringComparison.Ordinal)),
                "Save writes each email of the conversation as its own .eml file in the save folder" + (problems.Count > 0 ? " — " + problems[0] : ""));
            Assert(!Path.GetFileName(eml[0]).Any(c => "<>:\"/\\|?*".Contains(c)) && Path.GetFileName(eml[0]).Contains("Rahul Mehta - Q3 report pack", StringComparison.Ordinal),
                "The file is named date – sender – subject, without the characters a file name cannot have (" + Path.GetFileName(eml[0]) + ")");
            var back = await MimeMessage.LoadAsync(eml[0]);
            Assert(back.Subject == "Q3: report/pack?" && back.Attachments.Count() == 1, "The .eml file is the whole email, attachment inside");
            Assert(vm.Toasts.LastOrDefault() is { NoUndo: true, HasEdit: true, HasButtons: false, EditText: "Open folder" } toast && toast.Text == EmailSaver.SavedText(2, folder),
                "The line at the bottom says where the emails went and offers Open folder, without Undo");

            await EmailSaveActions.ToFolderAsync(owner, vm, what, EmailSaver.BaseFolder(save));
            Assert(EmailSaveActions.LastSaved.Count == 2 && EmailSaveActions.LastSaved.All(p => p.EndsWith(" (2).eml", StringComparison.Ordinal)) && eml.All(File.Exists),
                "Saving again keeps the first files and numbers the new ones (2)");

            save.Format = SaveFormat.Text;
            save.SubFolders = SaveSubFolders.Sender;
            await EmailSaveActions.ToFolderAsync(owner, vm, new List<List<MessageRow>> { new() { what[0][0] } }, Path.Combine(root, "clients"));
            var txt = EmailSaveActions.LastSaved.Single();
            Assert(problems.Count == 0 && Path.GetDirectoryName(txt) == Path.Combine(root, "clients", "Rahul Mehta") && txt.EndsWith(".txt", StringComparison.Ordinal)
                && (await File.ReadAllTextAsync(txt)).Contains("Subject: Q3: report/pack?", StringComparison.Ordinal),
                "A place gets the sub-folder by sender, and text starts with the header lines");
            var beside = Path.Combine(Path.GetDirectoryName(txt)!, Path.GetFileNameWithoutExtension(txt) + " attachments");
            Assert(File.Exists(Path.Combine(beside, "pack.csv")), "With text, the attachment is saved in a folder beside the file");
            Assert(vm.Toasts.LastOrDefault() is { EditText: "Show file" }, "For one file the link is Show file");

            save.Format = SaveFormat.Html;
            save.SubFolders = SaveSubFolders.None;
            save.AttachmentsBeside = false;
            await EmailSaveActions.ToFolderAsync(owner, vm, new List<List<MessageRow>> { new() { what[0][0] } }, folder);
            var page = await File.ReadAllTextAsync(EmailSaveActions.LastSaved.Single());
            Assert(problems.Count == 0 && page.Contains("<title>Q3: report/pack?</title>", StringComparison.Ordinal) && page.Contains("the pack is attached", StringComparison.Ordinal)
                && !page.Contains("<script", StringComparison.OrdinalIgnoreCase), "A web page is one file with the header lines and the cleaned text, no script");
            save.AttachmentsBeside = true;

            // ── SE1 D: dragging out carries a named copy of the message file, only when it is whole on this PC ──
            Assert(EmailSaveActions.DragFiles(what, out var missing, out var overLimit).Count == 0 && missing == 2 && overLimit == 0, "An email that is not whole on this PC cannot be dragged out");
            var source = engine.Paths.MimePath("A", what[0][0].Id);
            Directory.CreateDirectory(Path.GetDirectoryName(source)!);
            await using (var stream = File.Create(source)) await SaveSmokeMime(what[0][0]).WriteToAsync(stream);
            var dragged = EmailSaveActions.DragFiles(what, out missing, out overLimit);
            Assert(dragged.Count == 1 && missing == 1 && File.Exists(dragged[0]) && Path.GetFileName(dragged[0]) == Path.GetFileName(eml[0]),
                "A drag carries the email's message file under its save name; the email that is not here is left out");
            save.DragOut = false;
            Assert(EmailSaveActions.DragFiles(what, out _, out _).Count == 0, "With the switch off nothing is dragged out");
            save.DragOut = true;
            File.Delete(source);

            // ── SE1: a conversation as one PDF, printed by the web view ──
            if (EmailPdf.Available)
            {
                var loaded = what[0].Select(r => (r, SaveSmokeMime(r))).ToList();
                var pdf = Path.Combine(folder, "conversation.pdf");
                await EmailPdf.WriteAsync(EmailSaver.HtmlOfConversation(loaded, allowRemote: false), pdf, CancellationToken.None);
                var bytes = await File.ReadAllBytesAsync(pdf);
                Assert(bytes.Length > 800 && bytes[0] == (byte)'%' && bytes[1] == (byte)'P' && bytes[2] == (byte)'D' && bytes[3] == (byte)'F' && !File.Exists(pdf + ".part"),
                    "The web view prints a conversation to one PDF file (" + bytes.Length + " bytes)");
                save.Format = SaveFormat.Pdf;
                await EmailSaveActions.ToFolderAsync(owner, vm, what, folder);
                Assert(problems.Count == 0 && EmailSaveActions.LastSaved.Count == 1 && EmailSaveActions.LastSaved[0].EndsWith(".pdf", StringComparison.Ordinal)
                    && Path.GetFileName(EmailSaveActions.LastSaved[0]).Contains("Re Q3 report pack", StringComparison.Ordinal),
                    "Save as PDF makes one file for the conversation, named after its newest email" + (problems.Count > 0 ? " — " + problems[0] : ""));
                Console.WriteLine("SAVE_EMAIL_PDF_CHECKED bytes=" + bytes.Length);
            }
            else Console.WriteLine("SAVE_EMAIL_PDF_SKIPPED no WebView2 runtime");

            // An email that cannot be fetched is said, never written half.
            EmailSaveActions.Loader = (_, _) => Task.FromResult<MimeMessage?>(null);
            save.Format = SaveFormat.Eml;
            await EmailSaveActions.ToFolderAsync(owner, vm, what, Path.Combine(root, "never"));
            Assert(problems.Count == 1 && problems[0].Contains("2 emails were not saved", StringComparison.Ordinal) && EmailSaveActions.LastSaved.Count == 0 && !Directory.Exists(Path.Combine(root, "never")),
                "Emails that cannot be fetched are reported and nothing is written");
            engine.Store.DeleteUids(inbox, rows.Select(r => r.Uid).ToList());
        }
        finally
        {
            settings?.Close();
            EmailSaveActions.Loader = loader;
            EmailSaveActions.ReportError = report;
            groups.Groups.Clear();
            groups.Icon = "pin";
            groups.IconsEverywhere = true;
            groups.RememberSingle = false;
            engine.Config.SaveEmails = new SaveEmailSettings();
            engine.Config.Reorder = ReorderStyle.Grip;
            DragReorder.Style = ReorderStyle.Grip;
            engine.SaveRecipientGroups();
            vm.BuildToolbar();
        }
    }

    private static MimeMessage SaveSmokeMime(MessageRow row)
    {
        var m = new MimeMessage();
        m.From.Add(new MailboxAddress(row.FromName, row.FromAddress));
        m.To.Add(MailboxAddress.Parse("me@example.test"));
        m.Subject = row.Subject;
        m.Date = row.Date;
        var b = new BodyBuilder { TextBody = "Hello,\nthe pack is attached.", HtmlBody = "<p>Hello,</p><script>alert(1)</script><p>the pack is attached.</p>" };
        b.Attachments.Add("pack.csv", System.Text.Encoding.UTF8.GetBytes("a,b\n1,2\n"), new ContentType("text", "csv"));
        m.Body = b.ToMessageBody();
        return m;
    }
}
