using Magpie.Core.Mail;
using Magpie.Core.Settings;
using Magpie.Mac.Services;

namespace Magpie.Mac.ViewModels;

/// <summary>
/// Designs RG8 and SE1–SE2 on the Mac: Settings → Groups &amp; saving. Saved as soon as it changes, as the other Mac
/// settings are.
/// </summary>
public sealed partial class SettingsViewModel
{
    private static RecipientGroupSettings Groups => E.Config.RecipientGroups ??= new RecipientGroupSettings();
    private static SaveEmailSettings Saving => E.Config.SaveEmails ??= new SaveEmailSettings();

    /// <summary>Design RG1: the people of sent emails are kept as recent groups.</summary>
    public bool KeepRecentGroups
    {
        get => Groups.KeepRecent;
        set { if (Groups.KeepRecent == value) return; Groups.KeepRecent = value; E.Settings.Save(); OnPropertyChanged(); }
    }

    public List<string> RememberWhoNames { get; } = new() { RecipientGroups.RememberTwoWords, RecipientGroups.RememberOneWords };

    /// <summary>0 = emails to two or more people (the default), 1 = every email, also to one person (design RG8).</summary>
    public int RememberWhoIndex
    {
        get => Groups.RememberSingle ? 1 : 0;
        set { if (value < 0 || Groups.RememberSingle == (value == 1)) return; Groups.RememberSingle = value == 1; E.Settings.Save(); OnPropertyChanged(); }
    }

    public List<string> SaveFormatNames { get; } = MacSaveEmail.Formats.Select(f => EmailSaver.Formats.First(x => x.Format == f).Label).ToList();

    /// <summary>The type Save Email As… starts with: an email file or text.</summary>
    public int SaveFormatIndex
    {
        get => Math.Max(0, Array.IndexOf(MacSaveEmail.Formats, MacSaveEmail.Format));
        set
        {
            if (value < 0 || value >= MacSaveEmail.Formats.Length || MacSaveEmail.Formats[value] == MacSaveEmail.Format) return;
            Saving.Format = MacSaveEmail.Formats[value];
            E.Settings.Save();
            OnPropertyChanged();
            OnPropertyChanged(nameof(SaveExample));
        }
    }

    public List<string> SaveNamingNames { get; } = EmailSaver.Namings.Select(n => n.Label).ToList();

    public int SaveNamingIndex
    {
        get => (int)Saving.Naming;
        set
        {
            if (value < 0 || value >= EmailSaver.Namings.Length || (int)Saving.Naming == value) return;
            Saving.Naming = (SaveNaming)value;
            E.Settings.Save();
            OnPropertyChanged();
            OnPropertyChanged(nameof(SaveExample));
        }
    }

    /// <summary>With text: the attachments go in a folder beside the file.</summary>
    public bool SaveAttachmentsBeside
    {
        get => Saving.AttachmentsBeside;
        set { if (Saving.AttachmentsBeside == value) return; Saving.AttachmentsBeside = value; E.Settings.Save(); OnPropertyChanged(); }
    }

    public string SaveExample => "Example: " + EmailSaver.FileName(new Magpie.Core.Models.MessageRow
    {
        FromName = "Rahul Mehta", FromAddress = "rahul@example.com", Subject = "Q3 report pack", Date = new DateTimeOffset(DateTime.Today.AddHours(14).AddMinutes(32)),
    }, Saving.Naming, MacSaveEmail.Format);
}
