using System.Reflection;
using System.Collections.ObjectModel;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Magpie.App.Services;
using Magpie.Core;
using Magpie.Core.Ai;
using Magpie.Core.Mail;
using Magpie.Core.Models;
using Magpie.Core.Security;
using Magpie.Core.Settings;

namespace Magpie.App.ViewModels;

public partial class EditableAccount : ObservableObject
{
    public Account Original { get; private set; }
    /// <summary>After Apply: what was saved becomes the new starting point, so a later Save only sends new changes.</summary>
    public void Accept(Account saved) { Original = saved; MaxOutgoingMessageMb = saved.MaxOutgoingMessageMb; SenderAliasesText = SenderIdentities.Format(saved.SenderAliases); ReplyTo = saved.ReplyTo; }
    public EditableAccount(Account a)
    {
        Original = a;
        _displayName = a.DisplayName;
        _senderAliasesText = SenderIdentities.Format(a.SenderAliases);
        _replyTo = a.ReplyTo;
        _phone = a.Phone;
        _jobTitle = a.JobTitle;
        _company = a.Company;
        _signature = a.Signature;
        _signatureHtml = a.SignatureHtml;
        foreach (var variant in a.SignatureVariants ?? new()) SignatureVariants.Add(new EditableNamedSignature { Name = variant.Name, Html = variant.Html });
        _signatureOnNew = a.SignatureOnNew;
        _signatureOnReplies = a.SignatureOnReplies;
        _color = a.Color;
        _enabled = a.Enabled;
        _syncDays = a.SyncDays;
        _downloadAttachments = a.DownloadAttachments;
        _maxOutgoingMessageMb = a.MaxOutgoingMessageMb;
        DownloadChoices = DownloadChoice.For(a.SyncDays);
    }
    public string Email => Original.Email;
    public string Kind => Original.Kind switch { AccountKind.Gmail => "Gmail", AccountKind.Microsoft => "Outlook / Microsoft 365", _ => "IMAP" }
                          + (Original.Auth == AuthMethod.OAuth2 ? " · signed in with " + (Original.Kind == AccountKind.Gmail ? "Google" : "Microsoft") : " · password");
    public string Servers => $"IMAP {Original.ImapHost}:{Original.ImapPort} · SMTP {Original.SmtpHost}:{Original.SmtpPort}";
    public bool IsImap => Original.Kind == AccountKind.Imap;
    [ObservableProperty] private string _displayName;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(SenderAliasesError))] private string _senderAliasesText;
    public string SenderAliasesError
    {
        get
        {
            try { SenderIdentities.Parse(SenderAliasesText, Email); return ""; }
            catch (FormatException ex) { return ex.Message; }
        }
    }
    /// <summary>Design CW1 (A5): "Replies go to" for new messages, replies and forwards from this account.</summary>
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(ReplyToError))] private string _replyTo;
    public string ReplyToError => ComposeDefaults.ReplyToProblem(ReplyTo);
    /// <summary>Design AC1: your details for this account.</summary>
    [ObservableProperty] private string _phone;
    [ObservableProperty] private string _jobTitle;
    [ObservableProperty] private string _company;
    /// <summary>Only then does "Sign in again" do anything (design AC1).</summary>
    [ObservableProperty] private bool _needsSignIn;
    /// <summary>Q40: "All 1,234 emails from the last 90 days are on this PC" (empty until counted).</summary>
    [ObservableProperty] private string _onThisPc = "";
    /// <summary>Collapsed card in Settings → Accounts (design CL1).</summary>
    [ObservableProperty] private bool _isExpanded;
    [ObservableProperty] private string _signature;
    /// <summary>Rich signature (design B6), edited in Settings → Signatures &amp; replies.</summary>
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(SignaturePlain), nameof(HasSignaturePicture), nameof(HasSignature))] private string _signatureHtml;
    public bool HasSignature => !string.IsNullOrWhiteSpace(SignatureHtml);
    public ObservableCollection<EditableNamedSignature> SignatureVariants { get; } = new();
    public bool HasSignaturePicture => SignatureHtml.Contains("<img", StringComparison.OrdinalIgnoreCase);
    /// <summary>Accounts signed in with Google can copy the signature set in Gmail.</summary>
    public bool CanImportGmailSignature => Original.Kind == AccountKind.Gmail && Original.Auth == AuthMethod.OAuth2;
    [ObservableProperty] private bool _signatureOnNew;
    [ObservableProperty] private bool _signatureOnReplies;
    [ObservableProperty] private bool _isSignatureSelected;
    [ObservableProperty] private string _color;

    /// <summary>Plain-text stand-in for the rich editor when WebView2 isn't available.</summary>
    public string SignaturePlain
    {
        get => MimeText.HtmlToText(SignatureHtml).Trim();
        set => SignatureHtml = string.IsNullOrWhiteSpace(value) ? "" : value.Trim().Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\r\n", "\n").Replace("\n", "<br>");
    }
    [ObservableProperty] private bool _enabled;
    /// <summary>Design DS1: "Download emails from the last …" (0 = everything) and whether attachments come too.</summary>
    [ObservableProperty] private int _syncDays;
    [ObservableProperty] private bool _downloadAttachments;
    [ObservableProperty] private int _maxOutgoingMessageMb;
    public DownloadChoice[] DownloadChoices { get; }

    public Account ToAccount(bool tolerateIncomplete = false)
    {
        var a = Original.Clone();
        a.DisplayName = DisplayName.Trim();
        try { a.SenderAliases = SenderIdentities.Parse(SenderAliasesText, a.Email); }
        catch (FormatException) when (tolerateIncomplete) { a.SenderAliases = new(); }
        a.ReplyTo = ReplyToError.Length == 0 ? ReplyTo.Trim() : tolerateIncomplete ? ReplyTo.Trim() : Original.ReplyTo;
        a.Phone = Phone.Trim();
        a.JobTitle = JobTitle.Trim();
        a.Company = Company.Trim();
        a.SignatureHtml = SignatureHtml.Trim();
        a.SignatureVariants = SignatureVariants.Where(s => !string.IsNullOrWhiteSpace(s.Name))
            .Select(s => new NamedSignature { Name = s.Name.Trim(), Html = s.Html }).ToList();
        // The old plain-text field mirrors the rich one, so it never brings back a signature that was cleared.
        if (a.SignatureHtml != Original.SignatureHtml) a.Signature = MimeText.HtmlToText(a.SignatureHtml).Trim();
        a.SignatureOnNew = SignatureOnNew;
        a.SignatureOnReplies = SignatureOnReplies;
        a.Color = Color;
        a.Enabled = Enabled;
        a.SyncDays = DownloadChoice.Normalise(SyncDays);
        a.DownloadAttachments = DownloadAttachments;
        a.MaxOutgoingMessageMb = Math.Clamp(MaxOutgoingMessageMb, 1, 100);
        return a;
    }

    public bool Changed => SenderAliasesText.Trim() != SenderIdentities.Format(Original.SenderAliases).Trim()
                           || ReplyTo.Trim() != Original.ReplyTo
                           || DisplayName.Trim() != Original.DisplayName || SignatureHtml.Trim() != Original.SignatureHtml
                           || !SignatureVariants.Select(s => (s.Name.Trim(), s.Html))
                               .SequenceEqual((Original.SignatureVariants ?? new()).Select(s => (s.Name, s.Html)))
                           || Phone.Trim() != Original.Phone || JobTitle.Trim() != Original.JobTitle || Company.Trim() != Original.Company
                           || SignatureOnNew != Original.SignatureOnNew || SignatureOnReplies != Original.SignatureOnReplies || Color != Original.Color
                           || Enabled != Original.Enabled || SyncDays != Original.SyncDays
                           || DownloadAttachments != Original.DownloadAttachments || MaxOutgoingMessageMb != Original.MaxOutgoingMessageMb;
}

public partial class EditableTag : ObservableObject
{
    [ObservableProperty] private string _name = "";
    [ObservableProperty] private string _color = "#14606E";
}

public partial class EditableQuickReply : ObservableObject
{
    [ObservableProperty] private string _text = "";
}

public partial class EditableTemplate : ObservableObject
{
    [ObservableProperty] private string _category = "";
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(Title))] private string _name = "";
    [ObservableProperty] private string _subject = "";
    [ObservableProperty] private string _body = "";
    /// <summary>Collapsed card (design CL1); a new template starts open.</summary>
    [ObservableProperty] private bool _isExpanded;
    public string Title => string.IsNullOrWhiteSpace(Name) ? "New template" : Name.Trim();
}

public partial class EditableNamedSignature : ObservableObject
{
    [ObservableProperty] private string _name = "New signature";
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(Preview))] private string _html = "";
    public string Preview => string.IsNullOrWhiteSpace(Html) ? "No content yet" : MimeText.HtmlToText(Html).Trim();
}

