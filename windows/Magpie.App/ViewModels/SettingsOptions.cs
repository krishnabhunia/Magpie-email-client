using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Magpie.Core.Mail;
using Magpie.Core.Settings;

namespace Magpie.App.ViewModels;

/// <summary>
/// Designs OP1 / OP2: where a design had several options, the recommended one is the default and the others are
/// settings — the icon of saved groups, groups of one person, tick boxes on the Contacts page (RG6–RG8).
/// </summary>
public partial class SettingsViewModel
{
    /// <summary>"pin" (default), "bookmark" or "arrow" (design RG6).</summary>
    [ObservableProperty] private string _groupIcon = "pin";
    [ObservableProperty] private bool _groupIconsEverywhere = true;
    /// <summary>"two" (default) or "one": which emails are remembered as recent groups (design RG8).</summary>
    [ObservableProperty] private string _rememberWho = "two";
    [ObservableProperty] private bool _contactTickBoxes;

    [RelayCommand] private void SetGroupIcon(string? id) { if (!string.IsNullOrEmpty(id)) GroupIcon = id; }
    [RelayCommand] private void SetRememberWho(string? id) { if (!string.IsNullOrEmpty(id)) RememberWho = id; }

    public string RememberTwoText => RecipientGroups.RememberTwoWords;
    public string RememberOneText => RecipientGroups.RememberOneWords;

    private void LoadOptions(AppSettings c)
    {
        var g = c.RecipientGroups ?? new();
        _groupIcon = g.Icon;
        _groupIconsEverywhere = g.IconsEverywhere;
        _rememberWho = g.RememberSingle ? "one" : "two";
        _contactTickBoxes = g.ContactTickBoxes;
        LoadMoreOptions(c);
    }

    /// <summary>The group switches into <paramref name="g"/> (the real settings on Save, a blank copy for the change check).</summary>
    private RecipientGroupSettings GroupOptionsTo(RecipientGroupSettings g)
    {
        g.KeepRecent = KeepRecentGroups;
        g.RememberSingle = RememberWho == "one";
        g.Icon = GroupIcon;
        g.IconsEverywhere = GroupIconsEverywhere;
        g.ContactTickBoxes = ContactTickBoxes;
        return g;
    }

    // Filled in by the reorder and saving designs (DR1, SE1).
    partial void LoadMoreOptions(AppSettings c);
    partial void SaveMoreOptions(AppSettings c);
    private void SaveOptions(AppSettings c) => SaveMoreOptions(c);
    private void SnapshotOptions(AppSettings c)
    {
        SaveMoreOptions(c);
        // Where Save as… opened last changes as emails are saved: never a settings change.
        if (c.SaveEmails != null) c.SaveEmails.LastFolder = "";
    }
}
