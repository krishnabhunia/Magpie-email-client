using System.Text.Json;
using System.Text.Json.Serialization;
using Magpie.Core.Models;

namespace Magpie.Core.Settings;

public enum RemoteImages { Ask = 0, Always = 1, Never = 2 }

public enum AiProviderKind { OpenAI = 0, Anthropic = 1, Ollama = 2, Custom = 3 }

public enum AiFeature { Summarise, Draft, Rewrite, Replies, ReplyDraft, ForwardDraft }

/// <summary>
/// The unified AI toggle model: one master switch, one provider, and independent feature switches.
/// A feature is live only when the master is on, the provider is configured, and its own switch is on.
/// </summary>
public sealed class AiSettings
{
    public bool Enabled { get; set; }
    public AiProviderKind Provider { get; set; } = AiProviderKind.OpenAI;
    public string Endpoint { get; set; } = "https://api.openai.com/v1";
    public string Model { get; set; } = "gpt-4.1-mini";

    public bool Summarise { get; set; }
    public bool Draft { get; set; }
    public bool Rewrite { get; set; }
    public bool Replies { get; set; }
    public AiReplySettings ReplyDrafts { get; set; } = new();

    /// <summary>Consents scoped to the feature, connection and full endpoint; changing any asks again.</summary>
    public List<string> Consents { get; set; } = new();

    public bool FeatureSwitch(AiFeature f) => f switch
    {
        AiFeature.Summarise => Summarise,
        AiFeature.Draft => Draft,
        AiFeature.Rewrite => Rewrite,
        AiFeature.Replies => Replies,
        AiFeature.ReplyDraft => ReplyDrafts?.Enabled == true,
        AiFeature.ForwardDraft => ReplyDrafts?.Enabled == true && ReplyDrafts.OnForward,
        _ => false,
    };

    public void SetFeature(AiFeature f, bool on)
    {
        switch (f)
        {
            case AiFeature.Summarise: Summarise = on; break;
            case AiFeature.Draft: Draft = on; break;
            case AiFeature.Rewrite: Rewrite = on; break;
            case AiFeature.Replies: Replies = on; break;
            case AiFeature.ReplyDraft: (ReplyDrafts ??= new()).Enabled = on; break;
            case AiFeature.ForwardDraft: (ReplyDrafts ??= new()).OnForward = on; break;
        }
    }

    public static (string endpoint, string model) Preset(AiProviderKind kind) => kind switch
    {
        AiProviderKind.OpenAI => ("https://api.openai.com/v1", "gpt-4.1-mini"),
        AiProviderKind.Anthropic => ("https://api.anthropic.com", "claude-haiku-4-5"),
        AiProviderKind.Ollama => ("http://localhost:11434/v1", "llama3.1:8b"),
        _ => ("http://localhost:1234/v1", "local-model"),
    };

    public static string ProviderName(AiProviderKind kind) => kind switch
    {
        AiProviderKind.OpenAI => "OpenAI", AiProviderKind.Anthropic => "Anthropic (Claude)", AiProviderKind.Ollama => "Ollama (this PC)", _ => "Other endpoint",
    };

    /// <summary>Design AI2: every AI connection set up (provider, endpoint, model); the one in use is <see cref="ActiveId"/>.
    /// <see cref="Provider"/> / <see cref="Endpoint"/> / <see cref="Model"/> always mirror the one in use.</summary>
    public List<AiConnection> Connections { get; set; } = new();
    public string ActiveId { get; set; } = "";
    public AiConnection? Active => Connections.FirstOrDefault(c => c.Id == ActiveId) ?? Connections.FirstOrDefault();

    /// <summary>Makes <see cref="Provider"/>, <see cref="Endpoint"/> and <see cref="Model"/> those of the connection in use.</summary>
    public void UseActive()
    {
        if (Active is not { } a) return;
        ActiveId = a.Id;
        Provider = a.Provider;
        Endpoint = a.Endpoint;
        Model = a.Model;
    }

    /// <summary>Old settings (one provider) become the first connection; every connection gets a name and an endpoint.</summary>
    public void NormaliseConnections()
    {
        (ReplyDrafts ??= new()).Normalise();
        Connections ??= new();
        if (Connections.Count == 0)
            Connections.Add(new AiConnection { Id = AiConnection.FirstId, Name = ProviderName(Provider), Provider = Provider, Endpoint = Endpoint, Model = Model });
        foreach (var c in Connections)
        {
            if (string.IsNullOrWhiteSpace(c.Id)) c.Id = AiConnection.NewId();
            if (string.IsNullOrWhiteSpace(c.Endpoint)) (c.Endpoint, _) = Preset(c.Provider);
            if (string.IsNullOrWhiteSpace(c.Name)) c.Name = ProviderName(c.Provider);
            c.Normalise();
        }
        Connections = Connections.DistinctBy(c => c.Id).ToList();
        UseActive();
    }