public sealed record Choice<T>(T Value, string Label);

/// <summary>One row of Settings → Toolbar &amp; buttons (design C3).</summary>
public partial class EditableToolbarButton : ObservableObject
{
    public string Id { get; init; } = "";
    public string Name => ToolbarButtonVm.NameOf(Id);
    public string IconKey => ToolbarButtonVm.IconOf(Id);
    public string Shortcut => ToolbarButtonVm.KeyOf(Id) is { Length: > 0 } k ? k : "—";
    public string ShowLabel => "Show " + Name;
    public string UpLabel => "Move " + Name + " up";
    public string DownLabel => "Move " + Name + " down";
    [ObservableProperty] private bool _visible;
}

/// <summary>An item in the re-orderable Compose → More menu.</summary>
public sealed class EditableComposeMenuItem
{
    public string Id { get; init; } = "";
    public string Name => Appearance.ComposeMoreNames.TryGetValue(Id, out var name) ? name : Id;
    public string UpLabel => "Move " + Name + " up";
    public string DownLabel => "Move " + Name + " down";
}

/// <summary>One main compose-toolbar control; Attach and More always remain available.</summary>
public partial class EditableComposeToolbarButton : ObservableObject
{
    public string Id { get; init; } = "";
    private ComposeToolbarDefinition? Definition => ComposeToolbarCatalog.Definitions.FirstOrDefault(item => item.Id == Id);
    public string Name => Definition?.Name ?? Id;
    public bool CanHide => Definition?.Required != true;
    public string Note => CanHide ? "" : "Always shown";
    public string ShowLabel => "Show " + Name;
    public string UpLabel => "Move " + Name + " up";
    public string DownLabel => "Move " + Name + " down";
    [ObservableProperty] private bool _visible;
}

/// <summary>One line the folder hover card can show (design H2).</summary>
public partial class EditableHoverLine : ObservableObject
{
    public string Id { get; init; } = "";
    public string Name => FolderHoverSettings.NameOf(Id);
    [ObservableProperty] private bool _on;
}

/// <summary>One action a row can offer (design H3): ticked ones show, in this order (at most five).</summary>
public partial class EditableRowAction : ObservableObject
{
    public string Id { get; init; } = "";
    public string Name => ToolbarButtonVm.NameOf(Id);
    public string IconKey => ToolbarButtonVm.IconOf(Id);
    public string UpLabel => "Move " + Name + " up";
    public string DownLabel => "Move " + Name + " down";
    [ObservableProperty] private bool _on;
}

/// <summary>One hit of the Settings search (design SS1).</summary>
public sealed record SettingHit(string Name, string Page, string PageLabel, string Description, string IconKey, string Anchor);

/// <summary>One "Quick setup" button on the AI page (Off · A · B · C · Custom).</summary>
public partial class AiPreset : ObservableObject
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string Description { get; init; } = "";
    [ObservableProperty] private bool _isSelected;
}

/// <summary>Settings window. Edits a copy; Save applies everything at once.</summary>
public partial class SettingsViewModel : ObservableObject
{
    private readonly MailEngine _e = AppServices.Engine;

    [ObservableProperty] private string _page = "General";

    // General
    [ObservableProperty] private bool _smartInbox;
    [ObservableProperty] private bool _markReadOnOpen;
    /// <summary>Design OW1: a double-click (or Enter) on an email opens it in its own window.</summary>
    [ObservableProperty] private bool _openInWindowOnDoubleClick;
    [ObservableProperty] private RemoteImages _remoteImages;
    /// <summary>Design TB1 (T7): empty Trash by itself after 0 (never), 7 or 30 days.</summary>
    [ObservableProperty] private int _emptyTrashAfterDays;
    [ObservableProperty] private int _undoSendSeconds;
    [ObservableProperty] private int _syncIntervalMinutes;
    [ObservableProperty] private bool _closeToTray;
    [ObservableProperty] private bool _startWithWindows;
    // Design CW1: General → Writing emails
    [ObservableProperty] private bool _composeCheckSpelling;
    [ObservableProperty] private bool _composeFoldQuote;
    [ObservableProperty] private bool _composeAttachmentCheck;
    /// <summary>Design RG1 A: emails to two or more people are kept as recent recipient groups.</summary>
    [ObservableProperty] private bool _keepRecentGroups;
    [ObservableProperty] private bool _composeAlwaysReadReceipt;
    [ObservableProperty] private PastedPictureChoice _composePastedPicture;
    public List<Choice<PastedPictureChoice>> PastedPictureChoices { get; } = new()
    {
        new(PastedPictureChoice.Ask, "Ask each time"),
        new(PastedPictureChoice.Inline, "Put it in the message"),
        new(PastedPictureChoice.Attach, "Save and attach it"),
    };
    /// <summary>Settings → General → Writing emails, as Apply would save it.</summary>
    private ComposeDefaults ComposeDefaultsToSave() => new()
    {
        CheckSpelling = ComposeCheckSpelling, FoldQuotedText = ComposeFoldQuote, AttachmentCheck = ComposeAttachmentCheck,
        AlwaysReadReceipt = ComposeAlwaysReadReceipt, PastedPicture = ComposePastedPicture,
    };
    public ObservableCollection<EditableTag> Tags { get; } = new();
    public int[] UndoChoices { get; } = { 0, 5, 10, 20, 30 };
    public int[] IntervalChoices { get; } = { 1, 2, 5, 10, 15, 30, 60 };
    public string[] ColorChoices { get; } = { "#14606E", "#4B3F86", "#B3261E", "#B45309", "#1B6B2E", "#2F5BEA", "#8A5300", "#5A6068" };

    // Gatekeeper (design B7)
    [ObservableProperty] private bool _gatekeeper;
    public ObservableCollection<string> Blocked { get; } = new();
    public bool HasBlocked => Blocked.Count > 0;

    /// <summary>Unblock takes effect at once: future mail from them lands normally (mail already in Spam stays there).</summary>
    [RelayCommand]
    private void Unblock(string? address)
    {
        if (address == null) return;
        _e.Config.Gatekeeper.Blocked.Remove(address);
        _e.Settings.Save(notify: false);
        Blocked.Remove(address);
        OnPropertyChanged(nameof(HasBlocked));
    }

    // Notifications
    [ObservableProperty] private bool _notifications;
    [ObservableProperty] private bool _notifyPeopleOnly;
    [ObservableProperty] private bool _notificationSound;

    // Accounts
    public ObservableCollection<EditableAccount> Accounts { get; } = new();
    [ObservableProperty] private string _googleClientId = "";
    /// <summary>Design SA1: the release brings its own sign-in apps; these fields are only for using your own.</summary>
    public string SignInAppsNote => !string.IsNullOrEmpty(Core.Auth.BuiltInSignIn.GoogleClientId) || !string.IsNullOrEmpty(Core.Auth.BuiltInSignIn.MicrosoftClientId)
        ? "Magpie comes with its own Google and Microsoft sign-in apps, so signing in works straight away. Fill these in only to use your own app registration instead (SIGN-IN-SETUP.md next to Magpie.exe)."
        : "Signing in with Google or Microsoft needs your own free app registration (5 minutes, once). The steps are in SIGN-IN-SETUP.md next to Magpie.exe. Without it you can still add Gmail with an app password, and any IMAP account with its password.";
    [ObservableProperty] private string _googleClientSecret = "";
    [ObservableProperty] private string _microsoftClientId = "";

    // Templates
    public ObservableCollection<EditableTemplate> Templates { get; } = new();

    // ── AI features (S1–S3) ──
    [ObservableProperty] private bool _aiEnabled;
    [ObservableProperty] private AiProviderKind _provider;
    [ObservableProperty] private string _endpoint = "";
    [ObservableProperty] private string _model = "";
    [ObservableProperty] private bool _summarise;
    [ObservableProperty] private bool _draft;
    [ObservableProperty] private bool _rewrite;
    [ObservableProperty] private bool _replies;
    [ObservableProperty] private string _testStatus = "";
    [ObservableProperty] private bool _testOk;
    [ObservableProperty] private bool _testing;
    public string ApiKey { get; set; } = "";
    public bool ApiKeyChanged { get; set; }

    /// <summary>Quick setup: each preset sets the master switch and the four feature switches.</summary>
    public List<AiPreset> Presets { get; } = new()
    {
        new() { Id = "Off", Name = "Off", Description = "No AI anywhere" },
        new() { Id = "A", Name = "A · Provider only", Description = "Set up and tested, nothing calls it" },
        new() { Id = "B", Name = "B · Summarise", Description = "One button in threads" },
        new() { Id = "C", Name = "C · Full assistant", Description = "Summaries, drafts, rewrite, replies" },
        new() { Id = "Custom", Name = "Custom", Description = "Your own mix of switches" },
    };

