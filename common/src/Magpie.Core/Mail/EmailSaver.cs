using System.Globalization;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Magpie.Core.Models;
using MimeKit;

namespace Magpie.Core.Mail;

/// <summary>Design SE1: the kind of file an email is saved as.</summary>
public enum SaveFormat { Eml = 0, Pdf = 1, Html = 2, Text = 3 }

/// <summary>Design SE2: how the saved file is named.</summary>
public enum SaveNaming { DateSenderSubject = 0, SubjectDate = 1, SenderSubjectDate = 2 }

/// <summary>Design SE2: sub-folders Magpie makes inside the save folder.</summary>
public enum SaveSubFolders { None = 0, Month = 1, Account = 2, Sender = 3 }

/// <summary>Design SE1 (OP2): what the Save button does.</summary>
public enum SaveButtonMode
{
    /// <summary>Saves to the save folder; its ▾ has Save as… and the favourite places (the default).</summary>
    SaveMenu = 0,
    /// <summary>Always asks where.</summary>
    AlwaysAsk = 1,
    /// <summary>Only saves to the save folder; no menu.</summary>
    FolderOnly = 2,
}

/// <summary>A favourite place of "Save to" (design SE1 C).</summary>
public sealed class SavePlace
{
    public string Name { get; set; } = "";
    public string Path { get; set; } = "";
    public SavePlace Clone() => (SavePlace)MemberwiseClone();
}

/// <summary>Designs SE1–SE2 (OP2): Settings → General → Saving emails.</summary>
public sealed class SaveEmailSettings
{
    public const int MaxPlaces = 5;

    /// <summary>The save folder; empty = <see cref="EmailSaver.DefaultFolder"/>.</summary>
    public string Folder { get; set; } = "";
    public SaveFormat Format { get; set; } = SaveFormat.Eml;
    public SaveNaming Naming { get; set; } = SaveNaming.DateSenderSubject;
    public SaveSubFolders SubFolders { get; set; } = SaveSubFolders.None;
    /// <summary>With PDF, web page or text: the attachments go in a folder beside the file.</summary>
    public bool AttachmentsBeside { get; set; } = true;
    public bool ShowOpenFolder { get; set; } = true;
    public List<SavePlace> Places { get; set; } = new();
    public SaveButtonMode Button { get; set; } = SaveButtonMode.SaveMenu;
    /// <summary>Design SE1 D: an email can be dragged from the list onto a folder outside Magpie.</summary>
    public bool DragOut { get; set; } = true;
    /// <summary>Where Save as… opened last (not a setting the user sees).</summary>
    public string LastFolder { get; set; } = "";

    public void Normalise()
    {
        Folder = (Folder ?? "").Trim();
        LastFolder = (LastFolder ?? "").Trim();
        if (!Enum.IsDefined(Format)) Format = SaveFormat.Eml;
        if (!Enum.IsDefined(Naming)) Naming = SaveNaming.DateSenderSubject;
        if (!Enum.IsDefined(SubFolders)) SubFolders = SaveSubFolders.None;
        if (!Enum.IsDefined(Button)) Button = SaveButtonMode.SaveMenu;
        Places = (Places ?? new()).Where(p => p != null && !string.IsNullOrWhiteSpace(p.Path))
            .Select(p => new SavePlace { Path = p.Path.Trim(), Name = string.IsNullOrWhiteSpace(p.Name) ? EmailSaver.PlaceName(p.Path) : p.Name.Trim() })
            .GroupBy(p => p.Path, StringComparer.OrdinalIgnoreCase).Select(g => g.First()).Take(MaxPlaces).ToList();
    }

    public SaveEmailSettings Clone()
    {
        var c = (SaveEmailSettings)MemberwiseClone();
        c.Places = Places.Select(p => p.Clone()).ToList();
        return c;
    }
}

/// <summary>What one save produced.</summary>
public sealed record SavedEmail(string Path, string? AttachmentFolder, int Attachments);