    public AiSettings Clone()
    {
        var c = (AiSettings)MemberwiseClone();
        c.Consents = new List<string>(Consents ?? new());
        c.ReplyDrafts = (ReplyDrafts ?? new()).Clone();
        c.Connections = (Connections ?? new()).Select(x => x.Clone()).ToList();
        return c;
    }
}

/// <summary>One AI connection (design AI2). Its key is in the SecretVault under <see cref="Security.SecretVault.AiKeyFor"/>.</summary>
public sealed class AiConnection
{
    /// <summary>The connection made from settings older than design AI2; its key keeps the old vault name.</summary>
    public const string FirstId = "main";
    public static string NewId() => Guid.NewGuid().ToString("N")[..10];

    public string Id { get; set; } = NewId();
    public string Name { get; set; } = "";
    public AiProviderKind Provider { get; set; } = AiProviderKind.OpenAI;
    public string Endpoint { get; set; } = "";
    public string Model { get; set; } = "";

    /// <summary>Design AM1: the models the provider listed for this key, newest first (empty until the first list).</summary>
    public List<Ai.AiModelInfo> Models { get; set; } = new();
    /// <summary>When <see cref="Models"/> was last fetched; null = never (the first list marks nothing "New").</summary>
    public DateTimeOffset? ModelsCheckedAt { get; set; }
    /// <summary>Request settings a model refused, as "model:parameter" (<see cref="Ai.RequestShape"/>) — learned, applied next time.</summary>
    public List<string> Unsupported { get; set; } = new();
    /// <summary>Creativity (temperature) 0–1 for models that accept it.</summary>
    public double Temperature { get; set; } = DefaultTemperature;
    /// <summary>The "New from …" notice the user dismissed, so it doesn't come back for that model.</summary>
    public string DismissedNewModel { get; set; } = "";

    public const double DefaultTemperature = 0.4;

    /// <summary>Old settings.json (before AM1) has none of the list fields.</summary>
    public void Normalise()
    {
        Models ??= new();
        Models = Models.Where(m => m != null && !string.IsNullOrWhiteSpace(m.Id)).ToList();
        foreach (var m in Models) if (string.IsNullOrWhiteSpace(m.Name)) m.Name = m.Id;
        Unsupported = (Unsupported ?? new()).Where(u => !string.IsNullOrWhiteSpace(u)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        DismissedNewModel ??= "";
        if (double.IsNaN(Temperature)) Temperature = DefaultTemperature;
        Temperature = Math.Clamp(Temperature, 0, 1);
    }

    public AiConnection Clone()
    {
        var c = (AiConnection)MemberwiseClone();
        c.Models = (Models ?? new()).Select(m => m.Clone()).ToList();
        c.Unsupported = new List<string>(Unsupported ?? new());
        return c;
    }
}

public sealed class TagDef
{
    public string Name { get; set; } = "";
    public string Color { get; set; } = "#14606E";
}

public sealed class QuickTemplate
{
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    /// <summary>Optional subject; missing/empty in older settings means a body-only template.</summary>
    public string Subject { get; set; } = "";
    public string Body { get; set; } = "";
}

/// <summary>Which sidebar sections, accounts and folders are open (design Q2). Remembered between runs.</summary>
public sealed class SidebarState
{
    public bool FoldersOpen { get; set; } = true;
    public bool AccountsOpen { get; set; } = true;
    public bool TagsOpen { get; set; } = true;
    /// <summary>Account ids whose folder list is open (accounts start closed).</summary>
    public List<string> OpenAccounts { get; set; } = new();
    /// <summary>"accountId|folderPath" of folders whose subfolders are shown (folders start closed).</summary>
    public List<string> OpenFolders { get; set; } = new();
    /// <summary>Design LB1: account ids whose Labels / Folders group is closed (the group starts open).</summary>
    public List<string> LabelsClosed { get; set; } = new();
    /// <summary>Design LB1: account ids that only show labels with unread mail (right-click menu).</summary>
    public List<string> OnlyUnreadLabels { get; set; } = new();
    /// <summary>Design LB1 C: "accountId|folderPath" of labels that never move into More labels ("Always show").</summary>
    public List<string> AlwaysShowLabels { get; set; } = new();
    /// <summary>Design LB1 C: "accountId|folderPath" → when the label was last opened (or first seen); 30 days without
    /// opening and no unread mail puts it in More labels.</summary>
    public Dictionary<string, DateTimeOffset> LabelOpened { get; set; } = new();