    /// <summary>Which preset the current switches match (Custom when none).</summary>
    public string CurrentPreset => AiPresets.Match(AiEnabled, Summarise, Draft, Rewrite, Replies);

    public string PresetSummary => CurrentPreset switch
    {
        "Off" => "Off — no AI controls anywhere and nothing is ever sent to a model.",
        "A" => "Option A — the provider is set up and tested, but nothing in your mail calls it yet. Turn on a feature (or pick B / C) when you are ready.",
        "B" => "Option B — only the Summarise button appears in threads. Compose is untouched.",
        "C" => "Option C — the full assistant: summaries, the compose rail, rewrite chips and suggested replies.",
        _ => "Custom — your own mix of switches. Each feature still asks for consent the first time it sends data to a cloud provider.",
    };

    [RelayCommand]
    private void ApplyPreset(string? id)
    {
        if (id == null || !AiPresets.TryGet(id, out var p)) return;   // "Custom" is only a state, not an action
        AiEnabled = p.Master;
        Summarise = p.Summarise;
        Draft = p.Draft;
        Rewrite = p.Rewrite;
        Replies = p.Replies;
    }

    private void RefreshPreset()
    {
        var cur = CurrentPreset;
        foreach (var p in Presets) p.IsSelected = p.Id == cur;
        OnPropertyChanged(nameof(CurrentPreset));
        OnPropertyChanged(nameof(PresetSummary));
    }

    partial void OnAiEnabledChanged(bool value) => RefreshPreset();
    partial void OnSummariseChanged(bool value) => RefreshPreset();
    partial void OnDraftChanged(bool value) => RefreshPreset();
    partial void OnRewriteChanged(bool value) => RefreshPreset();
    partial void OnRepliesChanged(bool value) => RefreshPreset();
    public List<Choice<AiProviderKind>> Providers { get; } = new()
    {
        new(AiProviderKind.OpenAI, "OpenAI"),
        new(AiProviderKind.Anthropic, "Anthropic (Claude)"),
        new(AiProviderKind.Ollama, "Ollama — local model on this PC"),
        new(AiProviderKind.Custom, "Other OpenAI-compatible endpoint"),
    };
    public bool IsLocal => AiProviderFactory.IsLocalEndpoint(Endpoint);
    public string KeyHint => IsLocal ? "(not needed for local models)" : Provider == AiProviderKind.Custom ? "(if your endpoint needs one)" : "";

    public string Version => "Magpie " + UpdateService.Current;
    public string VersionNumber => UpdateService.Current.ToString();

    // ── About Me (design A1): Krishna's standard block ──
    public string AuthorName => "Krishna Dipayan Bhunia";
    public string FeedbackEmail => "kri.subsc@gmail.com";
    public string LinkedIn => "linkedin.com/in/krishnabhunia";
    public string Facebook => "facebook.com/kdbhunia";
    public string VersionLine => "Magpie · Version " + VersionNumber;
    public string ReleasedLine => "Released on " + ReleaseDate;
    /// <summary>dd-MMM-yyyy from the assembly's ReleaseDate metadata (Directory.Build.props).</summary>
    public static string ReleaseDate
    {
        get
        {
            var raw = typeof(SettingsViewModel).Assembly.GetCustomAttributes<System.Reflection.AssemblyMetadataAttribute>().FirstOrDefault(a => a.Key == "ReleaseDate")?.Value;
            return DateTime.TryParse(raw, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var d)
                ? d.ToString("dd-MMM-yyyy", System.Globalization.CultureInfo.InvariantCulture) : (raw ?? "");
        }
    }
    public static readonly string[] FeedbackKinds = { "New feature request", "Bug found", "Crash / error report", "Feedback", "Other" };

    /// <summary>Opens Magpie's own compose window with the feedback email pre-filled (subject "[Magpie v1.1.2] Bug found", version, device info, recent log lines for bugs).</summary>
    public void ComposeFeedback(string kind)
    {
        var body = new System.Text.StringBuilder();
        body.AppendLine("App: Magpie " + VersionNumber + " (released " + ReleaseDate + ")");
        body.AppendLine("Windows: " + Environment.OSVersion.VersionString + (Environment.Is64BitOperatingSystem ? " x64" : " x86"));
        body.AppendLine("Machine: " + Environment.MachineName + " · .NET " + Environment.Version);
        body.AppendLine("Accounts: " + _e.Accounts.Count);
        body.AppendLine();
        body.AppendLine("Build info:");   // design IN1: the same two lines as Info → Copy build info
        body.AppendLine(Views.InfoWindow.CopyText());
        if (kind is "Bug found" or "Crash / error report")
        {
            var tail = Log.Tail(20);
            if (tail.Length > 0) { body.AppendLine(); body.AppendLine("Last 20 log lines:"); body.AppendLine(tail); }
        }
        body.AppendLine();
        body.AppendLine("--- Describe below ---");
        body.AppendLine();
        var mailto = "mailto:" + FeedbackEmail + "?subject=" + Uri.EscapeDataString($"[Magpie v{VersionNumber}] {kind}") + "&body=" + Uri.EscapeDataString(body.ToString());
        Views.ComposeWindow.OpenMailto(mailto);
    }

    [RelayCommand] private void OpenLinkedIn() => Ui.OpenExternal("https://www." + LinkedIn);
    [RelayCommand] private void OpenFacebook() => Ui.OpenExternal("https://www." + Facebook);

