using Magpie.Core.Models;
using Magpie.Core.Settings;
using MimeKit;

namespace Magpie.Core.Mail;

/// <summary>One address that differs between a group and the email being sent (RG4).</summary>
public sealed record GroupChange(string Address, string Display, string Field, string WasField);

/// <summary>Design RG4: what changed between a group and the recipients now in the email.</summary>
public sealed class GroupChanges
{
    public List<GroupChange> Added { get; } = new();
    public List<GroupChange> Removed { get; } = new();
    public List<GroupChange> Moved { get; } = new();
    public bool Any => Added.Count + Removed.Count + Moved.Count > 0;

    /// <summary>The dialog's lines: "Added", "Removed", "Moved" with their people; only the kinds that happened.</summary>
    public IReadOnlyList<(string Kind, string Text)> Lines()
    {
        var lines = new List<(string, string)>();
        if (Added.Count > 0) lines.Add(("Added", string.Join(" · ", Added.Select(c => $"{c.Display} ({c.Field})"))));
        if (Removed.Count > 0) lines.Add(("Removed", string.Join(" · ", Removed.Select(c => $"{c.Display} ({c.WasField})"))));
        if (Moved.Count > 0) lines.Add(("Moved", string.Join(" · ", Moved.Select(c => $"{c.Display}: {c.WasField} → {c.Field}"))));
        return lines;
    }
}

/// <summary>
/// Designs RG1–RG5 ("Email the same people again"): recipients of sent emails kept as groups — recent ones by
/// themselves, pinned ones with a name — and a new email to the same To / Cc / Bcc with subject and text left empty.
/// </summary>
public static class RecipientGroups
{
    public const string AgainWords = "Email them again";
    public const string SamePeopleWords = "New email to same people";
    public const string SamePeopleButton = "Same people";
    public const string SamePeopleTip = "New email to the same To, Cc and Bcc, with subject and text empty";
    public const string SaveWords = "Save recipients as group…";
    public const string ManageWords = "Manage groups…";
    public const string PinnedHeading = "Pinned groups";
    public const string RecentHeading = "Recent";
    public const string NothingYet = "No groups yet. Send an email to two or more people, or make one with New group.";
    public const string NewGroupWords = "New group…";
    public const string NewGroupTitle = "New group";
    public const string FromSelectedWords = "New group from selected";

    // ── designs RG6 / RG8 / OP1: icons, one person, and the choices in Settings ──

    /// <summary>Icon ids (Windows icon set, Mac menu icons): a group, a new group, and the three choices for a saved group.</summary>
    public const string GroupIcon = "group";
    public const string NewGroupIcon = "newgroup";
    public static readonly (string Id, string Label, string IconId)[] IconChoices =
    {
        ("pin", "People + pin", "savegroup"),
        ("bookmark", "People + bookmark", "savegroupmark"),
        ("arrow", "People + save arrow", "savegrouparrow"),
    };

    /// <summary>The icon of saved (pinned) groups and of "Save recipients as group…", as chosen in Settings.</summary>
    public static string SaveIcon(RecipientGroupSettings s) => IconChoices.FirstOrDefault(c => c.Id == s.Icon) is { IconId: { } id } ? id : "savegroup";

    /// <summary>An email is kept as a recent group from this many people on: two, or one when "Every email, also to one person" is chosen.</summary>
    public static int MinToRemember(RecipientGroupSettings s) => s.RememberSingle ? 1 : 2;

    public const string RememberTwoWords = "Emails to two or more people";
    public const string RememberOneWords = "Every email, also to one person";

    /// <summary>The words follow the number of people: "same person" for one, "same people" for more.</summary>
    public static string SamePeopleWordsFor(int people) => people == 1 ? "New email to same person" : SamePeopleWords;
    public static string SamePeopleButtonFor(int people) => people == 1 ? "Same person" : SamePeopleButton;
    public static string SaveWordsFor(int people) => people == 1 ? "Save recipient as group…" : SaveWords;
    public static string AgainWordsFor(int people) => people == 1 ? "Email again" : AgainWords;