    public void Normalise()
    {
        OpenAccounts ??= new();
        OpenFolders ??= new();
        LabelsClosed ??= new();
        OnlyUnreadLabels ??= new();
        AlwaysShowLabels ??= new();
        LabelOpened ??= new();
    }
}

public enum ButtonStyle { IconAndName = 0, IconOnly = 1, NameOnly = 2 }

/// <summary>Folder numbers (design C2): unread / total, unread only, or none.</summary>
public enum CountsMode { UnreadAndTotal = 0, UnreadOnly = 1, Off = 2 }

/// <summary>Light or dark look (design B1). MatchWindows follows the Windows "app mode" setting.</summary>
public enum ThemeMode { MatchWindows = 0, Light = 1, Dark = 2 }

/// <summary>One customizable toolbar button. Id belongs to the reading-pane or compose toolbar catalog.</summary>
public sealed class ToolbarButton
{
    public string Id { get; set; } = "";
    public bool Visible { get; set; } = true;
}

/// <summary>Look and toolbar choices (designs C1–C3, S1).</summary>
public sealed class Appearance
{
    /// <summary>Every button the toolbar can show, in default order; the first <see cref="DefaultVisible"/> are on.</summary>
    public static readonly string[] ToolbarIds = { "archive", "delete", "snooze", "setaside", "remind", "tag", "pin", "move", "window", "unread", "replyall", "forward", "samepeople", "save" };
    public const int DefaultVisible = 9;
    /// <summary>
    /// Buttons that show at once when a newer version adds them to a toolbar saved before (design OW1: New window).
    /// Every other added button waits, hidden, in More until it is switched on.
    /// </summary>
    public static readonly string[] ShownWhenAdded = { "window", "samepeople", "save" };
    /// <summary>Reorderable rich-text entries in Compose → More. The destructive plain-text switch stays fixed at the top.</summary>
    public static readonly string[] ComposeMoreIds =
    {
        "quote", "rule", "superscript", "subscript", "alignRight", "justify", "paragraph", "language",
        "spellcheck", "ltr", "rtl", "pastePlain", "find", "replace", "shortcuts",
    };
    public static readonly IReadOnlyDictionary<string, string> ComposeMoreNames = new Dictionary<string, string>
    {
        ["quote"] = "Block quote", ["rule"] = "Horizontal line", ["superscript"] = "Superscript",
        ["subscript"] = "Subscript", ["alignRight"] = "Align right", ["justify"] = "Justify",
        ["paragraph"] = "Paragraph style", ["language"] = "Writing language", ["spellcheck"] = "Spellcheck",
        ["ltr"] = "Left-to-right paragraph", ["rtl"] = "Right-to-left paragraph",
        ["pastePlain"] = "Paste without formatting", ["find"] = "Find text", ["replace"] = "Find and replace",
        ["shortcuts"] = "Keyboard shortcuts",
    };

    public ThemeMode Theme { get; set; } = ThemeMode.MatchWindows;
    public ButtonStyle ButtonStyle { get; set; } = ButtonStyle.IconAndName;
    public bool Colourful { get; set; } = true;
    public CountsMode Counts { get; set; } = CountsMode.UnreadAndTotal;
    public bool ShowStatusBar { get; set; } = true;
    /// <summary>The message list's right-click menu follows the toolbar's order.</summary>
    public bool MenuFollowsToolbar { get; set; } = true;
    public List<ToolbarButton> Toolbar { get; set; } = DefaultToolbar();
    /// <summary>Compose toolbar command order and visibility; Attach and More are always available.</summary>
    public List<ToolbarButton> ComposeToolbar { get; set; } = ComposeToolbarCatalog.DefaultButtons();
    /// <summary>Compose → More rich-text item order. Missing entries from older settings are appended.</summary>
    public List<string> ComposeMoreOrder { get; set; } = ComposeMoreIds.ToList();
    public FolderHoverSettings FolderHover { get; set; } = new();
    public RowActionsSettings RowActions { get; set; } = new();
    /// <summary>Design DD1: how an email's auto-delete date shows (pointing at a row, on the row, in the reading pane).</summary>
    public DeleteDateLook DeleteDates { get; set; } = new();
    /// <summary>Design SP1: when the start-up screen shows (Always / only the first start after an update / Never).</summary>
    public SplashMode Splash { get; set; } = SplashMode.Always;
    /// <summary>Design SP1-B: your accounts as chips on the start-up screen.</summary>
    public bool SplashAccounts { get; set; } = true;

