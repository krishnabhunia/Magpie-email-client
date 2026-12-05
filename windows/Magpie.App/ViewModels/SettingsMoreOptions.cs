using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Magpie.App.Services;
using Magpie.Core.Settings;

namespace Magpie.App.ViewModels;

/// <summary>Designs DR1 and SE1 (OP2): how lists are reordered, and the settings of saving emails.</summary>
public partial class SettingsViewModel
{
    // ── DR1: drag to reorder ──

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowReorderArrows))]
    private ReorderStyle _reorderStyle = ReorderStyle.Grip;

    /// <summary>The ↑ ↓ buttons of the ordered lists; hidden only when the whole row is the handle.</summary>
    public bool ShowReorderArrows => Reorder.ShowsArrows(ReorderStyle);

    // The lists of this window follow the choice at once, before Save.
    partial void OnReorderStyleChanged(ReorderStyle value) => DragReorder.Style = value;

    [RelayCommand]
    private void SetReorderStyle(string? style)
    {
        if (Enum.TryParse<ReorderStyle>(style, out var s)) ReorderStyle = s;
    }

    partial void LoadMoreOptions(AppSettings c)
    {
        _reorderStyle = c.Reorder;
        DragReorder.Style = c.Reorder;
        LoadSaveEmails(c);
    }

    partial void SaveMoreOptions(AppSettings c)
    {
        c.Reorder = ReorderStyle;
        SaveEmailsTo(c);
    }

    partial void LoadSaveEmails(AppSettings c);
    partial void SaveEmailsTo(AppSettings c);
}
