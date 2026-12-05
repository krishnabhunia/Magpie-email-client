using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using Magpie.App.ViewModels;
using Magpie.App.Views;
using Magpie.Core;
using Magpie.Core.Mail;
using Magpie.Core.Models;
using Magpie.Core.Settings;
using Microsoft.Win32;
using MimeKit;

namespace Magpie.App.Services;

/// <summary>
/// Designs SE1–SE2: an email saved as a file in a place the user chooses — the Save button and its ▾, the right-click
/// line, the bulk bar, Ctrl+S / Ctrl+Shift+S and dragging an email out of the list. The names, folders and file
/// contents are Core's (<see cref="EmailSaver"/>); this class asks where, fetches what is missing and says what happened.
/// </summary>
public static class EmailSaveActions
{
    private static MailEngine E => AppServices.Engine;
    public static SaveEmailSettings S => E.Config.SaveEmails ??= new();

    /// <summary>
    /// The whole email: from its message file on this PC, else fetched from the server. Null when it cannot be had
    /// (offline, gone from the server). The smoke test puts its own in.
    /// </summary>
    public static Func<MessageRow, CancellationToken, Task<MimeMessage?>> Loader { get; set; } = async (row, ct) => (await E.LoadAsync(row, needMime: true, ct)).mime;

    /// <summary>How a problem is told (a message box; the smoke test collects it instead).</summary>
    public static Action<string, string> ReportError { get; set; } = (title, text) => Ui.Error(title, text);

    // ── which emails ──