    public static List<ToolbarButton> DefaultToolbar() =>
        ToolbarIds.Select((id, i) => new ToolbarButton { Id = id, Visible = i < DefaultVisible || ShownWhenAdded.Contains(id) }).ToList();

    /// <summary>Drops unknown or repeated ids and appends buttons added in newer versions (hidden, except <see cref="ShownWhenAdded"/>).</summary>
    public void Normalise()
    {
        Toolbar ??= DefaultToolbar();
        var seen = new HashSet<string>();
        Toolbar = Toolbar.Where(b => b != null && ToolbarIds.Contains(b.Id) && seen.Add(b.Id)).ToList();
        foreach (var id in ToolbarIds)
            if (seen.Add(id)) Toolbar.Add(new ToolbarButton { Id = id, Visible = ShownWhenAdded.Contains(id) });
        ComposeToolbar = ComposeToolbarCatalog.Normalise(ComposeToolbar);
        ComposeMoreOrder ??= ComposeMoreIds.ToList();
        var composeSeen = new HashSet<string>(StringComparer.Ordinal);
        ComposeMoreOrder = ComposeMoreOrder.Where(id => id != null && ComposeMoreIds.Contains(id) && composeSeen.Add(id)).ToList();
        foreach (var id in ComposeMoreIds)
            if (composeSeen.Add(id)) ComposeMoreOrder.Add(id);
        (FolderHover ??= new()).Normalise();
        (RowActions ??= new()).Normalise();
        (DeleteDates ??= new()).Normalise();
        if (!Enum.IsDefined(Theme)) Theme = ThemeMode.MatchWindows;
        if (!Enum.IsDefined(Splash)) Splash = SplashMode.Always;
    }

    public Appearance Clone() => new()
    {
        Theme = Theme, ButtonStyle = ButtonStyle, Colourful = Colourful, Counts = Counts, ShowStatusBar = ShowStatusBar, MenuFollowsToolbar = MenuFollowsToolbar,
        Toolbar = Toolbar.Select(b => new ToolbarButton { Id = b.Id, Visible = b.Visible }).ToList(),
        ComposeToolbar = ComposeToolbarCatalog.Normalise(ComposeToolbar),
        ComposeMoreOrder = (ComposeMoreOrder ?? ComposeMoreIds.ToList()).ToList(),
        FolderHover = FolderHover.Clone(), RowActions = RowActions.Clone(), DeleteDates = DeleteDates.Clone(),
        Splash = Splash, SplashAccounts = SplashAccounts,
    };
}

/// <summary>
/// Design DD1: which option shows an email's auto-delete date — pointing at a row (H1 tooltip, H2 card, H3 the tag grows),
/// on the row (L1 countdown pill, L2 the date becomes the delete date, L3 red edge + clock, L4 ring) and in the reading pane
/// (R1 banner with a countdown bar, R2 chip next to the subject, R3 on each email of the conversation).
/// </summary>
public sealed class DeleteDateLook
{
    public static readonly string[] HoverIds = { "H1", "H2", "H3" };
    public static readonly string[] ListIds = { "L1", "L2", "L3", "L4" };
    public static readonly string[] ReaderIds = { "R1", "R2", "R3" };

    public string Hover { get; set; } = "H1";
    public string List { get; set; } = "L1";
    public string Reader { get; set; } = "R1";

    public void Normalise()
    {
        Hover = Pick(Hover, HoverIds);
        List = Pick(List, ListIds);
        Reader = Pick(Reader, ReaderIds);
    }

    private static string Pick(string? id, string[] ids) =>
        ids.FirstOrDefault(x => x.Equals((id ?? "").Trim(), StringComparison.OrdinalIgnoreCase)) ?? ids[0];

    public DeleteDateLook Clone() => new() { Hover = Hover, List = List, Reader = Reader };