/// <summary>
/// Designs SE1–SE2: an email saved as a file in a place the user chooses — the names, folders and file contents.
/// The PDF itself is made by the app (it needs a web view); this class gives it the page to print.
/// </summary>
public static class EmailSaver
{
    public const string SaveWords = "Save";
    public const string SaveAsWords = "Save as…";
    public const string SaveEmailWords = "Save email";
    public const string SaveToHeading = "Save to";
    public const string ButtonTip = "Save this email as a file";
    public const string Getting = "Getting the whole email…";
    public const int MaxNameLength = 120;

    public static readonly (SaveFormat Format, string Label, string Extension, string Filter)[] Formats =
    {
        (SaveFormat.Eml, "Email file (.eml)", ".eml", "Email file (*.eml)|*.eml"),
        (SaveFormat.Pdf, "PDF (.pdf)", ".pdf", "PDF (*.pdf)|*.pdf"),
        (SaveFormat.Html, "Web page (.html)", ".html", "Web page (*.html)|*.html"),
        (SaveFormat.Text, "Text (.txt)", ".txt", "Text (*.txt)|*.txt"),
    };

    public static readonly (SaveNaming Naming, string Label)[] Namings =
    {
        (SaveNaming.DateSenderSubject, "Date – Sender – Subject"),
        (SaveNaming.SubjectDate, "Subject – Date"),
        (SaveNaming.SenderSubjectDate, "Sender – Subject – Date"),
    };

    public static readonly (SaveSubFolders Sub, string Label)[] SubFolderChoices =
    {
        (SaveSubFolders.None, "None"),
        (SaveSubFolders.Month, "By month (2026-12)"),
        (SaveSubFolders.Account, "By account"),
        (SaveSubFolders.Sender, "By sender"),
    };

    public static readonly (SaveButtonMode Mode, string Label)[] ButtonChoices =
    {
        (SaveButtonMode.SaveMenu, "Save to my folder; ▾ has Save as… and my places (default)"),
        (SaveButtonMode.AlwaysAsk, "Always ask where"),
        (SaveButtonMode.FolderOnly, "Only save to my folder"),
    };

    public static string Extension(SaveFormat f) => Formats.First(x => x.Format == f).Extension;
    public static string Filter(SaveFormat first) => string.Join("|", Formats.OrderBy(x => x.Format == first ? 0 : 1).Select(x => x.Filter));
    public static SaveFormat FormatOf(string path, SaveFormat fallback)
    {
        var ext = System.IO.Path.GetExtension(path ?? "");
        return Formats.FirstOrDefault(x => string.Equals(x.Extension, ext, StringComparison.OrdinalIgnoreCase)) is { Extension: not null } hit ? hit.Format
            : string.Equals(ext, ".htm", StringComparison.OrdinalIgnoreCase) ? SaveFormat.Html : fallback;
    }

    /// <summary>
    /// <paramref name="path"/> with the extension of <paramref name="format"/>: a save window can hand back the name
    /// with the extension of another type (the type was changed in its list), or with none we know.
    /// </summary>
    public static string WithExtension(string path, SaveFormat format)
    {
        var ext = System.IO.Path.GetExtension(path);
        var wanted = Extension(format);
        if (string.Equals(ext, wanted, StringComparison.OrdinalIgnoreCase) || (format == SaveFormat.Html && string.Equals(ext, ".htm", StringComparison.OrdinalIgnoreCase))) return path;
        var known = string.Equals(ext, ".htm", StringComparison.OrdinalIgnoreCase) || Formats.Any(f => string.Equals(f.Extension, ext, StringComparison.OrdinalIgnoreCase));
        return known ? System.IO.Path.ChangeExtension(path, wanted) : path + wanted;
    }

    /// <summary>Documents\Magpie emails — used until a save folder is chosen.</summary>
    public static string DefaultFolder() => System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Magpie emails");

    public static string BaseFolder(SaveEmailSettings s) => string.IsNullOrWhiteSpace(s.Folder) ? DefaultFolder() : s.Folder;

    /// <summary>The last part of a folder path, as the name of a favourite place.</summary>
    public static string PlaceName(string path)
    {
        var trimmed = (path ?? "").Trim().TrimEnd('\\', '/');
        var cut = trimmed.LastIndexOfAny(new[] { '\\', '/' });   // either separator, whichever computer the path was typed on
        var name = cut >= 0 ? trimmed[(cut + 1)..] : trimmed;
        return string.IsNullOrWhiteSpace(name) ? trimmed : name;
    }

