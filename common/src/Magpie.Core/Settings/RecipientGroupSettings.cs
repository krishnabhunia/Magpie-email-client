namespace Magpie.Core.Settings;

/// <summary>Designs RG1–RG5: the people of one email, kept so a new email to the same To / Cc / Bcc is one click away.</summary>
public sealed class RecipientGroup
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    /// <summary>The name of a pinned group; empty for a recent one (shown as "Rahul, Anita +3").</summary>
    public string Name { get; set; } = "";
    /// <summary>Pinned groups stay for good; recent ones are the last <see cref="RecipientGroupSettings.MaxRecent"/>.</summary>
    public bool Pinned { get; set; }
    public string AccountId { get; set; } = "";
    /// <summary>The "send as" address used last time; empty = the account's own.</summary>
    public string SenderAddress { get; set; } = "";
    public string To { get; set; } = "";
    public string Cc { get; set; } = "";
    public string Bcc { get; set; } = "";
    public DateTimeOffset LastUsed { get; set; }
    /// <summary>The subject of the email it was last used for (only to tell recent groups apart).</summary>
    public string LastSubject { get; set; } = "";
    /// <summary>False after "Don't ask again for this group" (RG4).</summary>
    public bool AskOnChange { get; set; } = true;

    public RecipientGroup Clone() => (RecipientGroup)MemberwiseClone();
}

/// <summary>Kept in settings.json on this computer only; never the subject, the text or the attachments of an email.</summary>
public sealed class RecipientGroupSettings
{
    public const int MaxRecent = 20;
    public const int MaxPinned = 200;

    /// <summary>Design RG1 A: every email sent to two or more people is kept as a recent group.</summary>
    public bool KeepRecent { get; set; } = true;
    /// <summary>Design RG8: also keep an email to one person as a recent group. Off = two or more people, as before.</summary>
    public bool RememberSingle { get; set; }
    /// <summary>Design RG6: the icon of saved groups — "pin" (default), "bookmark" or "arrow".</summary>
    public string Icon { get; set; } = "pin";
    /// <summary>Design RG6: icons on every group line (New message ▾, Contacts → Groups). Off = only "Save recipients as group…".</summary>
    public bool IconsEverywhere { get; set; } = true;
    /// <summary>Design RG7 B: tick boxes on the Contacts page, for "New group from selected". Off = type or paste only.</summary>
    public bool ContactTickBoxes { get; set; }
    public List<RecipientGroup> Groups { get; set; } = new();

    public void Normalise()
    {
        Groups ??= new();
        Icon = (Icon ?? "").Trim().ToLowerInvariant() is "bookmark" or "arrow" ? Icon!.Trim().ToLowerInvariant() : "pin";
        Groups.RemoveAll(g => g == null);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var g in Groups)
        {
            if (string.IsNullOrWhiteSpace(g.Id) || !seen.Add(g.Id)) { g.Id = Guid.NewGuid().ToString("N"); seen.Add(g.Id); }
            g.Name = (g.Name ?? "").Trim();
            g.AccountId ??= "";
            g.SenderAddress ??= "";
            g.To ??= "";
            g.Cc ??= "";
            g.Bcc ??= "";
            g.LastSubject ??= "";
            if (g.Pinned && g.Name.Length == 0) g.Pinned = false;   // a pinned group always has a name
        }
        Groups.RemoveAll(g => string.IsNullOrWhiteSpace(g.To + g.Cc + g.Bcc));
        Trim();
    }

    /// <summary>Keeps every pinned group (up to <see cref="MaxPinned"/>) and the newest <see cref="MaxRecent"/> recent ones.</summary>
    public void Trim()
    {
        var keep = Groups.Where(g => g.Pinned).OrderByDescending(g => g.LastUsed).Take(MaxPinned)
            .Concat(Groups.Where(g => !g.Pinned).OrderByDescending(g => g.LastUsed).Take(MaxRecent)).ToHashSet();
        Groups.RemoveAll(g => !keep.Contains(g));
    }
}
