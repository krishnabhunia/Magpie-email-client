using Avalonia.Controls;
using Avalonia.Platform.Storage;
using Magpie.Core;
using Magpie.Core.Mail;
using Magpie.Core.Models;
using Magpie.Mac.ViewModels;

namespace Magpie.Mac.Services;

/// <summary>
/// Designs SE1–SE2 on the Mac: File → Save Email As… (⌘S) and the same line on a right-click in the list. An email is
/// saved as an email file (.eml, attachments inside) or as text; PDF, web page, favourite places and dragging an
/// email out are on Windows for now.
/// </summary>
public static class MacSaveEmail
{
    private static MailEngine E => AppServices.Engine;
    public static SaveEmailSettings S => E.Config.SaveEmails ??= new();

    public const string Words = "Save Email As…";

    /// <summary>The two types the Mac app writes; the type from Settings first.</summary>
    public static readonly SaveFormat[] Formats = { SaveFormat.Eml, SaveFormat.Text };

    /// <summary>The type a save starts with: Text when Settings says so, else an email file.</summary>
    public static SaveFormat Format => S.Format == SaveFormat.Text ? SaveFormat.Text : SaveFormat.Eml;

    /// <summary>
    /// One email per Message-ID, oldest first (Gmail keeps a copy in All Mail). A reply still being written is not one
    /// of the conversation's emails, unless the conversation is only drafts.
    /// </summary>
    public static List<MessageRow> Emails(string accountId, string threadKey)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var all = E.Store.GetThread(accountId, threadKey).Where(r => string.IsNullOrEmpty(r.MessageId) || seen.Add(r.MessageId)).OrderBy(r => r.Date).ToList();
        var sent = all.Where(r => !r.Flags.HasFlag(MessageFlags.Draft)).ToList();
        return sent.Count > 0 ? sent : all;
    }

    private static FilePickerFileType TypeOf(SaveFormat f)
    {
        var def = EmailSaver.Formats.First(x => x.Format == f);
        return new FilePickerFileType(def.Label) { Patterns = new[] { "*" + def.Extension } };
    }

    /// <summary>Asks where (one email: a file and its type; a conversation: a folder), fetches what is missing, saves.</summary>
    public static async Task SaveAsAsync(Window owner, MainViewModel main, IReadOnlyList<MessageRow> rows)
    {
        if (rows.Count == 0) { main.ShowNote("Open an email first to save it."); return; }
        var start = Directory.Exists(S.LastFolder) ? await owner.StorageProvider.TryGetFolderFromPathAsync(S.LastFolder) : null;
        string? file = null, folder = null;
        var format = Format;
        if (rows.Count == 1)
        {
            var picked = await owner.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Save Email", SuggestedFileName = EmailSaver.BaseName(rows[0], S.Naming), DefaultExtension = EmailSaver.Extension(format).TrimStart('.'),
                FileTypeChoices = Formats.OrderBy(f => f == format ? 0 : 1).Select(TypeOf).ToList(), SuggestedStartLocation = start, ShowOverwritePrompt = true,
            });
            file = picked?.TryGetLocalPath();
            if (file == null) return;
            if (Path.GetExtension(file).Length == 0) file += EmailSaver.Extension(format);
            format = EmailSaver.FormatOf(file, format) == SaveFormat.Text ? SaveFormat.Text : SaveFormat.Eml;
            folder = Path.GetDirectoryName(file);
        }
        else
        {
            var picked = await owner.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = $"Save {rows.Count} emails to…", AllowMultiple = false, SuggestedStartLocation = start });
            folder = picked.FirstOrDefault()?.TryGetLocalPath();
            if (folder == null) return;
        }
        if (!string.IsNullOrEmpty(folder) && !string.Equals(folder, S.LastFolder, StringComparison.Ordinal))
        {
            S.LastFolder = folder;
            try { E.Settings.Save(notify: false); } catch (Exception ex) { Log.Warn("save folder: " + ex.Message); }
        }
        var (saved, failed, error) = await SaveAsync(rows, r => file ?? Path.Combine(folder!, EmailSaver.FileName(r, S.Naming, format)), format, overwrite: file != null);
        if (saved > 0) main.ShowNote(EmailSaver.SavedText(saved, folder ?? ""));
        if (failed > 0) await Dialogs.Error("Save Email", (failed == 1 ? "1 email was not saved." : $"{failed} emails were not saved.") + (error.Length > 0 ? "\n\n" + error : ""), owner);
    }

    /// <summary>Writes each email to the path given for it; an email that is not on this Mac yet is fetched first.</summary>
    public static async Task<(int Saved, int Failed, string Error)> SaveAsync(IReadOnlyList<MessageRow> rows, Func<MessageRow, string> pathFor, SaveFormat format, bool overwrite = false)
    {
        int saved = 0, failed = 0;
        var error = "";
        using var cts = new CancellationTokenSource(TimeSpan.FromMinutes(10));
        foreach (var row in rows)
        {
            try
            {
                var (_, mime) = await E.LoadAsync(row, needMime: true, cts.Token);
                if (mime == null) { failed++; if (error.Length == 0) error = "The email could not be fetched — check the connection and try again."; continue; }
                await EmailSaver.SaveAsync(row, mime, pathFor(row), format, S.AttachmentsBeside, allowRemote: false, cts.Token, overwrite);
                saved++;
            }
            catch (Exception ex)
            {
                failed++;
                if (error.Length == 0) error = ex.Message;
                Log.Warn("save email: " + ex.Message);
            }
        }
        return (saved, failed, error);
    }
}