    private static readonly char[] Forbidden = { '<', '>', ':', '"', '/', '\\', '|', '?', '*' };
    private static readonly HashSet<string> Reserved = new(StringComparer.OrdinalIgnoreCase)
        { "CON", "PRN", "AUX", "NUL", "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9", "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9" };

    /// <summary>One part of a file or folder name: no character Windows or macOS refuses, no control characters, no dot or space at the end.</summary>
    public static string Clean(string? part, int max = MaxNameLength)
    {
        var sb = new StringBuilder();
        foreach (var ch in (part ?? "").Normalize(NormalizationForm.FormC))
        {
            if (char.IsControl(ch)) { sb.Append(' '); continue; }
            sb.Append(Array.IndexOf(Forbidden, ch) >= 0 ? ' ' : ch);
        }
        var text = Regex.Replace(sb.ToString(), @"\s+", " ").Trim().TrimEnd('.', ' ');
        if (text.Length > max) text = text[..max].TrimEnd('.', ' ');
        if (Reserved.Contains(text)) text = "_" + text;
        return text;
    }

    private static string Sender(MessageRow row) => Clean(string.IsNullOrWhiteSpace(row.FromName) ? row.FromAddress : row.FromName, 40);

    /// <summary>"2026-12-05 1432 - Rahul Mehta - Q3 report pack" (no extension), in the order chosen in Settings.</summary>
    public static string BaseName(MessageRow row, SaveNaming naming)
    {
        var when = row.Date == default ? "" : row.Date.ToLocalTime().ToString("yyyy-MM-dd HHmm", CultureInfo.InvariantCulture);
        var sender = Sender(row);
        var subject = Clean(string.IsNullOrWhiteSpace(row.Subject) ? "(no subject)" : row.Subject, 80);
        var parts = naming switch
        {
            SaveNaming.SubjectDate => new[] { subject, when },
            SaveNaming.SenderSubjectDate => new[] { sender, subject, when },
            _ => new[] { when, sender, subject },
        };
        var name = Clean(string.Join(" - ", parts.Where(p => p.Length > 0)));
        return name.Length == 0 ? "email" : name;
    }

    public static string FileName(MessageRow row, SaveNaming naming, SaveFormat format) => BaseName(row, naming) + Extension(format);

    /// <summary>The folder an email goes to under <paramref name="baseFolder"/>, with the sub-folders chosen in Settings.</summary>
    public static string FolderFor(string baseFolder, SaveSubFolders sub, MessageRow row, string accountEmail)
    {
        var child = sub switch
        {
            SaveSubFolders.Month => row.Date == default ? "" : row.Date.ToLocalTime().ToString("yyyy-MM", CultureInfo.InvariantCulture),
            SaveSubFolders.Account => Clean(accountEmail, 80),
            SaveSubFolders.Sender => Sender(row),
            _ => "",
        };
        return child.Length == 0 ? baseFolder : System.IO.Path.Combine(baseFolder, child);
    }

    /// <summary>A path nobody has yet: "name.eml", then "name (2).eml", "name (3).eml"…</summary>
    public static string Unique(string path, Func<string, bool>? exists = null)
    {
        exists ??= p => File.Exists(p) || Directory.Exists(p);
        if (!exists(path)) return path;
        var dir = System.IO.Path.GetDirectoryName(path) ?? "";
        var stem = System.IO.Path.GetFileNameWithoutExtension(path);
        var ext = System.IO.Path.GetExtension(path);
        for (var n = 2; n < 10_000; n++)
        {
            var candidate = System.IO.Path.Combine(dir, $"{stem} ({n}){ext}");
            if (!exists(candidate)) return candidate;
        }
        return System.IO.Path.Combine(dir, $"{stem} ({Guid.NewGuid():N}){ext}");
    }

    // ── file contents ──

    private static string Line(string label, string? value) => string.IsNullOrWhiteSpace(value) ? "" : $"{label}: {value.Trim()}\r\n";