    public override string ToString() => $"{Hover}, {List}, {Reader}";
}

/// <summary>Updates from GitHub Releases (design U1).</summary>
public sealed class UpdateSettings
{
    /// <summary>
    /// "Auto update" (design A1): check at start and once a day, download, check and install new versions in the
    /// background (they run from the next start). Null in settings saved before 1.2.0 — taken from the two old switches.
    /// </summary>
    public bool? AutoUpdate { get; set; }
    /// <summary>Kept in step with <see cref="AutoUpdate"/> so an older Magpie reads the same choice.</summary>
    public bool AutoCheck { get; set; } = true;
    public bool AutoDownload { get; set; } = true;
    public bool IncludePrerelease { get; set; }
    /// <summary>"Skip this version": not offered again by automatic checks.</summary>
    public string SkippedVersion { get; set; } = "";
    public DateTimeOffset? LastCheck { get; set; }
}

public sealed class WindowPlacement
{
    public double Left { get; set; } = double.NaN;
    public double Top { get; set; } = double.NaN;
    public double Width { get; set; } = 1320;
    public double Height { get; set; } = 840;
    public bool Maximized { get; set; }
    public double ListWidth { get; set; } = 400;
    /// <summary>Sidebar width (design H1): 200–420 px; narrower than that snaps to the icon rail.</summary>
    public double SidebarWidth { get; set; } = SidebarDefault;
    /// <summary>The sidebar is the slim icon rail.</summary>
    public bool SidebarRail { get; set; }
    /// <summary>The sidebar is hidden (Ctrl+Shift+B).</summary>
    public bool SidebarHidden { get; set; }

    public const double SidebarDefault = 264, SidebarMin = 200, SidebarMax = 420, RailWidth = 64;

    /// <summary>Snaps a dragged width: below the minimum → rail; otherwise clamped to the allowed range.</summary>
    public static (double width, bool rail) SnapSidebar(double dragged) =>
        dragged < SidebarMin ? (SidebarDefault, true) : (Math.Clamp(dragged, SidebarMin, SidebarMax), false);
}

/// <summary>Last compose-window dimensions and monitor position, independent of the inbox window.</summary>
public sealed class ComposeWindowPlacement
{
    public bool HasSavedPlacement { get; set; }
    public double Left { get; set; }
    public double Top { get; set; }
    public double Width { get; set; } = 980;
    public double Height { get; set; } = 720;
    public bool Maximized { get; set; }

    public void Normalise()
    {
        Width = double.IsFinite(Width) ? Math.Clamp(Width, 640, 4000) : 980;
        Height = double.IsFinite(Height) ? Math.Clamp(Height, 460, 3000) : 720;
        if (!double.IsFinite(Left) || !double.IsFinite(Top)) HasSavedPlacement = false;
    }
}

/// <summary>Design OW1: the last size and place of an email's own window; the next one opens there.</summary>
public sealed class EmailWindowPlacement
{
    public const double DefaultWidth = 860, DefaultHeight = 760, MinWidth = 520, MinHeight = 380;

    public bool HasSavedPlacement { get; set; }
    public double Left { get; set; }
    public double Top { get; set; }
    public double Width { get; set; } = DefaultWidth;
    public double Height { get; set; } = DefaultHeight;
    public bool Maximized { get; set; }

    public void Normalise()
    {
        Width = double.IsFinite(Width) ? Math.Clamp(Width, MinWidth, 4000) : DefaultWidth;
        Height = double.IsFinite(Height) ? Math.Clamp(Height, MinHeight, 3000) : DefaultHeight;
        if (!double.IsFinite(Left) || !double.IsFinite(Top)) HasSavedPlacement = false;
    }
}

/// <summary>Folder details on hover (design H2).</summary>
public sealed class FolderHoverSettings
{
    /// <summary>Every line the card can show, in display order.</summary>
    public static readonly string[] LineIds = { "unread", "total", "today", "oldest", "last", "messages", "size", "attach" };
    public static readonly string[] DefaultLines = { "unread", "total", "today", "oldest", "last" };
    public static string NameOf(string id) => id switch
    {
        "unread" => "Unread conversations", "total" => "Total conversations", "today" => "Today", "oldest" => "Oldest unread",
        "last" => "Last received", "messages" => "Messages (every email)", "size" => "Size on server", "attach" => "With attachments", _ => id,
    };

    public bool Enabled { get; set; } = true;
    public List<string> Lines { get; set; } = DefaultLines.ToList();
    /// <summary>Delay before the card appears, ms: 50 to 1000 in steps of 50.</summary>
    public int DelayMs { get; set; } = 600;
    public const int DelayStepMs = 50, MaxDelayMs = 1000;