    /// <summary>
    /// One email per Message-ID (Gmail keeps a copy in All Mail), oldest first. A reply still being written (a draft
    /// in the conversation) is not one of its emails, unless the conversation is only drafts.
    /// </summary>
    private static List<MessageRow> Distinct(IEnumerable<MessageRow> rows)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var all = rows.Where(r => string.IsNullOrEmpty(r.MessageId) || seen.Add(r.MessageId)).OrderBy(r => r.Date).ToList();
        var sent = all.Where(r => !r.Flags.HasFlag(MessageFlags.Draft)).ToList();
        return sent.Count > 0 ? sent : all;
    }

    /// <summary>The conversation open in a reader, as one group of emails.</summary>
    public static List<List<MessageRow>> Of(ThreadViewModel r) =>
        r.HasThread && r.Messages.Count > 0 ? new() { Distinct(r.Messages) } : new();

    /// <summary>The conversations of list rows; a row of the "emails with one address" list is that one email.</summary>
    public static List<List<MessageRow>> Of(IEnumerable<ThreadItem> items)
    {
        var all = new List<List<MessageRow>>();
        foreach (var item in items.Where(i => i.LocalDraftId == null))
        {
            var rows = item.IsPersonRow && E.Store.GetMessage(item.PersonRowId) is { } one
                ? new List<MessageRow> { one }
                : Distinct(E.Store.GetThread(item.Row.AccountId, item.Row.ThreadKey));
            if (rows.Count > 0) all.Add(rows);
        }
        return all;
    }

    private static bool AllowRemote(IEnumerable<MessageRow> rows) =>
        E.Config.RemoteImages == RemoteImages.Always
        || (E.Config.RemoteImages == RemoteImages.Ask && rows.All(r => E.Config.TrustedImageSenders.Contains(r.FromAddress, StringComparer.OrdinalIgnoreCase)));

    // ── the button, the menu ──

    /// <summary>The Save button and Ctrl+S: to the save folder, or asking where when Settings says "Always ask where".</summary>
    public static Task RunAsync(Window owner, MainViewModel main, List<List<MessageRow>> what) =>
        S.Button == SaveButtonMode.AlwaysAsk ? SaveAsAsync(owner, main, what) : ToFolderAsync(owner, main, what, EmailSaver.BaseFolder(S));

    /// <summary>True when the Save button has a ▾ and the right-click line a sub-menu.</summary>
    public static bool HasMenu => S.Button == SaveButtonMode.SaveMenu;

    public static string FolderLine => $"Save to “{EmailSaver.PlaceName(EmailSaver.BaseFolder(S))}”";

    /// <summary>Save ▾ (design SE1 C): my folder, Save as…, the favourite places, and where to change them.</summary>
    public static void Fill(ItemCollection items, Window owner, MainViewModel main, Func<List<List<MessageRow>>> what)
    {
        var folder = ReaderActions.IconItem(FolderLine, "save", () => _ = ToFolderAsync(owner, main, what(), EmailSaver.BaseFolder(S)), "Ctrl+S");
        folder.ToolTip = EmailSaver.BaseFolder(S);
        items.Add(folder);
        items.Add(ReaderActions.IconItem(EmailSaver.SaveAsWords, "save", () => _ = SaveAsAsync(owner, main, what()), "Ctrl+Shift+S"));
        if (S.Places.Count > 0)
        {
            items.Add(new Separator());
            items.Add(new MenuItem { Header = EmailSaver.SaveToHeading.ToUpperInvariant(), IsEnabled = false, FontSize = 11, FontWeight = FontWeights.SemiBold });
            foreach (var place in S.Places)
            {
                var p = place;
                var mi = ReaderActions.IconItem(p.Name, "folder", () => _ = ToFolderAsync(owner, main, what(), p.Path));
                mi.ToolTip = p.Path;
                items.Add(mi);
            }
        }
        items.Add(new Separator());
        items.Add(ReaderMenus.Item("Saving emails settings…", () => SettingsWindow.OpenAt("General", "RowSaveEmails")));
    }

    public static ContextMenu Menu(Window owner, MainViewModel main, Func<List<List<MessageRow>>> what)
    {
        var menu = new ContextMenu();
        Fill(menu.Items, owner, main, what);
        return menu;
    }

    /// <summary>The right-click line: "Save email ▸" with the same choices, or one plain line when the button has no menu.</summary>
    public static MenuItem MenuLine(Window owner, MainViewModel main, Func<List<List<MessageRow>>> what, bool many = false)
    {
        var words = many ? "Save the ticked emails" : EmailSaver.SaveEmailWords;
        if (!HasMenu) return ReaderActions.IconItem(words + (S.Button == SaveButtonMode.AlwaysAsk ? "…" : ""), "save", () => _ = RunAsync(owner, main, what()), "Ctrl+S");
        var line = new MenuItem { Header = words, Icon = new IconChip { Icon = "save", Size = 18 } };
        Fill(line.Items, owner, main, what);
        return line;
    }

    // ── saving ──

    /// <summary>Save as… — one email asks for a file (and its type); several ask for a folder and use the type from Settings.</summary>
    public static async Task SaveAsAsync(Window owner, MainViewModel main, List<List<MessageRow>> what)
    {
        var count = what.Sum(g => g.Count);
        if (count == 0) return;
        var start = Directory.Exists(S.LastFolder) ? S.LastFolder : Directory.Exists(EmailSaver.BaseFolder(S)) ? EmailSaver.BaseFolder(S) : "";
        if (count == 1)
        {
            var row = what[0][0];
            var order = EmailSaver.Formats.OrderBy(f => f.Format == S.Format ? 0 : 1).ToList();   // the filter list starts with the type from Settings
            var dlg = new SaveFileDialog
            {
                Title = EmailSaver.SaveEmailWords, FileName = EmailSaver.FileName(row, S.Naming, S.Format), Filter = EmailSaver.Filter(S.Format),
                AddExtension = true, OverwritePrompt = false, InitialDirectory = start,
            };
            if (dlg.ShowDialog(owner) != true) return;
            // A type picked in the list wins; with the list left alone, an extension typed into the name does.
            var picked = dlg.FilterIndex >= 1 && dlg.FilterIndex <= order.Count ? order[dlg.FilterIndex - 1].Format : S.Format;
            var format = picked != S.Format ? picked : EmailSaver.FormatOf(dlg.FileName, picked);
            var path = EmailSaver.WithExtension(dlg.FileName, format);
            Remember(Path.GetDirectoryName(path));
            await SaveAllAsync(owner, main, what, _ => Path.GetDirectoryName(path) ?? "", format, exactPath: path);
            return;
        }
        var pick = new OpenFolderDialog { Title = $"Save {count} emails to…", InitialDirectory = start };
        if (pick.ShowDialog(owner) != true) return;
        Remember(pick.FolderName);
        await SaveAllAsync(owner, main, what, _ => pick.FolderName, S.Format);
    }

    private static void Remember(string? folder)
    {
        if (string.IsNullOrWhiteSpace(folder) || string.Equals(S.LastFolder, folder, StringComparison.OrdinalIgnoreCase)) return;
        S.LastFolder = folder;
        try { E.Settings.Save(notify: false); } catch (Exception ex) { Log.Warn("save folder: " + ex.Message); }
    }

    /// <summary>To the save folder or a favourite place, with the sub-folders chosen in Settings.</summary>
    public static Task ToFolderAsync(Window owner, MainViewModel main, List<List<MessageRow>> what, string folder) =>
        SaveAllAsync(owner, main, what, row => EmailSaver.FolderFor(folder, S.SubFolders, row, E.AccountById(row.AccountId)?.Email ?? ""), S.Format);

    /// <summary>The files the last save wrote (the smoke test reads this).</summary>
    public static IReadOnlyList<string> LastSaved { get; private set; } = Array.Empty<string>();

    private static async Task SaveAllAsync(Window owner, MainViewModel main, List<List<MessageRow>> what, Func<MessageRow, string> folderFor, SaveFormat format, string? exactPath = null)
    {
        var total = what.Sum(g => g.Count);
        if (total == 0) return;
        if (format == SaveFormat.Pdf && !EmailPdf.Available) { ReportError(EmailSaver.SaveEmailWords, EmailPdf.NeedsRuntime); return; }
        if (total > 3 || what.Any(g => g.Any(r => !r.BodyCached))) main.ShowNote(total == 1 ? EmailSaver.Getting : $"Saving {total} emails…", 4);
        var saved = new List<string>();
        var failed = 0;
        string? firstError = null;
        using var cts = new CancellationTokenSource(TimeSpan.FromMinutes(10));
        foreach (var group in what)
        {
            // Every email of the conversation, whole (fetched from the server when it is not on this PC yet).
            var loaded = new List<(MessageRow Row, MimeMessage Mime)>();
            foreach (var row in group)
            {
                try
                {
                    var mime = await Loader(row, cts.Token);
                    if (mime == null) { failed++; firstError ??= "The email could not be fetched — check the connection and try again."; }
                    else loaded.Add((row, mime));
                }
                catch (Exception ex) { failed++; firstError ??= ex.Message; Log.Warn("save email (fetch): " + ex.Message); }
            }
            if (loaded.Count == 0) continue;
            try
            {
                if (format == SaveFormat.Pdf)
                {
                    // A conversation is one PDF, named after its newest email (design SE2).
                    var last = loaded[^1].Row;
                    var folder = folderFor(last);
                    Directory.CreateDirectory(folder);
                    var path = EmailSaver.Unique(exactPath ?? Path.Combine(folder, EmailSaver.FileName(last, S.Naming, SaveFormat.Pdf)));
                    await EmailPdf.WriteAsync(EmailSaver.HtmlOfConversation(loaded, AllowRemote(group)), path, cts.Token);
                    if (S.AttachmentsBeside)
                        foreach (var (_, mime) in loaded) await EmailSaver.SaveAttachmentsAsync(mime, path, cts.Token, intoFolder: AttachmentFolder(path, loaded.Count > 1));
                    saved.Add(path);
                    continue;
                }
                foreach (var (row, mime) in loaded)
                {
                    var path = exactPath ?? Path.Combine(folderFor(row), EmailSaver.FileName(row, S.Naming, format));
                    var done = await EmailSaver.SaveAsync(row, mime, path, format, S.AttachmentsBeside, AllowRemote(new[] { row }), cts.Token);
                    saved.Add(done.Path);
                }
            }
            catch (Exception ex)
            {
                failed += loaded.Count;
                firstError ??= ex.Message;
                Log.Warn("save email: " + ex.Message);
            }
        }
        LastSaved = saved;
        if (saved.Count > 0)
        {
            var folders = saved.Select(p => Path.GetDirectoryName(p) ?? "").Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            var where = folders.Count == 1 ? folders[0] : CommonFolder(folders);
            var text = EmailSaver.SavedText(saved.Count, where);
            if (S.ShowOpenFolder) main.ShowLinkToast(text, saved.Count == 1 ? "Show file" : "Open folder", () => Reveal(saved.Count == 1 ? saved[0] : null, where));
            else main.ShowNote(text);
        }
        if (failed > 0)
            ReportError(EmailSaver.SaveEmailWords, (failed == 1 ? "1 email was not saved." : $"{failed} emails were not saved.") + (firstError is { Length: > 0 } ? "\n\n" + firstError : ""));
    }

    /// <summary>The attachments folder of a PDF: one folder for the whole conversation.</summary>
    private static string? AttachmentFolder(string pdfPath, bool shared) =>
        shared ? Path.Combine(Path.GetDirectoryName(pdfPath) ?? "", Path.GetFileNameWithoutExtension(pdfPath) + " attachments") : null;

    private static string CommonFolder(List<string> folders)
    {
        var common = folders[0];
        foreach (var f in folders.Skip(1))
            while (common.Length > 0 && !f.StartsWith(common, StringComparison.OrdinalIgnoreCase)) common = Path.GetDirectoryName(common) ?? "";
        return common.Length > 0 ? common : folders[0];
    }

    /// <summary>Opens File Explorer on the folder, with the file picked when there is one.</summary>
    public static void Reveal(string? file, string folder)
    {
        try
        {
            if (file != null && File.Exists(file)) Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{file}\"") { UseShellExecute = true });
            else if (Directory.Exists(folder)) Process.Start(new ProcessStartInfo(folder) { UseShellExecute = true });
        }
        catch (Exception ex) { Log.Warn("open folder: " + ex.Message); }
    }

    // ── dragging an email out of Magpie (design SE1 D) ──


    /// <summary>The folder the dragged copies are made in; folders of earlier drags are removed first.</summary>
    private static string DragFolder()
    {
        var root = Path.Combine(Path.GetTempPath(), "Magpie drag");
        try
        {
            if (Directory.Exists(root))
                foreach (var old in Directory.GetDirectories(root).Where(d => Directory.GetCreationTimeUtc(d) < DateTime.UtcNow.AddHours(-1)))
                    Directory.Delete(old, recursive: true);
        }
        catch (Exception ex) { Log.Warn("drag folder: " + ex.Message); }
        var dir = Path.Combine(root, Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(dir);
        return dir;
    }

    /// <summary>
    /// The files a drag out of the list carries: a named copy of each email's message file. Only emails that are whole
    /// on this PC can be dragged (the file has to exist when the drag starts); <paramref name="missing"/> counts the rest
    /// of the first <see cref="EmailSaver.MaxDragged"/>, <paramref name="overLimit"/> the emails beyond them.
    /// </summary>
    public static List<string> DragFiles(List<List<MessageRow>> what, out int missing, out int overLimit)
    {
        missing = overLimit = 0;
        var files = new List<string>();
        if (!S.DragOut) return files;
        var all = what.SelectMany(g => g).ToList();
        overLimit = Math.Max(0, all.Count - EmailSaver.MaxDragged);
        var rows = all.Take(EmailSaver.MaxDragged).ToList();
        string? dir = null;
        foreach (var row in rows)
        {
            var source = E.Paths.MimePath(row.AccountId, row.Id);
            if (!File.Exists(source)) { missing++; continue; }
            try
            {
                dir ??= DragFolder();
                var target = EmailSaver.Unique(Path.Combine(dir, EmailSaver.FileName(row, S.Naming, SaveFormat.Eml)));
                File.Copy(source, target);
                files.Add(target);
            }
            catch (Exception ex) { missing++; Log.Warn("drag email: " + ex.Message); }
        }
        return files;
    }
}
