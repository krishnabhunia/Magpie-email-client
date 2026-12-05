using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Magpie.Core.Mail;
using Magpie.Core.Settings;
using Microsoft.Win32;

namespace Magpie.App.ViewModels;

/// <summary>One favourite place of Save ▾ (design SE1 C): a name and a folder.</summary>
public partial class EditableSavePlace : ObservableObject
{
    [ObservableProperty] private string _name = "";
    [ObservableProperty] private string _path = "";
}

/// <summary>Designs SE1–SE2 (OP2): Settings → General → Saving emails.</summary>
public partial class SettingsViewModel
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SaveFolderShown))]
    private string _saveFolder = "";
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SaveAttachmentsBesideUsed), nameof(SaveExample))]
    private SaveFormat _saveFormat = SaveFormat.Eml;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SaveExample))]
    private SaveNaming _saveNaming = SaveNaming.DateSenderSubject;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SaveExample))]
    private SaveSubFolders _saveSubFolders = SaveSubFolders.None;
    [ObservableProperty] private bool _saveAttachmentsBeside = true;
    [ObservableProperty] private bool _saveShowOpenFolder = true;
    [ObservableProperty] private SaveButtonMode _saveButton = SaveButtonMode.SaveMenu;
    [ObservableProperty] private bool _saveDragOut = true;

    public ObservableCollection<EditableSavePlace> SavePlaces { get; } = new();

    public List<Choice<SaveFormat>> SaveFormatChoices { get; } = EmailSaver.Formats.Select(f => new Choice<SaveFormat>(f.Format, f.Label)).ToList();
    public List<Choice<SaveNaming>> SaveNamingChoices { get; } = EmailSaver.Namings.Select(n => new Choice<SaveNaming>(n.Naming, n.Label)).ToList();
    public List<Choice<SaveSubFolders>> SaveSubFolderChoices { get; } = EmailSaver.SubFolderChoices.Select(n => new Choice<SaveSubFolders>(n.Sub, n.Label)).ToList();
    public List<Choice<SaveButtonMode>> SaveButtonChoices { get; } = EmailSaver.ButtonChoices.Select(n => new Choice<SaveButtonMode>(n.Mode, n.Label)).ToList();

    /// <summary>The folder in use: the chosen one, or Documents\Magpie emails until one is chosen.</summary>
    public string SaveFolderShown => string.IsNullOrWhiteSpace(SaveFolder) ? EmailSaver.DefaultFolder() : SaveFolder;
    /// <summary>An .eml file carries its attachments inside, so the switch only matters for the other types.</summary>
    public bool SaveAttachmentsBesideUsed => SaveFormat != SaveFormat.Eml;
    public bool CanAddSavePlace => SavePlaces.Count < SaveEmailSettings.MaxPlaces;
    public string SavePlacesHint => $"Up to {SaveEmailSettings.MaxPlaces} places. They are listed under Save ▾ and in the right-click menu.";

    /// <summary>What a saved file is called with the choices on screen.</summary>
    public string SaveExample
    {
        get
        {
            var row = new Magpie.Core.Models.MessageRow
            {
                FromName = "Rahul Mehta", FromAddress = "rahul@example.com", Subject = "Q3 report pack",
                Date = new DateTimeOffset(DateTime.Today.AddHours(14).AddMinutes(32)),
            };
            var folder = EmailSaver.FolderFor("", SaveSubFolders, row, "you@example.com");
            return "Example: " + (folder.Length > 0 ? folder + "\\" : "") + EmailSaver.FileName(row, SaveNaming, SaveFormat);
        }
    }

    private static string? PickFolder(string title, string start)
    {
        var dlg = new OpenFolderDialog { Title = title };
        if (Directory.Exists(start)) dlg.InitialDirectory = start;
        return dlg.ShowDialog() == true ? dlg.FolderName : null;
    }

    [RelayCommand]
    private void ChooseSaveFolder()
    {
        if (PickFolder("Folder for saved emails", SaveFolderShown) is { } folder) SaveFolder = folder;
    }

    [RelayCommand] private void ResetSaveFolder() => SaveFolder = "";

    [RelayCommand]
    private void AddSavePlace()
    {
        if (!CanAddSavePlace || PickFolder("A place to save emails to", SaveFolderShown) is not { } folder) return;
        if (SavePlaces.Any(p => string.Equals(p.Path, folder, StringComparison.OrdinalIgnoreCase))) return;
        SavePlaces.Add(new EditableSavePlace { Name = EmailSaver.PlaceName(folder), Path = folder });
        OnPropertyChanged(nameof(CanAddSavePlace));
    }

    [RelayCommand]
    private void ChangeSavePlace(EditableSavePlace? place)
    {
        if (place != null && PickFolder("A place to save emails to", place.Path) is { } folder) place.Path = folder;
    }

    [RelayCommand]
    private void RemoveSavePlace(EditableSavePlace? place)
    {
        if (place == null) return;
        SavePlaces.Remove(place);
        OnPropertyChanged(nameof(CanAddSavePlace));
    }

    [RelayCommand]
    private void MoveSavePlaceUp(EditableSavePlace? place)
    {
        var i = place == null ? -1 : SavePlaces.IndexOf(place);
        if (i > 0) SavePlaces.Move(i, i - 1);
    }

    [RelayCommand]
    private void MoveSavePlaceDown(EditableSavePlace? place)
    {
        var i = place == null ? -1 : SavePlaces.IndexOf(place);
        if (i >= 0 && i < SavePlaces.Count - 1) SavePlaces.Move(i, i + 1);
    }

    partial void LoadSaveEmails(AppSettings c)
    {
        var s = c.SaveEmails ?? new();
        _saveFolder = s.Folder;
        _saveFormat = s.Format;
        _saveNaming = s.Naming;
        _saveSubFolders = s.SubFolders;
        _saveAttachmentsBeside = s.AttachmentsBeside;
        _saveShowOpenFolder = s.ShowOpenFolder;
        _saveButton = s.Button;
        _saveDragOut = s.DragOut;
        SavePlaces.Clear();
        foreach (var p in s.Places) SavePlaces.Add(new EditableSavePlace { Name = p.Name, Path = p.Path });
    }

    partial void SaveEmailsTo(AppSettings c)
    {
        var s = c.SaveEmails ??= new();
        s.Folder = (SaveFolder ?? "").Trim();
        s.Format = SaveFormat;
        s.Naming = SaveNaming;
        s.SubFolders = SaveSubFolders;
        s.AttachmentsBeside = SaveAttachmentsBeside;
        s.ShowOpenFolder = SaveShowOpenFolder;
        s.Button = SaveButton;
        s.DragOut = SaveDragOut;
        s.Places = SavePlaces.Where(p => !string.IsNullOrWhiteSpace(p.Path)).Select(p => new SavePlace { Name = (p.Name ?? "").Trim(), Path = p.Path.Trim() }).ToList();
        s.Normalise();
    }
}