    public void Normalise()
    {
        Lines ??= DefaultLines.ToList();
        var seen = new HashSet<string>();
        Lines = LineIds.Where(id => Lines.Contains(id) && seen.Add(id)).ToList();
        DelayMs = DelayMs <= 0 ? 600 : Math.Clamp((int)Math.Round(DelayMs / (double)DelayStepMs) * DelayStepMs, DelayStepMs, MaxDelayMs);
    }

    public FolderHoverSettings Clone() => new() { Enabled = Enabled, Lines = Lines.ToList(), DelayMs = DelayMs };
}

/// <summary>When the action buttons on an email row show (design H3).</summary>
public enum RowActionsMode { OnHover = 0, Always = 1, Never = 2 }

/// <summary>Action buttons on email rows + multi-select (design H3).</summary>
public sealed class RowActionsSettings
{
    /// <summary>Every action a row can offer, in the order they are listed in Settings.</summary>
    public static readonly string[] ActionIds = { "archive", "delete", "snooze", "setaside", "read", "pin", "remind", "tag", "move", "spam" };
    public static readonly string[] DefaultIds = { "archive", "delete", "snooze", "read", "pin" };
    public const int MaxButtons = 5;

    public RowActionsMode Mode { get; set; } = RowActionsMode.OnHover;
    /// <summary>Chosen buttons in order (at most <see cref="MaxButtons"/>).</summary>
    public List<string> Ids { get; set; } = DefaultIds.ToList();
    /// <summary>Ask before deleting more than this many conversations at once (0 = never ask).</summary>
    public int ConfirmDeleteOver { get; set; } = 10;
    /// <summary>Seconds a bulk archive / delete / move waits before it happens (Undo in the bar).</summary>
    public int BulkUndoSeconds { get; set; } = 8;

    public void Normalise()
    {
        Ids ??= DefaultIds.ToList();
        var seen = new HashSet<string>();
        Ids = Ids.Where(id => id != null && ActionIds.Contains(id) && seen.Add(id)).Take(MaxButtons).ToList();
        ConfirmDeleteOver = Math.Clamp(ConfirmDeleteOver, 0, 1000);
        BulkUndoSeconds = Math.Clamp(BulkUndoSeconds, 0, 30);
    }

    public RowActionsSettings Clone() => new() { Mode = Mode, Ids = Ids.ToList(), ConfirmDeleteOver = ConfirmDeleteOver, BulkUndoSeconds = BulkUndoSeconds };
}

/// <summary>Gatekeeper (design B7, off by default).</summary>
public sealed class GatekeeperSettings
{
    public bool Enabled { get; set; }
    /// <summary>Senders let in: their mail goes straight to the Inbox.</summary>
    public List<string> Allowed { get; set; } = new();
    /// <summary>Senders blocked: their mail goes to Spam (nothing is deleted), even with the Gatekeeper off.</summary>
    public List<string> Blocked { get; set; } = new();

    public void Normalise()
    {
        static List<string> Clean(List<string>? l) => (l ?? new()).Where(a => !string.IsNullOrWhiteSpace(a) && a.Contains('@'))
            .Select(a => a.Trim().ToLowerInvariant()).Distinct().ToList();
        Allowed = Clean(Allowed);
        Blocked = Clean(Blocked);
        Allowed.RemoveAll(Blocked.Contains);
    }
}

public sealed class AppSettings
{
    public int SchemaVersion { get; set; } = 1;
    public List<Account> Accounts { get; set; } = new();

    // General
    public bool StartWithWindows { get; set; }
    public bool CloseToTray { get; set; } = true;
    public int UndoSendSeconds { get; set; } = 10;
    public RemoteImages RemoteImages { get; set; } = RemoteImages.Ask;
    public List<string> TrustedImageSenders { get; set; } = new();
    public bool SmartInbox { get; set; } = true;
    public bool MarkReadOnOpen { get; set; } = true;
    /// <summary>Design OW1: a double-click (or Enter) on an email in the list opens it in its own window.</summary>
    public bool OpenInWindowOnDoubleClick { get; set; } = true;
    public int SyncIntervalMinutes { get; set; } = 5;
    /// <summary>When the last settings backup was saved (design EX1), shown in Settings → General.</summary>
    public DateTimeOffset? LastBackup { get; set; }

    // Notifications
    public bool Notifications { get; set; } = true;
    /// <summary>Spark-style: only notify for mail from people (not newsletters / notifications).</summary>
    public bool NotifyPeopleOnly { get; set; } = true;
    public bool NotificationSound { get; set; } = true;