    /// <summary>The header lines every saved text / page starts with.</summary>
    private static List<(string Label, string Value)> Head(MessageRow row)
    {
        var from = string.IsNullOrWhiteSpace(row.FromName) ? row.FromAddress : $"{row.FromName} <{row.FromAddress}>";
        var list = new List<(string, string)> { ("From", from), ("To", row.To), ("Cc", row.Cc), ("Bcc", row.Bcc) };
        if (row.Date != default) list.Add(("Date", row.Date.ToLocalTime().ToString("ddd d MMM yyyy, HH:mm", CultureInfo.InvariantCulture)));
        list.Add(("Subject", row.Subject));
        return list.Where(x => !string.IsNullOrWhiteSpace(x.Item2)).ToList();
    }

    private static string BodyText(MimeMessage mime)
    {
        if (!string.IsNullOrWhiteSpace(mime.TextBody)) return mime.TextBody!;
        if (string.IsNullOrWhiteSpace(mime.HtmlBody)) return "";
        var text = Regex.Replace(mime.HtmlBody!, @"<(script|style)\b[\s\S]*?</\1\s*>", "", RegexOptions.IgnoreCase);
        text = Regex.Replace(text, @"<\s*(br|/p|/div|/tr|/h[1-6]|/li)\b[^>]*>", "\n", RegexOptions.IgnoreCase);
        text = WebUtility.HtmlDecode(Regex.Replace(text, "<[^>]+>", ""));
        return Regex.Replace(text.Replace("\r", ""), @"\n{3,}", "\n\n").Trim();
    }

    /// <summary>Real attachments (not the pictures shown inside the text), with a file name each.</summary>
    public static List<(string Name, MimeEntity Part)> Attachments(MimeMessage mime)
    {
        var html = mime.HtmlBody ?? "";
        var list = new List<(string, MimeEntity)>();
        foreach (var entity in mime.BodyParts)
        {
            if (entity is MessagePart mp) { list.Add((Clean(mp.Message?.Subject ?? "message", 100) + ".eml", mp)); continue; }
            if (entity is not MimePart part) continue;
            // Only a picture shown inside the text is left out; a document the text merely links to by content id stays an attachment.
            var inlinePicture = part.ContentType.IsMimeType("image", "*") && !string.IsNullOrEmpty(part.ContentId)
                && html.Contains("cid:" + part.ContentId.Trim('<', '>'), StringComparison.OrdinalIgnoreCase);
            if (inlinePicture || (!part.IsAttachment && string.IsNullOrEmpty(part.FileName))) continue;
            // The name as the sender gave it, without any folder part; never trusted as a path.
            var raw = part.FileName ?? "";
            raw = raw[(raw.LastIndexOfAny(new[] { '\\', '/' }) + 1)..];
            var dot = raw.LastIndexOf('.');
            var name = Clean(dot > 0 ? raw[..dot] : raw, 100);
            var ext = dot > 0 ? Clean(raw[dot..], 16) : "";
            list.Add(((name.Length == 0 ? "attachment" : name) + (ext.Length > 1 ? ext : ""), part));
        }
        return list;
    }

    /// <summary>The email as plain text, with From / To / Date / Subject on top and the attachments' names at the end.</summary>
    public static string TextOf(MessageRow row, MimeMessage mime)
    {
        var sb = new StringBuilder();
        foreach (var (label, value) in Head(row)) sb.Append(Line(label, value));
        sb.Append("\r\n").Append(BodyText(mime).Replace("\r\n", "\n").Replace("\n", "\r\n")).Append("\r\n");
        var files = Attachments(mime);
        if (files.Count > 0) sb.Append("\r\nAttachments: ").Append(string.Join(", ", files.Select(f => f.Name))).Append("\r\n");
        return sb.ToString();
    }