    // ── Search (design SS1) ──
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(IsSearching), nameof(SearchHeading), nameof(SearchSub))] private string _searchText = "";
    public bool IsSearching => SearchText.Trim().Length > 0;
    public ObservableCollection<SettingHit> SearchHits { get; } = new();
    public string SearchHeading => IsSearching ? $"Results for \"{SearchText.Trim()}\"" : "";
    public string SearchSub => !IsSearching ? "" : SearchHits.Count == 0 ? "Nothing matches. Try another word." : $"{SearchHits.Count} setting{(SearchHits.Count == 1 ? "" : "s")} found — click one to go to it";
    /// <summary>Matches per page, shown as a badge in the page list; "" when not searching or none.</summary>
    [ObservableProperty] private string _hitsGeneral = "", _hitsToolbar = "", _hitsAccounts = "", _hitsAI = "", _hitsRules = "", _hitsSignatures = "", _hitsNotifications = "", _hitsTemplates = "", _hitsKeys = "", _hitsUpdates = "", _hitsAbout = "";

    private static readonly (string Name, string Page, string Desc, string Keys, string Anchor)[] Index =
    {
        ("Smart inbox", "General", "People · Notifications · Newsletters tabs", "smart inbox people newsletters categories tabs", "RowSmartInbox"),
        ("Mark as read when opened", "General", "Otherwise conversations stay unread", "read unread mark open", "RowMarkRead"),
        ("Pictures from the internet", "General", "Block remote images to stop tracking", "images pictures photos tracking privacy remote load", "RowImages"),
        ("Open an email in its own window", "General", "A double-click or Enter opens the email in a window of its own", "double click double-click enter open email new window own window separate pop out popout reader", "RowOpenWindow"),
        ("Empty Trash by itself", "General", "Delete what has been in Trash for 7 or 30 days", "trash bin empty delete forever days auto clean", "RowEmptyTrash"),
        ("Undo send", "General", "How long you can take a message back after pressing Send", "undo send cancel recall seconds send now", "RowUndo"),
        ("Check all folders every", "General", "How often folders are checked for changes", "sync interval minutes check refresh poll", "RowInterval"),
        ("Keep running in the notification area", "General", "Tray icon when the window is closed", "tray close minimise background notification area", "RowTray"),
        ("Start with Windows", "General", "Starts quietly when you sign in", "startup boot login start windows", "RowStartup"),
        ("Right-click menu", "General", "Send with Magpie in File Explorer: attach files or compress them to ZIP, 7Z, RAR or TAR.GZ first", "right click right-click context menu explorer send with magpie zip 7z 7-zip rar winrar tar gz compress archive folder files attach temporary temp clean", "RowSendWith"),
        ("Writing emails", "General", "Spelling, folded quotes, the forgotten-attachment question, read receipts and pasted pictures", "compose writing email spelling spellcheck quote quoted fold forgot attachment read receipt pasted paste picture screenshot clipboard", "RowWriting"),
        ("Saving emails", "General", "Save an email as a file in a folder you choose: email file (.eml), PDF, web page or text", "save email export file eml pdf html text folder copy keep download backup archive disk", "RowSaveEmails"),
        ("Save folder and my places", "General", "Where Save puts an email, and up to five favourite places under Save ▾", "save folder place places favourite location path documents where", "RowSavePlaces"),
        ("The Save button", "General", "Save to my folder with Save as… and my places under ▾, always ask where, or only save to my folder", "save button ask where menu save as ctrl+s", "RowSaveButton"),
        ("Drag an email out of Magpie", "General", "Drag an email from the list onto the desktop or a folder: it becomes an email file (.eml)", "drag drop out explorer desktop eml file save", "RowSaveDrag"),
        ("Recent email groups", "General", "Keep the people of emails sent to two or more as recent groups, for New message ▾ and Contacts › Groups", "group groups recipients same people again recent pinned email them remember", "RowRecentGroups"),
        ("Groups of one person", "General", "Also remember an email to one person as a recent group, or only emails to two or more people", "group one person single recipient remember recent every email", "RowGroupOptions"),
        ("Tick boxes on the Contacts page", "General", "Tick several contacts, then New group from selected", "contacts tick boxes checkbox select several new group from selected", "RowGroupOptions"),
        ("Drag to reorder", "Toolbar", "Move the rows of the toolbar, compose and row-button lists and of Rules with a grip, the whole row or in the preview", "drag reorder order move grip handle arrows rows list up down sort", "RowReorder"),
        ("Group icons", "Toolbar", "The icon of saved groups (pin, bookmark or save arrow) and whether every group line has an icon", "group icon icons pin bookmark arrow save recipients as group menu", "RowGroupIcons"),
        ("Replies go to", "Accounts", "The Reply-To put in new messages, replies and forwards from an account", "reply to reply-to replies go to address answer account", "RowAccounts"),
        ("Start-up screen", "General", "The card you see while Magpie opens: every time, only after an update, or never", "splash start-up startup screen logo loading launch opening steps accounts", "RowSplash"),
        ("Tags", "General", "Your tags and their colours", "tags labels colour color", "RowTags"),
        ("Gatekeeper", "General", "New senders wait at the door until you Allow or Block them", "gatekeeper new senders unknown block allow screen spam door blocked unblock", "RowGatekeeper"),
        ("Toolbar buttons", "Toolbar", "Which buttons sit above a conversation, and their order", "buttons toolbar order archive delete snooze show hide", "RowToolbar"),
        ("Compose toolbar", "Toolbar", "Show, hide and reorder formatting buttons; narrow windows move groups into More tools", "compose toolbar formatting writing editor show hide order reorder overflow more tools", "RowComposeToolbar"),
        ("Button style", "Toolbar", "Icon + name · Icon only · Name only", "buttons style icon name text", "RowButtonStyle"),
        ("Colourful icons", "Toolbar", "Coloured icons everywhere, or plain grey", "colour color icons colourful grey look", "RowLook"),
        ("Show the status bar", "Toolbar", "One row at the bottom of the window", "status bar bottom activity", "RowLook"),
        ("Folder numbers", "Toolbar", "Unread / total · Unread only · Off", "counts numbers unread total badge folder", "RowLook"),
        ("Folder details on hover", "Toolbar", "The card that pops up when you point at a folder", "hover card folder details unread total today oldest size attachments delay", "RowHover"),
        ("Buttons on email rows", "Toolbar", "Hover actions on each row, and which ones", "hover row actions buttons archive delete always never multi select bulk", "RowRowActions"),
        ("Deletion dates", "Toolbar", "How an email with an auto-delete timer shows when it will be deleted", "deletion delete date auto-delete timer countdown when deleted expire pill ring banner chip", "RowDeleteDates"),
        ("Sidebar width", "Toolbar", "Drag the sidebar's edge; narrower snaps to the icon rail (Ctrl+Shift+← / →)", "sidebar width rail narrow resize drag icon", "RowRowActions"),
        ("Back up your settings", "General", "Save every setting and account to one password-locked file; restore it after reinstalling", "backup export import restore reinstall settings file move pc accounts", "RowBackup"),
        ("Where your mail is kept", "General", "Keep your mail in another folder or drive (encrypted, if you like)", "mail folder data location drive move storage encrypted disk", "RowMailFolder"),
        ("Accounts", "Accounts", "Name, colour, sync on/off for each account", "account email signature colour password sign in", "RowAccounts"),
        ("Sender aliases", "Accounts", "Send as an address already authorized by your mail provider", "alias aliases identity identities from sender send as", "RowAccounts"),
        ("Message security keys", "Accounts", "Import and manage signing identities and recipient public keys", "security smime s/mime pgp openpgp encrypt encryption certificate fingerprint private public key", "RowAccounts"),
        ("Download emails from the last", "Accounts", "How many days of email to download, and whether attachments come too", "download days 90 offline attachments sync older emails everything", "RowAccounts"),
        ("Send size limit", "Accounts", "Estimated outgoing attachment limit for custom IMAP/SMTP accounts", "send message size megabytes MB limit upload SMTP IMAP attachment", "RowAccounts"),
        ("Google / Microsoft sign-in apps", "Accounts", "Your own client ID for Google or Microsoft sign-in", "google microsoft client id secret oauth sign in json", "RowSignIn"),
        ("Bring my accounts to other PCs", "Accounts", "Sign in once on another PC and every account comes along", "sync other pcs computer new pc spark copy sign in once home account sync password", "RowAccountsCopy"),
        ("AI quick setup", "AI", "Off · A · B · C · Custom", "ai presets quick setup off custom", "RowAiPresets"),
        ("Enable AI features", "AI", "The master switch: nothing is sent to a model while it is off", "ai enable master switch privacy", "RowAiMaster"),
        ("AI connections", "AI", "Several providers or models (OpenAI · Anthropic · Ollama · other); pick the one in use, test, delete", "ai provider connection key openai anthropic ollama endpoint api test delete add several", "RowAiProvider"),
        ("AI model", "AI", "Pick the model from your provider's list (newest first, \"New\" for recent ones) or type its id; creativity (temperature) per connection", "ai model models list claude gpt ollama temperature creativity new recommended refresh pick choose", "RowAiModel"),
        ("Send a test notification", "Notifications", "Shows a sample new-mail notification", "test notification sample try sound", "RowNotifyTest"),
        ("AI features", "AI", "Summarise, drafts, rewrite, suggested replies", "summarise summary draft rewrite replies suggest ai", "RowAiFeatures"),
        ("New-mail notification", "Notifications", "Show a notification for new mail", "notifications alert new mail toast", "RowNotify"),
        ("Only for mail from people", "Notifications", "Stay quiet for newsletters and automatic mail", "notifications people only newsletters quiet", "RowNotifyPeople"),
        ("Notification sound", "Notifications", "Play a sound for new mail", "sound notifications alert new mail", "RowNotifySound"),
        ("Templates", "Templates", "Text you insert often in a new message", "templates categories category groups canned quick text snippets", "RowTemplates"),
        ("Keyboard shortcuts", "Keys", "Every key Magpie understands", "keyboard keys shortcuts ctrl hotkeys", "RowKeys"),
        ("Choose a version or restore a backup", "Updates", "Stable and beta versions, rollback, history and paired data recovery", "update check download restart version github stable beta rollback restore history backup", "RowUpdateCard"),
        ("Check automatically", "Updates", "Pause or resume checks; choose and confirm every version change", "auto update automatic check pause resume daily version pin", "RowUpdateSwitches"),
        ("Include test versions", "Updates", "Pre-releases", "update prerelease beta test", "RowUpdateSwitches"),
        ("About Me", "About", "Krishna's details, feedback email, LinkedIn, Facebook", "about author krishna feedback bug report email linkedin facebook contact suggestion", "RowAboutMe"),
        ("Info", "About", "This build, what's implemented, what's new, under the hood, Copy build info", "info build version beta test commit pull request features implemented changelog what's new under the hood copy build info f1", "AboutInfo"),
        ("Data folder", "About", "Where mail, settings and the log live on this PC", "data folder log file appdata storage", "RowData"),
        ("Auto-delete rules", "Rules", "Emails from a sender or domain go to Trash a set time after they arrive; OTP delete after 24 hours", "auto delete autodelete otp codes expire trash timer clean up old", "RowAutoDelete"),
        ("Rules", "Rules", "Sort new mail automatically: move, tag, mark read, pin, snooze, delete", "rules filters sort move automatic organise organize folder tag skip notification", "RowRules"),
        ("Signature", "Signatures", "A signature for each account, with pictures; new messages and replies", "signature sign off logo picture name footer html rich", "RowSignatures"),
        ("Quick replies", "Signatures", "Short answers you send with one click under a conversation", "quick replies canned answers thanks one click send chips", "RowQuickReplies"),
        ("Fonts & text", "Fonts", "Independent font family and size for every kind of app text", "fonts font typography family size type sender subject preview reader compose signature text", "RowTypography"),
        ("AI writing", "AiReplies", "Drafts after Reply, Reply All or Forward; what the reply says, tone, formality, culture and etiquette", "ai writing reply all forward response draft note formal informal formality casual polite request order tone purpose language custom automatic answer yes no stance culture etiquette greeting address english british american indian japanese emoji directness remember contact", "RowAiReplySettings"),
        ("Theme", "Toolbar", "Match Windows · Light · Dark", "dark theme night light mode appearance black white colours colors windows", "RowTheme"),
    };

    private static readonly Dictionary<string, (string Label, string Icon)> Pages = new()
    {
        ["Fonts"] = ("Fonts & text", "toolbar"), ["AiReplies"] = ("AI writing", "summarise"),
        ["General"] = ("General", "general"), ["Toolbar"] = ("Appearance", "toolbar"), ["Accounts"] = ("Accounts", "accounts"), ["AI"] = ("AI features", "summarise"), ["Rules"] = ("Rules", "rules"), ["Signatures"] = ("Signatures & replies", "signature"),
        ["Notifications"] = ("Notifications", "notifications"), ["Templates"] = ("Templates", "templates"), ["Keys"] = ("Keyboard shortcuts", "keys"),
        ["Updates"] = ("Updates", "update"), ["About"] = ("About", "about"),
    };

    /// <summary>Every setting whose name, description or plain words contain the text; "" finds nothing.</summary>
    public static List<SettingHit> Search(string text)
    {
        var q = (text ?? "").Trim().ToLowerInvariant();
        if (q.Length == 0) return new();
        var words = q.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return Index.Where(i =>
            {
                var hay = (i.Name + " " + i.Desc + " " + i.Keys + " " + Pages[i.Page].Label).ToLowerInvariant();
                return words.All(hay.Contains);
            })
            .Select(i => new SettingHit(i.Name, i.Page, Pages[i.Page].Label, i.Desc, Pages[i.Page].Icon, i.Anchor)).ToList();
    }

    partial void OnSearchTextChanged(string value)
    {
        SearchHits.Clear();
        foreach (var h in Search(value)) SearchHits.Add(h);
        string Badge(string page) => IsSearching ? (SearchHits.Count(h => h.Page == page) is var n && n > 0 ? n.ToString() : "") : "";
        HitsGeneral = Badge("General"); HitsToolbar = Badge("Toolbar"); HitsAccounts = Badge("Accounts"); HitsAI = Badge("AI"); HitsRules = Badge("Rules"); HitsSignatures = Badge("Signatures"); HitsNotifications = Badge("Notifications");
        HitsTemplates = Badge("Templates"); HitsKeys = Badge("Keys"); HitsUpdates = Badge("Updates"); HitsAbout = Badge("About");
        OnPropertyChanged(nameof(SearchSub));
    }

    /// <summary>Raised when a search result is chosen: the window opens that page and flashes the row.</summary>
    public event Action<string>? HighlightRequested;

    [RelayCommand]
    private void GoToHit(SettingHit? hit)
    {
        if (hit == null) return;
        SearchText = "";
        Page = hit.Page;
        if (hit.Anchor == "RowAutoDelete") RulesTab = "AutoDelete";
        else if (hit.Anchor == "RowRules") RulesTab = "Filters";
        HighlightRequested?.Invoke(hit.Anchor);
    }

    // ── Folder details on hover (design H2) ──
    [ObservableProperty] private bool _hoverEnabled;
    [ObservableProperty] private int _hoverDelay;
    public ObservableCollection<EditableHoverLine> HoverLines { get; } = new();
    /// <summary>50, 100, … 1000 ms.</summary>
    public int[] HoverDelayChoices { get; } = Enumerable.Range(1, FolderHoverSettings.MaxDelayMs / FolderHoverSettings.DelayStepMs).Select(i => i * FolderHoverSettings.DelayStepMs).ToArray();

    // ── Buttons on email rows (design H3) ──
    [ObservableProperty] private RowActionsMode _rowMode;
    [ObservableProperty] private int _confirmDeleteOver;
    public ObservableCollection<EditableRowAction> RowActions { get; } = new();
    public ObservableCollection<ToolbarButtonVm> RowPreview { get; } = new();
    public List<Choice<RowActionsMode>> RowModes { get; } = new()
    {
        new(RowActionsMode.OnHover, "On hover"), new(RowActionsMode.Always, "Always"), new(RowActionsMode.Never, "Never"),
    };
    public int[] ConfirmChoices { get; } = { 0, 5, 10, 20, 50 };

    // ── Deletion dates (design DD1) ──
    [ObservableProperty] private string _deleteHover = "H1";
    [ObservableProperty] private string _deleteList = "L1";
    [ObservableProperty] private string _deleteReader = "R1";
    public List<Choice<string>> DeleteHoverChoices { get; } = new()
    {
        new("H1", "H1 · A line in the date's tooltip"), new("H2", "H2 · A small card with Keep / Change rule / Delete now"), new("H3", "H3 · The row's tag grows to the full date and rule"),
    };
    public List<Choice<string>> DeleteListChoices { get; } = new()
    {
        new("L1", "L1 · Countdown pill, coloured by how soon"), new("L2", "L2 · The date becomes the deletion date"),
        new("L3", "L3 · Red edge, clock and days left"), new("L4", "L4 · A ring that empties"),
    };
    public List<Choice<string>> DeleteReaderChoices { get; } = new()
    {
        new("R1", "R1 · Banner with a countdown bar"), new("R2", "R2 · A chip next to the subject"), new("R3", "R3 · On each email of the conversation"),
    };
    [ObservableProperty] private string _rowLimitNote = "";

    private void LoadRowActions(RowActionsSettings r)
    {
        foreach (var a in RowActions) a.PropertyChanged -= OnRowActionChanged;
        RowActions.Clear();
        foreach (var id in r.Ids.Concat(RowActionsSettings.ActionIds.Where(id => !r.Ids.Contains(id))))
        {
            var row = new EditableRowAction { Id = id, On = r.Ids.Contains(id) };
            row.PropertyChanged += OnRowActionChanged;
            RowActions.Add(row);
        }
        RefreshRowPreview();
    }

    private void OnRowActionChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(EditableRowAction.On)) return;
        // At most five: the sixth tick is undone.
        if (sender is EditableRowAction { On: true } r && RowActions.Count(a => a.On) > RowActionsSettings.MaxButtons)
        {
            r.On = false;
            RowLimitNote = "Up to 5 buttons fit on a row — untick one first.";
        }
        else RowLimitNote = "";
        RefreshRowPreview();
    }

    private void RefreshRowPreview()
    {
        RowPreview.Clear();
        foreach (var a in RowActions.Where(a => a.On)) RowPreview.Add(ToolbarButtonVm.For(a.Id, ButtonStyle.IconOnly));
    }

    [RelayCommand]
    private void MoveRowActionUp(EditableRowAction? row)
    {
        if (row == null) return;
        var i = RowActions.IndexOf(row);
        if (i > 0) { RowActions.Move(i, i - 1); RefreshRowPreview(); }
    }

    [RelayCommand]
    private void MoveRowActionDown(EditableRowAction? row)
    {
        if (row == null) return;
        var i = RowActions.IndexOf(row);
        if (i >= 0 && i < RowActions.Count - 1) { RowActions.Move(i, i + 1); RefreshRowPreview(); }
    }

    [RelayCommand]
    private void SetRowMode(string? mode)
    {
        if (Enum.TryParse<RowActionsMode>(mode, out var v)) RowMode = v;
    }

    // ── Start-up screen (design SP1) ──
    [ObservableProperty] private SplashMode _splash;
    [ObservableProperty] private bool _splashAccounts;

    // ── Appearance: theme (design B1) ──
    [ObservableProperty] private ThemeMode _theme;
    public bool WindowsIsDark { get; } = ThemeManager.WindowsUsesDark();
    public string MatchWindowsNote => "Windows is set to " + (WindowsIsDark ? "dark" : "light") + " right now. Magpie changes with it.";

    [RelayCommand]
    private void SetTheme(string? mode)
    {
        if (Enum.TryParse<ThemeMode>(mode, out var v)) Theme = v;
    }

    // ── Toolbar & buttons (design C3) ──
    public ObservableCollection<EditableToolbarButton> ToolbarRows { get; } = new();
    public ObservableCollection<EditableComposeToolbarButton> ComposeToolbarRows { get; } = new();
    public ObservableCollection<EditableComposeMenuItem> ComposeMoreRows { get; } = new();
    public ObservableCollection<ToolbarButtonVm> ToolbarPreview { get; } = new();
    [ObservableProperty] private ButtonStyle _buttonStyle;
    [ObservableProperty] private bool _colourful;
    [ObservableProperty] private CountsMode _counts;
    [ObservableProperty] private bool _showStatusBar;
    [ObservableProperty] private bool _menuFollowsToolbar;
    public List<Choice<ButtonStyle>> ButtonStyles { get; } = new()
    {
        new(ButtonStyle.IconAndName, "Icon + name"),
        new(ButtonStyle.IconOnly, "Icon only (name shows on hover)"),
        new(ButtonStyle.NameOnly, "Name only"),
    };
    public List<Choice<CountsMode>> CountChoices { get; } = new()
    {
        new(CountsMode.UnreadAndTotal, "Unread / total (3 / 10)"),
        new(CountsMode.UnreadOnly, "Unread only (3)"),
        new(CountsMode.Off, "Off"),
    };

    partial void OnButtonStyleChanged(ButtonStyle value) => RefreshPreview();
    partial void OnColourfulChanged(bool value) => RefreshPreview();

    private void LoadToolbar(Appearance a)
    {
        foreach (var r in ToolbarRows) r.PropertyChanged -= OnToolbarRowChanged;
        ToolbarRows.Clear();
        foreach (var b in a.Toolbar)
        {
            var row = new EditableToolbarButton { Id = b.Id, Visible = b.Visible };
            row.PropertyChanged += OnToolbarRowChanged;
            ToolbarRows.Add(row);
        }
        RefreshPreview();
        LoadComposeToolbar(a.ComposeToolbar);
        ComposeMoreRows.Clear();
        foreach (var id in a.ComposeMoreOrder) ComposeMoreRows.Add(new EditableComposeMenuItem { Id = id });
    }

    private void LoadComposeToolbar(IEnumerable<ToolbarButton>? buttons)
    {
        ComposeToolbarRows.Clear();
        foreach (var button in ComposeToolbarCatalog.Normalise(buttons))
            ComposeToolbarRows.Add(new EditableComposeToolbarButton { Id = button.Id, Visible = button.Visible });
    }

    [RelayCommand]
    private void MoveComposeToolbarUp(EditableComposeToolbarButton? row)
    {
        if (row == null) return;
        var index = ComposeToolbarRows.IndexOf(row);
        if (index > 0) ComposeToolbarRows.Move(index, index - 1);
    }

    [RelayCommand]
    private void MoveComposeToolbarDown(EditableComposeToolbarButton? row)
    {
        if (row == null) return;
        var index = ComposeToolbarRows.IndexOf(row);
        if (index >= 0 && index < ComposeToolbarRows.Count - 1) ComposeToolbarRows.Move(index, index + 1);
    }

    [RelayCommand]
    private void ResetComposeToolbar() => LoadComposeToolbar(ComposeToolbarCatalog.DefaultButtons());

    [RelayCommand]
    private void MoveComposeMoreUp(EditableComposeMenuItem? row)
    {
        if (row == null) return;
        var index = ComposeMoreRows.IndexOf(row);
        if (index > 0) ComposeMoreRows.Move(index, index - 1);
    }

    [RelayCommand]
    private void MoveComposeMoreDown(EditableComposeMenuItem? row)
    {
        if (row == null) return;
        var index = ComposeMoreRows.IndexOf(row);
        if (index >= 0 && index < ComposeMoreRows.Count - 1) ComposeMoreRows.Move(index, index + 1);
    }

    private void OnToolbarRowChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e) => RefreshPreview();

    private void RefreshPreview()
    {
        ToolbarPreview.Clear();
        foreach (var r in ToolbarRows.Where(r => r.Visible)) ToolbarPreview.Add(ToolbarButtonVm.For(r.Id, ButtonStyle));
    }

    [RelayCommand]
    private void MoveToolbarUp(EditableToolbarButton? row)
    {
        if (row == null) return;
        var i = ToolbarRows.IndexOf(row);
        if (i > 0) { ToolbarRows.Move(i, i - 1); RefreshPreview(); }
    }

    [RelayCommand]
    private void MoveToolbarDown(EditableToolbarButton? row)
    {
        if (row == null) return;
        var i = ToolbarRows.IndexOf(row);
        if (i >= 0 && i < ToolbarRows.Count - 1) { ToolbarRows.Move(i, i + 1); RefreshPreview(); }
    }

    [RelayCommand]
    private void SetButtonStyle(string? style)
    {
        if (Enum.TryParse<ButtonStyle>(style, out var v)) ButtonStyle = v;
    }

    [RelayCommand]
    private void ResetToolbar()
    {
        var d = new Appearance();
        ButtonStyle = d.ButtonStyle;
        Colourful = d.Colourful;
        Counts = d.Counts;
        ShowStatusBar = d.ShowStatusBar;
        MenuFollowsToolbar = d.MenuFollowsToolbar;
        LoadToolbar(d);
        HoverEnabled = d.FolderHover.Enabled;
        HoverDelay = d.FolderHover.DelayMs;
        foreach (var l in HoverLines) l.On = d.FolderHover.Lines.Contains(l.Id);
        RowMode = d.RowActions.Mode;
        ConfirmDeleteOver = d.RowActions.ConfirmDeleteOver;
        LoadRowActions(d.RowActions);
        DeleteHover = d.DeleteDates.Hover;
        DeleteList = d.DeleteDates.List;
        DeleteReader = d.DeleteDates.Reader;
    }

    // ── Updates (design U1): the live state comes from the update service; the switches save with the rest ──
    public UpdateService? Updates => AppServices.Updates;
    /// <summary>Auto update (design A1): one switch for checking, downloading and installing in the background.</summary>
    [ObservableProperty] private bool _autoUpdate;
    public string PortableNote => _e.Paths.IsPortable ? "Portable copy: mail, settings and sign-ins are kept in the MagpieData folder next to this Magpie." : "";
    public bool IsPortable => _e.Paths.IsPortable;
    [ObservableProperty] private bool _includePrerelease;
    public string UpdateSource => "Updates come from github.com/" + Core.Updates.UpdateClient.Repo;
    public string DataFolder => _e.Paths.Root;

    public event Action? Saved;

    // ───────────── Backup (design EX1) and mail folder (design DL1) ─────────────

    public string LastBackupText => _e.Config.LastBackup is { } t ? "Last backup: " + t.ToLocalTime().ToString("d MMM yyyy, HH:mm") : "No backup saved yet";
    public string MailFolderPath => _e.Paths.MailRoot;
    [ObservableProperty] private string _mailFolderInfo = "";

    public void RefreshBackupAndFolder()
    {
        OnPropertyChanged(nameof(LastBackupText));
        OnPropertyChanged(nameof(MailFolderPath));
        var root = _e.Paths.MailRoot;
        _ = Task.Run(() =>
        {
            var size = Core.Storage.MailLocation.Size(root);
            string free = "";
            try
            {
                var drive = new DriveInfo(Path.GetPathRoot(root)!);
                free = $" · {Services.MailFolderStartup.Size(drive.AvailableFreeSpace)} free on {drive.Name.TrimEnd('\\')}";
            }
            catch { }
            var text = $"{Services.MailFolderStartup.Size(size)} of mail{free}" + (_e.Paths.CustomMailRoot ? "" : " · the usual folder");
            Ui.Post(() => MailFolderInfo = text);
        });
    }

    public SettingsViewModel(string? page)
    {
        var c = _e.Config;
        var parts = (page ?? "General").Split(':', 2);
        _page = parts[0];
        if (parts.Length > 1) _rulesTab = parts[1];
        _smartInbox = c.SmartInbox;
        _markReadOnOpen = c.MarkReadOnOpen;
        _openInWindowOnDoubleClick = c.OpenInWindowOnDoubleClick;
        _remoteImages = c.RemoteImages;
        _emptyTrashAfterDays = c.EmptyTrashAfterDays;
        _undoSendSeconds = c.UndoSendSeconds;
        _syncIntervalMinutes = c.SyncIntervalMinutes;
        _closeToTray = c.CloseToTray;
        _startWithWindows = StartupRegistration.IsEnabled();
        var compose = c.Compose ?? new ComposeDefaults();
        _composeCheckSpelling = compose.CheckSpelling;
        _composeFoldQuote = compose.FoldQuotedText;
        _composeAttachmentCheck = compose.AttachmentCheck;
        _keepRecentGroups = (c.RecipientGroups ?? new()).KeepRecent;
        LoadOptions(c);   // designs OP1, OP2: the other options of RG6–RG8, DR1 and SE1
        _composeAlwaysReadReceipt = compose.AlwaysReadReceipt;
        _composePastedPicture = compose.PastedPicture;
        LoadSendWith(c);   // design SM5
        _notifications = c.Notifications;
        _gatekeeper = c.Gatekeeper.Enabled;
        foreach (var b in c.Gatekeeper.Blocked) Blocked.Add(b);
        _notifyPeopleOnly = c.NotifyPeopleOnly;
        _notificationSound = c.NotificationSound;
        _googleClientId = c.GoogleClientId;
        _googleClientSecret = c.GoogleClientSecret;
        _microsoftClientId = c.MicrosoftClientId;
        foreach (var t in c.Tags) Tags.Add(new EditableTag { Name = t.Name, Color = t.Color });
        foreach (var t in c.Templates) Templates.Add(new EditableTemplate { Name = t.Name, Category = t.Category, Subject = t.Subject, Body = t.Body });
        foreach (var a in c.Accounts) Accounts.Add(new EditableAccount(a));

        var ai = c.Ai;
        _aiEnabled = ai.Enabled;
        _summarise = ai.Summarise;
        _draft = ai.Draft;
        _rewrite = ai.Rewrite;
        _replies = ai.Replies;
        LoadAiReplySettings(ai.ReplyDrafts);
        LoadTypography(c.Typography);
        LoadAiConnections(ai);   // design AI2: fills the editor from the connection in use
        RefreshPreset();

        var ap = c.Appearance;
        _theme = ap.Theme;
        _splash = ap.Splash;
        _splashAccounts = ap.SplashAccounts;
        _buttonStyle = ap.ButtonStyle;
        _colourful = ap.Colourful;
        _counts = ap.Counts;
        _showStatusBar = ap.ShowStatusBar;
        _menuFollowsToolbar = ap.MenuFollowsToolbar;
        LoadToolbar(ap);
        LoadRules();
        LoadSignatures();
        _hoverEnabled = ap.FolderHover.Enabled;
        _hoverDelay = ap.FolderHover.DelayMs;
        foreach (var id in FolderHoverSettings.LineIds) HoverLines.Add(new EditableHoverLine { Id = id, On = ap.FolderHover.Lines.Contains(id) });
        _rowMode = ap.RowActions.Mode;
        _confirmDeleteOver = ap.RowActions.ConfirmDeleteOver;
        LoadRowActions(ap.RowActions);
        _deleteHover = ap.DeleteDates.Hover;
        _deleteList = ap.DeleteDates.List;
        _deleteReader = ap.DeleteDates.Reader;
        _autoUpdate = c.Updates.AutoUpdate ?? true;
        _includePrerelease = c.Updates.IncludePrerelease;
        foreach (var a in Accounts)
        {
            a.NeedsSignIn = _e.StatusOf(a.Original.Id)?.State == SyncState.NeedsSignIn;   // "Sign in again" only then
            a.IsExpanded = Accounts.Count == 1;
        }
        _e.StatusChanged += OnAccountStatus;
        StartChangeTracking();
        foreach (var a in Accounts) RefreshOnThisPc(a.Original.Id);
    }

    private void OnAccountStatus(string accountId, SyncStatus status)
    {
        Ui.Post(() => { if (Accounts.FirstOrDefault(a => a.Original.Id == accountId) is { } a) a.NeedsSignIn = status.State == SyncState.NeedsSignIn; });
        RefreshOnThisPc(accountId);
    }

    private readonly Dictionary<string, DateTime> _countedAt = new();

    /// <summary>Q40: counts the account's download window on this PC, off the UI thread and at most every 3 s.</summary>
    private void RefreshOnThisPc(string accountId)
    {
        lock (_countedAt)
        {
            if (_countedAt.TryGetValue(accountId, out var at) && DateTime.UtcNow - at < TimeSpan.FromSeconds(3)) return;
            _countedAt[accountId] = DateTime.UtcNow;
        }
        var days = _e.AccountById(accountId)?.SyncDays ?? 0;
        _ = Task.Run(() =>
        {
            try
            {
                var (onPc, total) = _e.WindowProgress(accountId);
                var text = Magpie.Core.Mail.AccountSync.DescribeWindow(onPc, total, days);
                Ui.Post(() => { if (Accounts.FirstOrDefault(a => a.Original.Id == accountId) is { } a) a.OnThisPc = text; });
            }
            catch (Exception ex) { Log.Warn("count emails on this PC: " + ex.Message); }
        });
    }

    /// <summary>The window closed: stop listening to the engine.</summary>
    public void Detach() { _e.StatusChanged -= OnAccountStatus; StopModelRefresh(); }

    partial void OnProviderChanged(AiProviderKind value)
    {
        if (_loadingAiEditor) return;   // showing another connection, not choosing a new provider
        var (endpoint, model) = AiSettings.Preset(value);
        _loadingAiEditor = true;   // one list refresh for the provider change, not one per field
        try
        {
            Endpoint = endpoint;
            Model = model;
        }
        finally { _loadingAiEditor = false; }
        TestStatus = "";
        OnPropertyChanged(nameof(KeyHint));
        OnPropertyChanged(nameof(IsLocal));
        if (SelectedAiConnection is { } c) { c.Provider = value; c.Endpoint = endpoint; }
        if (value == AiProviderKind.Custom) ShowServer = true;
        ForgetModelList(refresh: true);   // design AM1
    }

    partial void OnEndpointChanged(string value)
    {
        OnPropertyChanged(nameof(IsLocal));
        OnPropertyChanged(nameof(KeyHint));
        TestStatus = "";
        if (_loadingAiEditor) return;
        if (SelectedAiConnection is { } c) c.Endpoint = value.Trim();
        ForgetModelList(refresh: false);   // design AM1: another server, another list — but no request while the address is being typed
    }

    partial void OnPageChanged(string value)
    {
        if (value == "AI") OnAiPageOpened();   // design AM1
    }

    [RelayCommand] private void Go(string page) { SearchText = ""; Page = page; }

    [RelayCommand]
    private async Task TestConnection()
    {
        Testing = true;
        TestStatus = "Testing…";
        TestOk = false;
        var item = SelectedAiConnection;   // the connection being tested — results go to it even if another one is picked meanwhile
        var status = "";
        try
        {
            FlushAiEditor(item);
            var conn = item?.ToConnection() ?? new AiConnection { Provider = Provider, Endpoint = Endpoint.Trim(), Model = Model.Trim(), Temperature = Temperature };
            var candidate = new AiSettings { Enabled = true, Provider = Provider, Endpoint = Endpoint.Trim(), Model = Model.Trim(), Connections = { conn }, ActiveId = conn.Id };
            if (!AiService.IsConfigured(candidate, ApiKey)) throw new AiException("Fill in the endpoint, model and API key first.");
            var result = await Task.Run(() => _e.TestAiAsync(candidate, string.IsNullOrWhiteSpace(ApiKey) ? null : ApiKey.Trim(), CancellationToken.None));
            var reply = result.Reply;
            if (item != null && AiConnections.Contains(item))
            {
                foreach (var d in result.Dropped)   // design AM1: remembered on the connection being edited too
                {
                    var entry = RequestShape.Key(conn.Model, d);
                    if (!item.Unsupported.Contains(entry, StringComparer.OrdinalIgnoreCase)) item.Unsupported.Add(entry);
                }
                if (SelectedAiConnection == item) RefreshTemperatureUsed(item);
            }
            status = "✓ Connected" + (string.IsNullOrWhiteSpace(reply) ? "" : $" — model replied \"{(reply.Length > 20 ? reply[..20] : reply)}\"") + result.DroppedNote;
        }
        catch (Exception ex)
        {
            status = ex is AiException ? ex.Message : "Couldn't connect: " + ex.Message;
        }
        finally
        {
            Testing = false;
            if (item != null) item.Status = status;   // design AI2: shown on its row
            if (item == null || SelectedAiConnection == item) { TestStatus = status; TestOk = status.StartsWith('✓'); }
        }
    }

    [RelayCommand]
    private void ForgetConsents()
    {
        _e.Config.Ai.Consents.Clear();
        _e.Settings.Save();
        TestStatus = "AI permissions cleared — each feature will ask again.";
    }

    [RelayCommand] private void AddTag() => Tags.Add(new EditableTag { Name = "New tag", Color = ColorChoices[Tags.Count % ColorChoices.Length] });
    [RelayCommand] private void RemoveTag(EditableTag? t) { if (t != null) Tags.Remove(t); }
    [RelayCommand] private void AddTemplate() => Templates.Add(new EditableTemplate { Name = "New template", Body = "", IsExpanded = true });
    [RelayCommand] private void RemoveTemplate(EditableTemplate? t) { if (t != null) Templates.Remove(t); }

    [RelayCommand]
    private async Task RemoveAccount(EditableAccount? a)
    {
        if (a == null) return;
        if (!Ui.Confirm("Remove account", $"Remove {a.Email} from Magpie?\n\nIts mail stays on the server; Magpie deletes its local copy and saved sign-in.")) return;
        // Design SY1: the home account keeps the accounts copy; ask where it goes first.
        var copy = _e.Config.AccountsCopy;
        var stopHere = false;
        if (copy.Enabled && Core.Settings.AccountsCopy.Key(a.Email) == copy.HomeEmail)
        {
            var next = _e.Accounts.FirstOrDefault(x => x.Id != a.Original.Id);
            var choices = next != null ? new[] { $"Move the copy to {next.Email}", "Delete the copy" } : new[] { "Delete the copy" };
            var pick = Views.ChoiceDialog.Ask(Ui.ActiveWindow, "The accounts copy is in this mailbox",
                $"{a.Email} holds the copy that brings your accounts to your other PCs.", choices);
            if (pick < 0) return;
            try
            {
                if (next != null && pick == 0) await _e.AccountsCopy.MoveHomeAsync(next.Email, CancellationToken.None);
                else await _e.AccountsCopy.DisableAsync(deleteCopy: true, CancellationToken.None);
            }
            catch (Exception ex)
            {
                // Nothing was moved or deleted (the message says why). Removing the account anyway stops the copy here
                // (after the clean-up check below, while the sync password is still kept).
                if (!Ui.Confirm("The accounts copy", Core.Mail.Connector.Friendly(ex) +
                    $"\n\nRemove {a.Email} anyway? Magpie on this PC then stops keeping the copy; nothing changes in it for your other PCs.")) return;
                stopHere = true;
            }
        }
        // Older copies a stop or move couldn't clear yet would stay in this mailbox for good once it is removed.
        if (!await Task.Run(() => _e.AccountsCopy.CleanUpNowAsync(a.Email, CancellationToken.None))
            && !Ui.Confirm("The accounts copy", $"Magpie couldn't clear copies of your accounts (locked with the sync password) that a stop or move left behind; with {a.Email} removed, they may stay in a mailbox, in the folder \"{Core.Settings.AccountsCopy.FolderName}\" (magpie.log says which).\n\nRemove the account anyway? You can delete that folder in the mailbox's own web page later.")) return;
        if (stopHere) await _e.AccountsCopy.DisableAsync(deleteCopy: false, CancellationToken.None);
        _e.RemoveAccount(a.Original.Id);
        Accounts.Remove(a);
    }

    [RelayCommand] private void OpenDataFolder() => Ui.OpenExternal(_e.Paths.Root);
    [RelayCommand] private void OpenLog() { if (Log.FilePath != null) Ui.OpenExternal(Log.FilePath); }

    /// <summary>Reads a Google "client_secret_….json" (Desktop app) and fills the ID and secret.</summary>
    public string? ImportGoogleJson(string path)
    {
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            var root = doc.RootElement;
            var node = root.TryGetProperty("installed", out var inst) ? inst : root.TryGetProperty("web", out var web) ? web : root;
            GoogleClientId = node.GetProperty("client_id").GetString() ?? "";
            GoogleClientSecret = node.TryGetProperty("client_secret", out var s) ? s.GetString() ?? "" : "";
            return null;
        }
        catch (Exception ex) { return "That file isn't a Google OAuth client file: " + ex.Message; }
    }

    [RelayCommand]
    private void Save()
    {
        if (SaveCore()) Saved?.Invoke();
    }

    /// <summary>Apply: saves everything and keeps Settings open.</summary>
    [RelayCommand]
    private void Apply()
    {
        if (SaveCore()) Applied?.Invoke();
    }

    /// <summary>Raised after Apply (the window stays open; it shows "Saved").</summary>
    public event Action? Applied;

    private bool SaveCore()
    {
        if (_e.IsStoppedForVersionChange || AppServices.Updates?.IsProfileFrozen == true) return false;
        foreach (var account in Accounts)
        {
            if (account.SenderAliasesError.Length > 0)
            {
                Page = "Accounts";
                Ui.Error("Sender aliases", account.Email + ": " + account.SenderAliasesError);
                return false;
            }
            if (account.ReplyToError.Length > 0)
            {
                Page = "Accounts";
                Ui.Error("Replies go to", account.Email + ": " + account.ReplyToError);
                return false;
            }
            if (account.SignatureVariants.Any(s => s.Name.Trim().Length is 0 or > 100)
                || account.SignatureVariants.GroupBy(s => s.Name.Trim(), StringComparer.OrdinalIgnoreCase).Any(group => group.Count() > 1))
            {
                Page = "Signatures";
                Ui.Error("Named signatures", $"Give each signature in {account.Email} a unique name of 1–100 characters.");
                return false;
            }
        }
        if (HasTypographyErrors)
        {
            Page = "Fonts";
            Ui.Error("Fonts & text", TypographyValidationMessage);
            return false;
        }
        if (!ValidateAiReplySettings()) { Page = "AiReplies"; return false; }
        var c = _e.Config;
        c.Typography = TypographyToSave();
        c.SmartInbox = SmartInbox;
        c.MarkReadOnOpen = MarkReadOnOpen;
        c.OpenInWindowOnDoubleClick = OpenInWindowOnDoubleClick;
        c.RemoteImages = RemoteImages;
        c.EmptyTrashAfterDays = EmptyTrashAfterDays;
        c.UndoSendSeconds = UndoSendSeconds;
        c.Compose = ComposeDefaultsToSave();
        GroupOptionsTo(c.RecipientGroups ??= new());   // designs RG1 A, OP1; the groups themselves are not Settings' to save
        SaveOptions(c);   // designs DR1, SE1 (OP2)
        c.SendWithMagpie = SendWithToSave();   // design SM5
        c.SyncIntervalMinutes = SyncIntervalMinutes;
        c.CloseToTray = CloseToTray;
        c.Notifications = Notifications;
        c.NotifyPeopleOnly = NotifyPeopleOnly;
        c.NotificationSound = NotificationSound;
        var openGate = c.Gatekeeper.Enabled && !Gatekeeper;
        c.Gatekeeper.Enabled = Gatekeeper;
        c.GoogleClientId = GoogleClientId.Trim();
        c.GoogleClientSecret = GoogleClientSecret.Trim();
        c.MicrosoftClientId = MicrosoftClientId.Trim();
        c.Tags = Tags.Where(t => !string.IsNullOrWhiteSpace(t.Name)).Select(t => new TagDef { Name = t.Name.Trim().Replace(",", " "), Color = t.Color }).DistinctBy(t => t.Name).ToList();
        c.QuickReplies = QuickRepliesToSave();
        c.Templates = Templates.Where(t => !string.IsNullOrWhiteSpace(t.Name)).Select(t => new QuickTemplate { Name = t.Name.Trim(), Category = ComposeTemplates.CategoryName(t.Category), Subject = t.Subject, Body = t.Body }).ToList();

        var ai = c.Ai;
        ai.Enabled = AiEnabled;
        ai.Summarise = Summarise;
        ai.Draft = Draft;
        ai.Rewrite = Rewrite;
        ai.Replies = Replies;
        ai.ReplyDrafts = AiRepliesToSave();
        SaveAiConnections(ai);   // design AI2

        c.Appearance = new Appearance
        {
            Theme = Theme, ButtonStyle = ButtonStyle, Colourful = Colourful, Counts = Counts, ShowStatusBar = ShowStatusBar, MenuFollowsToolbar = MenuFollowsToolbar,
            Toolbar = ToolbarRows.Select(r => new ToolbarButton { Id = r.Id, Visible = r.Visible }).ToList(),
            ComposeToolbar = ComposeToolbarRows.Select(r => new ToolbarButton { Id = r.Id, Visible = r.Visible }).ToList(),
            ComposeMoreOrder = ComposeMoreRows.Select(r => r.Id).ToList(),
            FolderHover = new FolderHoverSettings { Enabled = HoverEnabled, DelayMs = HoverDelay, Lines = HoverLines.Where(l => l.On).Select(l => l.Id).ToList() },
            RowActions = new RowActionsSettings { Mode = RowMode, ConfirmDeleteOver = ConfirmDeleteOver, Ids = RowActions.Where(a => a.On).Select(a => a.Id).ToList(),
                BulkUndoSeconds = c.Appearance.RowActions.BulkUndoSeconds },
            DeleteDates = new DeleteDateLook { Hover = DeleteHover, List = DeleteList, Reader = DeleteReader },
            Splash = Splash, SplashAccounts = SplashAccounts,
        };
        c.Appearance.Normalise();
        c.Updates.AutoUpdate = AutoUpdate;
        c.Updates.AutoCheck = c.Updates.AutoDownload = AutoUpdate;
        c.Updates.IncludePrerelease = IncludePrerelease;

        var err = StartupRegistration.Set(StartWithWindows);
        if (err != null) Log.Warn("start with Windows: " + err);

        CommitRuleEdits();
        var changedAccounts = Accounts.Where(a => a.Changed).Select(a => a.ToAccount()).ToList();
        _e.Settings.Save();
        foreach (var a in changedAccounts)
        {
            _e.UpdateAccount(a);
            Accounts.FirstOrDefault(x => x.Original.Id == a.Id)?.Accept(a);
        }
        if (openGate) _e.OpenGate();
        _baseline = Snapshot();
        HasChanges = false;
        return true;
    }
}