    /// <summary>Smart-inbox choices made by the user ("always put this sender in People").</summary>
    public Dictionary<string, Category> SenderCategories { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public List<TagDef> Tags { get; set; } = new()
    {
        new() { Name = "Important", Color = "#B3261E" },
        new() { Name = "Waiting", Color = "#B45309" },
        new() { Name = "Personal", Color = "#4B3F86" },
        new() { Name = "Work", Color = "#14606E" },
    };

    /// <summary>Quick replies (design B6): one click under a conversation sends one, with the normal Undo window.</summary>
    public List<string> QuickReplies { get; set; } = new() { "Thanks!", "Got it, will do.", "Sounds good to me." };

    public List<QuickTemplate> Templates { get; set; } = new()
    {
        new() { Name = "Thanks, received", Body = "Thanks — received. I'll get back to you shortly." },
        new() { Name = "Will check and revert", Body = "Thanks for this. Let me check and get back to you by end of day." },
    };

    // OAuth apps registered by the user (see docs/SIGN-IN-SETUP.md)
    public string GoogleClientId { get; set; } = "";
    public string GoogleClientSecret { get; set; } = "";
    public string MicrosoftClientId { get; set; } = "";

    public AiSettings Ai { get; set; } = new();
    public WindowPlacement Window { get; set; } = new();
    public ComposeWindowPlacement ComposeWindow { get; set; } = new();
    public EmailWindowPlacement EmailWindow { get; set; } = new();
    /// <summary>Design CW1: Settings → General → Writing emails.</summary>
    public ComposeDefaults Compose { get; set; } = new();
    /// <summary>Designs RG1–RG5: recipients of sent emails kept as groups ("Email the same people again").</summary>
    public RecipientGroupSettings RecipientGroups { get; set; } = new();
    /// <summary>Design DR1 (OP2): how the ordered lists in Settings are dragged.</summary>
    public ReorderStyle Reorder { get; set; } = ReorderStyle.Grip;
    /// <summary>Designs SE1–SE2 (OP2): Settings → General → Saving emails.</summary>
    public Magpie.Core.Mail.SaveEmailSettings SaveEmails { get; set; } = new();
    /// <summary>Design SM5: Settings → Right-click menu ("Send with Magpie" in File Explorer / Finder).</summary>
    public Magpie.Core.SendWith.SendWithSettings SendWithMagpie { get; set; } = new();
    public SidebarState Sidebar { get; set; } = new();
    public Appearance Appearance { get; set; } = new();
    public TypographySettings Typography { get; set; } = new();
    public UpdateSettings Updates { get; set; } = new();
    /// <summary>Gatekeeper (design B7): new senders wait at the door; allowed / blocked addresses.</summary>
    public GatekeeperSettings Gatekeeper { get; set; } = new();
    /// <summary>Design TB1 (T7): emails in Trash longer than this are deleted for good (0 = never; 7 or 30).</summary>
    public int EmptyTrashAfterDays { get; set; }
    /// <summary>Design DP1 (D7): a new auto-delete rule also starts on the emails already in the Inbox.</summary>
    public bool AutoDeleteIncludePast { get; set; } = true;
    /// <summary>Rules / filters (design B5), run top to bottom on new Inbox mail.</summary>
    public List<Mail.MailRule> Rules { get; set; } = new();
    /// <summary>Design SY1: a locked copy of the accounts (and settings) in the home mailbox, for Magpie on other PCs.</summary>
    public AccountsCopySettings AccountsCopy { get; set; } = new();

    [JsonIgnore]
    public static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
        PropertyNameCaseInsensitive = true,
        NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals,
    };
}

/// <summary>Loads/saves settings.json atomically; a corrupt file is kept as .bad and defaults are used.</summary>
public sealed class SettingsStore
{
    private readonly string _path;
    private readonly object _gate = new();
    public AppSettings Current { get; private set; } = new();
    public event Action? Changed;
    /// <summary>Just before every write (also the quiet ones), under the save lock.</summary>
    public event Action<AppSettings>? Saving;

    public SettingsStore(string path) { _path = path; }

    public AppSettings Load()
    {
        lock (_gate)
        {
            try
            {
                if (File.Exists(_path))
                {
                    var s = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(_path), AppSettings.Json);
                    Current = s ?? new AppSettings();
                }
            }
            catch (Exception ex)
            {
                Log.Error("settings.json unreadable — using defaults", ex);
                try { File.Copy(_path, _path + ".bad", true); } catch { }
                Current = new AppSettings();
            }
            Normalise(Current);
            return Current;
        }
    }