    /// <summary>
    /// A pasted list as one address line: semicolons and line breaks count as commas, so a column copied from a sheet
    /// or a line from another mail app becomes separate people.
    /// </summary>
    public static string Tidy(string? pasted)
    {
        var parts = (pasted ?? "").Replace("\r", "\n").Split(new[] { '\n', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return string.Join(", ", parts.Select(p => p.Trim().Trim(',').Trim()).Where(p => p.Length > 0));
    }

    /// <summary>Design RG7: an empty group to fill in, from the first account that can send.</summary>
    public static RecipientGroup Blank(IReadOnlyList<Account> accounts)
    {
        var from = accounts.FirstOrDefault(a => a.Enabled) ?? accounts.FirstOrDefault();
        return new RecipientGroup { AccountId = from?.Id ?? "", Pinned = true };
    }

    /// <summary>Design RG7 B: the ticked contacts as the To line of a new group.</summary>
    public static string ToLine(IEnumerable<(string Name, string Address)> people) =>
        Composer.FormatList(people.Where(p => !string.IsNullOrWhiteSpace(p.Address)).GroupBy(p => Norm(p.Address)).Select(g => g.First())
            .Select(p => new MailboxAddress(string.IsNullOrWhiteSpace(p.Name) ? null : p.Name.Trim(), p.Address.Trim())));

    private static IEnumerable<MailboxAddress> People(string line) => Composer.ParseAddresses(line).Mailboxes;

    private static string Norm(string address) => (address ?? "").Trim().ToLowerInvariant();

    /// <summary>How many different people a To / Cc / Bcc set has.</summary>
    public static int Count(string to, string cc, string bcc) =>
        People(to).Concat(People(cc)).Concat(People(bcc)).Select(m => Norm(m.Address)).Where(a => a.Length > 0).Distinct().Count();

    public static int Count(RecipientGroup g) => Count(g.To, g.Cc, g.Bcc);

    /// <summary>Two sets are the same people when each field holds the same addresses, in any order.</summary>
    public static string Key(string to, string cc, string bcc)
    {
        static string Field(string line) => string.Join(",", People(line).Select(m => Norm(m.Address)).Where(a => a.Length > 0).Distinct().OrderBy(a => a, StringComparer.Ordinal));
        return Field(to) + "|" + Field(cc) + "|" + Field(bcc);
    }

    public static string Key(RecipientGroup g) => Key(g.To, g.Cc, g.Bcc);

    private static string Short(MailboxAddress m)
    {
        var name = (m.Name ?? "").Trim();
        if (name.Length == 0) return m.Address;
        var first = name.Split(' ', StringSplitOptions.RemoveEmptyEntries)[0].Trim(',', '"');
        return first.Length > 1 ? first : name;
    }

    /// <summary>A pinned group's name, else its people: "Rahul, Anita +3".</summary>
    public static string DisplayName(RecipientGroup g)
    {
        if (!string.IsNullOrWhiteSpace(g.Name)) return g.Name.Trim();
        var people = People(g.To).Concat(People(g.Cc)).Concat(People(g.Bcc))
            .GroupBy(m => Norm(m.Address)).Select(x => x.First()).ToList();
        if (people.Count == 0) return "(nobody)";
        var shown = string.Join(", ", people.Take(2).Select(Short));
        return people.Count > 2 ? $"{shown} +{people.Count - 2}" : shown;
    }

    public static string CountText(RecipientGroup g)
    {
        var n = Count(g);
        return n == 1 ? "1 person" : $"{n} people";
    }

    /// <summary>"To 2 · Cc 2 · Bcc 1" — only the fields in use.</summary>
    public static string Summary(RecipientGroup g)
    {
        var parts = new List<string>();
        void Add(string label, string line) { var n = People(line).Count(); if (n > 0) parts.Add($"{label} {n}"); }
        Add("To", g.To);
        Add("Cc", g.Cc);
        Add("Bcc", g.Bcc);
        return string.Join(" · ", parts);
    }

    /// <summary>"today", "yesterday", "3 days", "2 weeks", "5 months" — when a group was last used.</summary>
    public static string Ago(DateTimeOffset when, DateTimeOffset now)
    {
        if (when == default) return "";
        var days = (int)Math.Floor((now.ToLocalTime().Date - when.ToLocalTime().Date).TotalDays);
        return days <= 0 ? "today" : days == 1 ? "yesterday" : days < 14 ? $"{days} days" : days < 60 ? $"{days / 7} weeks" : days < 730 ? $"{days / 30} months" : $"{days / 365} years";
    }

    public static IReadOnlyList<RecipientGroup> Pinned(RecipientGroupSettings s) =>
        s.Groups.Where(g => g.Pinned).OrderBy(g => g.Name, StringComparer.CurrentCultureIgnoreCase).ToList();

    public static IReadOnlyList<RecipientGroup> Recent(RecipientGroupSettings s) =>
        s.Groups.Where(g => !g.Pinned).OrderByDescending(g => g.LastUsed).ToList();

    public static RecipientGroup? Find(RecipientGroupSettings s, string id) => s.Groups.FirstOrDefault(g => g.Id == id);

    /// <summary>The saved group with exactly these people (a pinned one first), else <paramref name="people"/> itself (not saved).</summary>
    public static RecipientGroup Known(RecipientGroupSettings s, RecipientGroup people)
    {
        var key = Key(people);
        return s.Groups.Where(g => Key(g) == key).OrderByDescending(g => g.Pinned).FirstOrDefault() ?? people;
    }

    /// <summary>
    /// What a new email to the people of an email starts from ("New email to same people", "Email them again"): the
    /// saved group with these people when there is one, so a change can be saved to it — but always with the account
    /// and From address of that email, not the ones the group was last used with. A work email stays a work email.
    /// </summary>
    public static RecipientGroup StartFrom(RecipientGroupSettings s, RecipientGroup people)
    {
        var known = Known(s, people);
        if (ReferenceEquals(known, people) || people.AccountId.Length == 0) return known;
        if (known.AccountId == people.AccountId && string.Equals(known.SenderAddress, people.SenderAddress, StringComparison.OrdinalIgnoreCase)) return known;
        var start = known.Clone();   // same Id: the compose window still finds the saved group
        start.AccountId = people.AccountId;
        start.SenderAddress = people.SenderAddress;
        return start;
    }

    /// <summary>
    /// The newest email you actually sent in a conversation: one of yours that is not a draft (a reply still waiting
    /// in Drafts has your address in From too, and its people may not be final).
    /// </summary>
    public static MessageRow? LatestSent(IEnumerable<MessageRow> messages, Func<MessageRow, bool> isMine, IReadOnlySet<long> draftFolders) =>
        messages.LastOrDefault(m => isMine(m) && (m.Flags & MessageFlags.Draft) == 0 && !draftFolders.Contains(m.FolderId));

    /// <summary>
    /// Design RG1 A: called when an email is queued. Two or more people (one, with RG8's setting) → the matching group is marked as used, or a
    /// recent group is added (the oldest recent ones beyond 20 go). Returns the group, or null when nothing was kept.
    /// </summary>
    public static RecipientGroup? Record(RecipientGroupSettings s, string accountId, string senderAddress, string to, string cc, string bcc, string subject, DateTimeOffset now)
    {
        if (Count(to, cc, bcc) < MinToRemember(s)) return null;
        var key = Key(to, cc, bcc);
        // A pinned group with these people wins over a recent one: no recent twin of a pinned group.
        var match = s.Groups.Where(g => Key(g) == key).OrderByDescending(g => g.Pinned).FirstOrDefault();
        if (match != null)
        {
            match.LastUsed = now;
            match.LastSubject = subject ?? "";
            if (!match.Pinned || match.AccountId.Length == 0) { match.AccountId = accountId; match.SenderAddress = senderAddress ?? ""; }
            return match;
        }
        if (!s.KeepRecent) return null;
        var g = new RecipientGroup
        {
            AccountId = accountId, SenderAddress = senderAddress ?? "", To = Clean(to), Cc = Clean(cc), Bcc = Clean(bcc),
            LastUsed = now, LastSubject = subject ?? "",
        };
        s.Groups.Add(g);
        s.Trim();
        return g;
    }

    /// <summary>A field as it is stored: valid addresses, each once, in the order typed.</summary>
    public static string Clean(string line)
    {
        var seen = new HashSet<string>();
        return string.Join(", ", People(line).Where(m => seen.Add(Norm(m.Address))).Select(m => m.ToString()));
    }

    /// <summary>The people of an email you sent, as a group that is not saved yet ("New email to same people").</summary>
    public static RecipientGroup FromMessage(MessageRow sent) => new()
    {
        AccountId = sent.AccountId, SenderAddress = sent.FromAddress ?? "",
        To = Clean(sent.To), Cc = Clean(sent.Cc), Bcc = Clean(sent.Bcc), LastSubject = sent.Subject ?? "", LastUsed = sent.Date,
    };

    /// <summary>
    /// Design RG3: the new email — same To / Cc / Bcc and From, subject and text empty. The account falls back to the
    /// first one that can send when the group's account is gone or switched off.
    /// </summary>
    public static Draft NewDraft(RecipientGroup g, IReadOnlyList<Account> accounts)
    {
        var account = accounts.FirstOrDefault(a => a.Id == g.AccountId && a.Enabled) ?? accounts.FirstOrDefault(a => a.Enabled) ?? accounts.FirstOrDefault();
        var sameAccount = account != null && account.Id == g.AccountId;
        return new Draft
        {
            AccountId = account?.Id ?? "", Mode = ComposeMode.New,
            SenderAddress = sameAccount ? g.SenderAddress : "",
            To = g.To, Cc = g.Cc, Bcc = g.Bcc, Subject = "",
        };
    }

    /// <summary>Design RG4: who was added, removed or moved between To / Cc / Bcc, compared with the group.</summary>
    public static GroupChanges Compare(RecipientGroup g, string to, string cc, string bcc)
    {
        static Dictionary<string, (string Field, string Display)> Map(string to, string cc, string bcc)
        {
            var map = new Dictionary<string, (string, string)>();
            foreach (var (field, line) in new[] { ("To", to), ("Cc", cc), ("Bcc", bcc) })
                foreach (var m in People(line))
                    if (Norm(m.Address).Length > 0) map.TryAdd(Norm(m.Address), (field, m.Address));
            return map;
        }
        var before = Map(g.To, g.Cc, g.Bcc);
        var after = Map(to, cc, bcc);
        var changes = new GroupChanges();
        foreach (var (address, now) in after)
        {
            if (!before.TryGetValue(address, out var was)) changes.Added.Add(new GroupChange(address, now.Display, now.Field, ""));
            else if (was.Field != now.Field) changes.Moved.Add(new GroupChange(address, now.Display, now.Field, was.Field));
        }
        foreach (var (address, was) in before)
            if (!after.ContainsKey(address)) changes.Removed.Add(new GroupChange(address, was.Display, "", was.Field));
        return changes;
    }

    /// <summary>RG4 "Update": the group takes the email's recipients.</summary>
    public static void Update(RecipientGroup g, string to, string cc, string bcc)
    {
        g.To = Clean(to);
        g.Cc = Clean(cc);
        g.Bcc = Clean(bcc);
    }

    /// <summary>
    /// Saves these people as a pinned group called <paramref name="name"/>. A recent group with the same people becomes
    /// the pinned one (no twin); a pinned group already holding them is renamed.
    /// </summary>
    public static RecipientGroup SaveAs(RecipientGroupSettings s, string name, RecipientGroup people, DateTimeOffset now)
    {
        name = (name ?? "").Trim();
        if (name.Length == 0) throw new ArgumentException("Give the group a name.");
        var key = Key(people);
        var g = s.Groups.Where(x => Key(x) == key).OrderByDescending(x => x.Pinned).FirstOrDefault();
        if (g == null)
        {
            g = people.Clone();
            g.Id = Guid.NewGuid().ToString("N");
            g.To = Clean(g.To);
            g.Cc = Clean(g.Cc);
            g.Bcc = Clean(g.Bcc);
            s.Groups.Add(g);
        }
        g.Name = name;
        g.Pinned = true;
        if (g.LastUsed == default) g.LastUsed = now;
        s.Groups.RemoveAll(x => x != g && !x.Pinned && Key(x) == key);
        s.Trim();
        return g;
    }

    /// <summary>
    /// The groups that already hold exactly these people, as copies — taken before <see cref="SaveAs"/>, which renames a
    /// pinned one or pins a recent one instead of making a twin, so that <see cref="UndoSave"/> can put them back.
    /// </summary>
    public static List<RecipientGroup> Twins(RecipientGroupSettings s, RecipientGroup people)
    {
        var key = Key(people);
        return s.Groups.Where(g => Key(g) == key).Select(g => g.Clone()).ToList();
    }

    /// <summary>
    /// Undo of a save: the saved group goes, and the groups that were there before (<see cref="Twins"/>) come back as
    /// they were — name, pin, account and options. With none before, the save made a new group and Undo just removes it.
    /// </summary>
    public static void UndoSave(RecipientGroupSettings s, string savedId, IReadOnlyList<RecipientGroup> before)
    {
        s.Groups.RemoveAll(g => g.Id == savedId || before.Any(b => b.Id == g.Id));
        s.Groups.AddRange(before.Select(b => b.Clone()));
    }

    /// <summary>A name not yet used by a pinned group: "Q3 board", "Q3 board (2)"…</summary>
    public static string FreeName(RecipientGroupSettings s, string wanted, string? exceptId = null)
    {
        wanted = string.IsNullOrWhiteSpace(wanted) ? "Group" : wanted.Trim();
        bool Taken(string n) => s.Groups.Any(g => g.Pinned && g.Id != exceptId && string.Equals(g.Name, n, StringComparison.CurrentCultureIgnoreCase));
        if (!Taken(wanted)) return wanted;
        for (var i = 2; ; i++) if (!Taken($"{wanted} ({i})")) return $"{wanted} ({i})";
    }

    /// <summary>The first problem with a group being saved from the edit dialog, or "" when it is fine.</summary>
    public static string Problem(RecipientGroupSettings s, string name, string to, string cc, string bcc, string? exceptId = null)
    {
        if (string.IsNullOrWhiteSpace(name)) return "Give the group a name.";
        if (s.Groups.Any(g => g.Pinned && g.Id != exceptId && string.Equals(g.Name, name.Trim(), StringComparison.CurrentCultureIgnoreCase)))
            return "Another group already has this name.";
        var bad = Composer.InvalidAddresses(to).Concat(Composer.InvalidAddresses(cc)).Concat(Composer.InvalidAddresses(bcc)).ToList();
        if (bad.Count > 0) return "Not an email address: " + bad[0];
        return Count(to, cc, bcc) == 0 ? "Add at least one person." : "";
    }

    /// <summary>
    /// <see cref="Problem"/> for "Save recipients as group…": only the pinned group that already holds exactly these
    /// people may keep its name (SaveAs renames that one); any other pinned group's name is taken.
    /// </summary>
    public static string SaveProblem(RecipientGroupSettings s, string name, string to, string cc, string bcc)
    {
        var key = Key(to, cc, bcc);
        return Problem(s, name, to, cc, bcc, s.Groups.FirstOrDefault(g => g.Pinned && Key(g) == key)?.Id);
    }

    /// <summary><see cref="Problem"/> for editing a pinned group: its people must not become those of another pinned group.</summary>
    public static string EditProblem(RecipientGroupSettings s, RecipientGroup group, string name, string to, string cc, string bcc)
    {
        var problem = Problem(s, name, to, cc, bcc, group.Id);
        if (problem.Length > 0) return problem;
        var key = Key(to, cc, bcc);
        return s.Groups.FirstOrDefault(g => g.Pinned && g.Id != group.Id && Key(g) == key) is { } twin ? $"The group “{twin.Name}” already has these people." : "";
    }

    public static void Unpin(RecipientGroupSettings s, RecipientGroup g)
    {
        g.Pinned = false;
        g.Name = "";
        s.Trim();
    }

    public static bool Delete(RecipientGroupSettings s, string id) => s.Groups.RemoveAll(g => g.Id == id) > 0;

    /// <summary>RG4's title: for a pinned group it names it; for a recent one it offers a new group.</summary>
    public static string ChangeQuestion(RecipientGroup g) =>
        g.Pinned ? $"Save the changed recipients to “{g.Name}”?" : "You changed the recipients. Save them as a group?";

    public static string UpdateButton(RecipientGroup g) => $"Update “{g.Name}”";
}