    /// <summary>The pictures shown inside the email, by content id, as data: addresses.</summary>
    public static Dictionary<string, string> InlineImages(MimeMessage mime)
    {
        var images = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var part in mime.BodyParts.OfType<MimePart>())
        {
            if (string.IsNullOrEmpty(part.ContentId) || part.Content == null || !part.ContentType.IsMimeType("image", "*")) continue;
            using var ms = new MemoryStream();
            part.Content.DecodeTo(ms);
            if (ms.Length > 8 * 1024 * 1024) continue;
            images[part.ContentId.Trim('<', '>')] = $"data:{part.ContentType.MimeType};base64,{Convert.ToBase64String(ms.ToArray())}";
        }
        return images;
    }

    private static readonly Regex TemplateEnd = new(@"</\s*template\b[^>]*>", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    /// <summary>
    /// An email's own HTML in a style scope of its own (a shadow root, declared in the markup, no script): the email's
    /// stylesheets can restyle neither the header lines above it nor the other emails of the page, and the page's
    /// styles do not reach in. The reader does the same with one frame per email; a frame would be cut off in print.
    /// Needs a browser from 2023 on (Chrome / Edge 111, Safari 16.4, Firefox 123).
    /// </summary>
    private static string Scoped(string emailHtml) =>
        "<div class=\"mp-mail\"><template shadowrootmode=\"open\"><style>:host{display:block}img{max-width:100%;height:auto}</style>"
        + TemplateEnd.Replace(emailHtml, "") + "</template></div>";

    /// <summary>
    /// The email as one web page that needs nothing else: the header lines, then the cleaned text with its own pictures
    /// inside the file. Used for "Web page (.html)" and as the page a PDF is printed from. Scripts never get in.
    /// </summary>
    public static string HtmlOf(MessageRow row, MimeMessage mime, bool allowRemote)
    {
        string body;
        if (!string.IsNullOrWhiteSpace(mime.HtmlBody)) body = Scoped(HtmlRenderer.SanitizeBody(mime.HtmlBody!, InlineImages(mime), allowRemote, logFailure: false).html);
        else body = "<pre style=\"white-space:pre-wrap;font:inherit;margin:0\">" + WebUtility.HtmlEncode(mime.TextBody ?? "") + "</pre>";
        var sb = new StringBuilder();
        sb.Append("<!doctype html>\n<html><head><meta charset=\"utf-8\"><title>").Append(WebUtility.HtmlEncode(row.Subject)).Append("</title>\n")
          .Append("<style>body{font-family:'Segoe UI',Arial,sans-serif;font-size:14px;color:#111;margin:24px}table.mp-head{border-collapse:collapse;margin:0 0 14px}")
          .Append("table.mp-head td{padding:2px 10px 2px 0;vertical-align:top;font-size:13px}table.mp-head td.l{color:#555;white-space:nowrap}hr.mp{border:0;border-top:1px solid #ccc;margin:0 0 16px}")
          .Append("img{max-width:100%}@media print{body{margin:0}}</style></head><body>\n<table class=\"mp-head\">");
        foreach (var (label, value) in Head(row))
            sb.Append("<tr><td class=\"l\">").Append(label).Append("</td><td>").Append(label == "Subject" ? "<b>" + WebUtility.HtmlEncode(value) + "</b>" : WebUtility.HtmlEncode(value)).Append("</td></tr>");
        var files = Attachments(mime);
        if (files.Count > 0) sb.Append("<tr><td class=\"l\">Attachments</td><td>").Append(WebUtility.HtmlEncode(string.Join(", ", files.Select(f => f.Name)))).Append("</td></tr>");
        sb.Append("</table>\n<hr class=\"mp\">\n").Append(body).Append("\n</body></html>\n");
        return sb.ToString();
    }

    /// <summary>Several emails of a conversation as one page (for one PDF), oldest first.</summary>
    public static string HtmlOfConversation(IReadOnlyList<(MessageRow Row, MimeMessage Mime)> emails, bool allowRemote)
    {
        if (emails.Count == 1) return HtmlOf(emails[0].Row, emails[0].Mime, allowRemote);
        var sb = new StringBuilder();
        var first = true;
        foreach (var (row, mime) in emails)
        {
            var page = HtmlOf(row, mime, allowRemote);
            var open = page.IndexOf("<body>", StringComparison.Ordinal) + "<body>".Length;
            var close = page.LastIndexOf("</body>", StringComparison.Ordinal);
            if (first) sb.Append(page[..open]);
            else sb.Append("\n<div style=\"page-break-before:always;border-top:2px solid #999;margin:28px 0 20px\"></div>\n");
            sb.Append(page[open..close]);
            first = false;
        }
        return sb.Append("\n</body></html>\n").ToString();
    }

    /// <summary>Writes the attachments into "<file name> attachments" beside <paramref name="filePath"/>; null when there are none.</summary>
    public static async Task<(string? Folder, int Count)> SaveAttachmentsAsync(MimeMessage mime, string filePath, CancellationToken ct, string? intoFolder = null)
    {
        var files = Attachments(mime);
        if (files.Count == 0) return (null, 0);
        var folder = intoFolder ?? Unique(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(filePath) ?? "", System.IO.Path.GetFileNameWithoutExtension(filePath) + " attachments"));
        Directory.CreateDirectory(folder);
        foreach (var (name, part) in files)
        {
            ct.ThrowIfCancellationRequested();
            var target = Unique(System.IO.Path.Combine(folder, name));
            await using var stream = File.Create(target);
            if (part is MessagePart mp && mp.Message != null) await mp.Message.WriteToAsync(stream, ct);
            else if (part is MimePart p && p.Content != null) await p.Content.DecodeToAsync(stream, ct);
        }
        return (folder, files.Count);
    }

    /// <summary>
    /// Saves one email as .eml, web page or text at <paramref name="path"/> (never over an existing file: the name
    /// gets "(2)"). A PDF is written by the app; ask this for <see cref="HtmlOf"/> instead. The file is written under
    /// a temporary name first, so nothing half-written is left behind. <paramref name="overwrite"/> is for a save panel
    /// that has already asked "Replace?" (macOS).
    /// </summary>
    public static async Task<SavedEmail> SaveAsync(MessageRow row, MimeMessage mime, string path, SaveFormat format, bool attachmentsBeside, bool allowRemote, CancellationToken ct, bool overwrite = false)
    {
        if (format == SaveFormat.Pdf) throw new ArgumentException("A PDF is made by the app, from HtmlOf.", nameof(format));
        var folder = System.IO.Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);
        if (!overwrite) path = Unique(path);
        var temp = path + ".part";
        try
        {
            if (format == SaveFormat.Eml)
            {
                await using var stream = File.Create(temp);
                await mime.WriteToAsync(stream, ct);
            }
            else await File.WriteAllTextAsync(temp, format == SaveFormat.Html ? HtmlOf(row, mime, allowRemote) : TextOf(row, mime), new UTF8Encoding(encoderShouldEmitUTF8Identifier: format == SaveFormat.Text), ct);
            File.Move(temp, path, overwrite);
        }
        catch
        {
            try { if (File.Exists(temp)) File.Delete(temp); } catch { /* nothing more to do */ }
            throw;
        }
        if (row.Date != default) { try { File.SetLastWriteTime(path, row.Date.LocalDateTime); } catch { /* the date of the file is a nicety */ } }
        var (attFolder, count) = format != SaveFormat.Eml && attachmentsBeside ? await SaveAttachmentsAsync(mime, path, ct) : (null, 0);
        return new SavedEmail(path, attFolder, count);
    }

    /// <summary>The most emails one drag out of the list carries: their files are copied while the mouse is held (design SE1 D).</summary>
    public const int MaxDragged = 50;

    /// <summary>
    /// What to say about a drag that could not carry everything — emails that are not whole on this computer yet
    /// (<paramref name="missing"/>) or beyond <see cref="MaxDragged"/> (<paramref name="overLimit"/>); "" when it carried all.
    /// </summary>
    public static string DragNote(int carried, int missing, int overLimit)
    {
        if (missing <= 0 && overLimit <= 0) return "";
        if (carried == 0 && overLimit <= 0)
            return missing == 1 ? "This email is not whole on this PC yet — open it or use Save, then drag it." : "These emails are not whole on this PC yet — use Save instead.";
        var parts = new List<string>();
        if (missing > 0) parts.Add(missing == 1 ? "1 email is not whole on this PC yet" : $"{missing} emails are not whole on this PC yet");
        if (overLimit > 0) parts.Add($"a drag carries at most {MaxDragged} emails ({overLimit} more left out)");
        var text = string.Join("; ", parts);
        return char.ToUpperInvariant(text[0]) + text[1..] + ". Use Save for the rest.";
    }

    /// <summary>"Saved to D:\Emails\2026-12", "Saved 3 emails to D:\Emails".</summary>
    public static string SavedText(int emails, string folder) => emails == 1 ? $"Saved to {folder}" : $"Saved {emails} emails to {folder}";
}