    internal static void Normalise(AppSettings s)
    {
        s.Accounts ??= new();
        s.EmptyTrashAfterDays = s.EmptyTrashAfterDays switch { <= 0 => 0, <= 7 => 7, _ => 30 };   // never, 7 or 30 days (design TB1)
        // Design SG1: an account with no signature yet gets the default one, once.
        foreach (var a in s.Accounts)
        {
            if (a.SignatureDefaultApplied || !string.IsNullOrWhiteSpace(a.SignatureHtml) || !string.IsNullOrWhiteSpace(a.Signature)) continue;
            a.SignatureHtml = Mail.Composer.DefaultSignatureHtml(a);
            a.SignatureDefaultApplied = true;
        }
        s.Ai ??= new();
        s.Ai.Consents ??= new();
        s.Tags ??= new();
        s.Templates ??= new();
        s.Templates = s.Templates.Where(t => t != null).ToList();
        foreach (var template in s.Templates) template.Category = Mail.ComposeTemplates.CategoryName(template.Category);
        s.QuickReplies = (s.QuickReplies ?? new()).Where(q => !string.IsNullOrWhiteSpace(q)).Select(q => q.Trim()).Distinct().ToList();
        foreach (var a in s.Accounts.Where(a => a != null))
        {
            a.SenderAliases = Mail.SenderIdentities.Normalise(a.SenderAliases, a.Email);
            a.Signature ??= "";
            a.SignatureHtml ??= "";
            a.MaxOutgoingMessageMb = a.MaxOutgoingMessageMb <= 0 ? 25 : Math.Min(a.MaxOutgoingMessageMb, 100);
            a.ReplyTo = ComposeDefaults.CleanReplyTo(a.ReplyTo);
            // 1.2.0: the plain-text signature becomes the rich one, once (afterwards Signature mirrors it as text).
            if (a.SignatureHtml.Length == 0 && a.Signature.Trim().Length > 0) a.SignatureHtml = Mail.Composer.LegacySignatureHtml(a.Signature);
        }
        s.TrustedImageSenders ??= new();
        s.Window ??= new();
        (s.ComposeWindow ??= new()).Normalise();
        (s.EmailWindow ??= new()).Normalise();
        (s.Compose ??= new()).Normalise();
        (s.RecipientGroups ??= new()).Normalise();
        if (!Enum.IsDefined(s.Reorder)) s.Reorder = ReorderStyle.Grip;
        (s.SaveEmails ??= new()).Normalise();
        (s.SendWithMagpie ??= new()).Normalise();
        s.Sidebar ??= new();
        s.Sidebar.Normalise();
        s.Appearance ??= new();
        s.Appearance.Normalise();
        (s.Typography ??= new()).Normalise();
        s.Updates ??= new();
        s.Updates.SkippedVersion ??= "";
        s.Updates.AutoUpdate ??= s.Updates.AutoCheck && s.Updates.AutoDownload;
        s.Updates.AutoCheck = s.Updates.AutoDownload = s.Updates.AutoUpdate.Value;
        s.Rules = Mail.RuleEngine.Normalise(s.Rules);
        (s.Gatekeeper ??= new()).Normalise();
        s.SenderCategories = new Dictionary<string, Category>(s.SenderCategories ?? new(), StringComparer.OrdinalIgnoreCase);
        s.UndoSendSeconds = Math.Clamp(s.UndoSendSeconds, 0, 30);
        s.SyncIntervalMinutes = Math.Clamp(s.SyncIntervalMinutes, 1, 120);
        if (string.IsNullOrWhiteSpace(s.Ai.Endpoint)) (s.Ai.Endpoint, _) = AiSettings.Preset(s.Ai.Provider);
        s.Ai.NormaliseConnections();
        (s.AccountsCopy ??= new()).Normalise();
    }

    /// <summary>Writes settings.json. <paramref name="notify"/> false = UI-state only (sidebar, window size): no Changed event.</summary>
    public void Save(AppSettings? s = null, bool notify = true)
    {
        lock (_gate)
        {
            if (s != null) Current = s;
            Normalise(Current);
            // Design SY1: the accounts copy notes what changed (and when) in the same write, so the time survives a crash.
            try { Saving?.Invoke(Current); } catch (Exception ex) { Log.Warn("settings: " + ex.Message); }
            var tmp = _path + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(Current, AppSettings.Json));
            File.Move(tmp, _path, true);
        }
        if (notify) Changed?.Invoke();
    }
}
