using System.Text.Json;
using System.Text.RegularExpressions;
using System.Web;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using Magpie.App.Services;
using Magpie.App.ViewModels;
using Magpie.Core;
using Magpie.Core.Mail;
using Magpie.Core.Models;
using Microsoft.Web.WebView2.Core;

namespace Magpie.App.Views;

public partial class ComposeWindow : Window
{
    private readonly ComposeViewModel _vm;
    private bool _editorReady;
    private bool _plain;
    private bool _forceClose;
    private TextBox? _suggestTarget;
    private bool _mentionSuggesting;
    private int _plainMentionIndex = -1;
    private string _plainMentionToken = "";
    private readonly bool _preserveDraftFormatting;
    private readonly Action _settingsChanged;
    private string _plainProtectedTail = "";
    // Only this live fallback window knows the exact tail captured before rich sections were flattened.
    private bool _plainBodySectionsKnown;

    // ───────────────────────── opening ─────────────────────────

    public static async void Open(ComposeMode mode, MessageRow? original, string? prefill = null)
    {
        if (AppServices.Updates?.IsProfileFrozen == true) return;
        var e = AppServices.Engine;
        if (e.Accounts.Count == 0) { AddAccountWindow.ShowAdd(Application.Current.MainWindow); return; }
        try
        {
            Draft d;
            if (original == null || mode == ComposeMode.New)
                d = new Draft { AccountId = e.Accounts.First(a => a.Enabled).Id, Mode = ComposeMode.New };
            else
            {
                var account = e.AccountById(original.AccountId) ?? e.Accounts[0];
                var (body, mime) = await e.LoadAsync(original, mode == ComposeMode.Forward, CancellationToken.None);
                d = Composer.Prepare(mode, account, original, body, e.MyAddresses, mime);
            }
            StartFresh(d);
            Show(d, prefill);
        }
        catch (Exception ex)
        {
            Log.Error("open compose", ex);
            Ui.Error("New message", Connector.Friendly(ex));
        }
    }

    public static void OpenDraft(Draft d) => Show(d, null);

    /// <summary>
    /// Design RG3: a new email to a recipient group — the same To / Cc / Bcc and From, subject and text empty, the
    /// account's signature kept, the cursor in Subject.
    /// </summary>
    public static void OpenForGroup(Magpie.Core.Settings.RecipientGroup group)
    {
        if (AppServices.Updates?.IsProfileFrozen == true) return;
        var e = AppServices.Engine;
        if (e.Accounts.Count == 0) { AddAccountWindow.ShowAdd(Application.Current.MainWindow); return; }
        try
        {
            var d = RecipientGroups.NewDraft(group, e.Accounts);
            d.Html = "<p><br></p>" + Composer.SignatureHtml(e.AccountById(d.AccountId), reply: false);
            StartFresh(d);
            var w = new ComposeWindow(d, null);
            w._vm.SetGroup(group);
            w.Show();
            w.Activate();
        }
        catch (Exception ex)
        {
            Log.Error("open compose for a group", ex);
            Ui.Error("New message", Connector.Friendly(ex));
        }
    }

    /// <summary>Open a draft assistant without generating or sending anything.</summary>
    public static void OpenAiDraft()
    {
        if (AppServices.Updates?.IsProfileFrozen == true) return;
        var account = AppServices.Engine.Accounts.FirstOrDefault(a => a.Enabled);
        if (account == null) return;
        var fresh = new Draft { AccountId = account.Id, Mode = ComposeMode.New };
        StartFresh(fresh);
        var window = new ComposeWindow(fresh, null);
        if (!window._vm.ShowDraftAi) { window._vm.Detach(); return; }
        window._vm.AiPanelOpen = true;
        window.Show();
        window.Activate();
    }

    /// <summary>Design HM1 (A6): a new email carrying only this one file of <paramref name="original"/>.</summary>
    public static async void OpenForwardOnly(MessageRow original, int attachmentIndex)
    {
        var e = AppServices.Engine;
        try
        {
            var account = e.AccountById(original.AccountId) ?? e.Accounts[0];
            var (body, mime) = await e.LoadAsync(original, true, CancellationToken.None);
            if (mime == null || MimeText.PartAt(mime, MimeText.ResolveIndex(mime, attachmentIndex)) is not { } part) return;
            var d = Composer.Prepare(ComposeMode.Forward, account, original, body, e.MyAddresses, mime);
            d.CarriedParts = new List<MimeKit.MimeEntity> { part };
            d.Html = "<p><br></p>" + Composer.SignatureHtml(account, reply: false);
            StartFresh(d);
            Show(d, null);
        }
        catch (Exception ex)
        {
            Log.Error("forward file", ex);
            Ui.Error("Forward", Connector.Friendly(ex));
        }
    }

    /// <summary>Brings forward the window already editing this local draft. False when none is open.</summary>
    public static bool ActivateLocal(long localDraftId)
    {
        foreach (var w in Application.Current.Windows.OfType<ComposeWindow>())
        {
            if (w._vm.LocalDraftId != localDraftId) continue;
            if (w.WindowState == WindowState.Minimized) w.WindowState = WindowState.Normal;
            w.Activate();
            return true;
        }
        return false;
    }

    /// <summary>mailto:a@b.com?subject=..&amp;body=..&amp;cc=..</summary>
    public static void OpenMailto(string mailto, string? accountId = null)
    {
        var e = AppServices.Engine;
        if (e.Accounts.Count == 0) return;
        var rest = mailto.Substring("mailto:".Length);
        var q = rest.IndexOf('?');
        var to = Uri.UnescapeDataString(q >= 0 ? rest[..q] : rest);
        var query = HttpUtility.ParseQueryString(q >= 0 ? rest[(q + 1)..] : "");
        var d = new Draft
        {
            AccountId = accountId ?? e.Accounts[0].Id,
            To = string.Join(", ", new[] { to, query["to"] }.Where(s => !string.IsNullOrWhiteSpace(s))),
            Cc = query["cc"] ?? "",
            Bcc = query["bcc"] ?? "",
            Subject = query["subject"] ?? "",
        };
        var body = query["body"];
        d.Html = (string.IsNullOrEmpty(body) ? "<p><br></p>" : ComposeViewModel.TextToParagraphs(body))
                 + Composer.SignatureHtml(e.AccountById(d.AccountId), reply: false);
        StartFresh(d);
        Show(d, null);
    }

    /// <summary>
    /// Design SM4: "Send with Magpie" from File Explorer — a new message from <paramref name="account"/> that opens at
    /// once with the files attached as they are; each archive shows a card while it is built, then is attached.
    /// </summary>
    public static void OpenForSendWith(Account account, Magpie.Core.SendWith.SendPlan plan, Magpie.Core.SendWith.ArchiveTools tools)
    {
        if (AppServices.Updates?.IsProfileFrozen == true) return;
        var d = new Draft { AccountId = account.Id, Mode = ComposeMode.New };
        d.Html = "<p><br></p>" + Composer.SignatureHtml(account, reply: false);
        StartFresh(d);
        var w = new ComposeWindow(d, null);
        w.Show();
        w.Activate();
        if (plan.SeparateFiles.Count > 0) w._vm.AddAttachments(plan.SeparateFiles);
        foreach (var a in plan.Archives) w._vm.BuildArchive(a, tools);
    }

    /// <summary>Design SM3: part <paramref name="index"/> of <paramref name="count"/> of a split archive, to the same people.</summary>
    public static void OpenPart(Account account, string senderAddress, string to, string cc, string bcc, string baseSubject,
        int index, int count, string part, IReadOnlyList<string> laterParts)
    {
        var d = new Draft
        {
            AccountId = account.Id, Mode = ComposeMode.New, SenderAddress = senderAddress, To = to, Cc = cc, Bcc = bcc,
            Subject = Magpie.Core.SendWith.SendWithText.PartSubject(baseSubject, index, count),
        };
        var file = System.IO.Path.GetFileName(part);
        d.Html = ComposeViewModel.TextToParagraphs($"Part {index} of {count}: {file}.\nSave all the parts in one folder, then open the .001 file with 7-Zip or WinRAR to join them.")
                 + Composer.SignatureHtml(account, reply: false);
        StartFresh(d);
        var w = new ComposeWindow(d, null);
        w._vm.SetPart(index, count, baseSubject, laterParts);
        w.Show();
        w.Activate();
        w._vm.AddAttachments(new[] { part });
    }

    /// <summary>Temporary archives held by open compose windows (Settings → Clean now leaves them alone).</summary>
    public static IReadOnlyList<string> OpenTemporaryPaths() =>
        Application.Current.Windows.OfType<ComposeWindow>().SelectMany(w => w._vm.TemporaryPaths).ToList();

    /// <summary>Design CW1: a message started now (not a reopened draft) gets the account's "Replies go to" and,
    /// when Settings → General → Writing emails says so, a read-receipt request.</summary>
    private static void StartFresh(Draft d)
    {
        var e = AppServices.Engine;
        Magpie.Core.Settings.ComposeDefaults.ApplyToNew(d, e.AccountById(d.AccountId), e.Config.Compose);
    }

    private static void Show(Draft d, string? prefill)
    {
        if (AppServices.Updates?.IsProfileFrozen == true) return;
        var w = new ComposeWindow(d, prefill);
        w.Show();
        w.Activate();
    }

    // ───────────────────────── window ─────────────────────────

    public ComposeWindow(Draft draft, string? prefill)
    {
        InitializeComponent();
        _vm = new ComposeViewModel(draft, prefill);
        DataContext = _vm;
        InitializeComposeToolbar();
        _vm.GetHtml = GetHtmlAsync;
        _vm.GetNewText = GetNewTextAsync;
        _vm.GetWritingText = GetWritingTextAsync;
        _vm.ChooseReplyInsertion = () => Task.FromResult(ReplyInsertionDialog.Ask(this));
        _vm.FocusAnswerBox = () => Dispatcher.BeginInvoke(new Action(ReplyAi.FocusAnswer), System.Windows.Threading.DispatcherPriority.Input);
        _vm.EditorCommand = EditorCommandAsync;
        _vm.RestoreRevisionEditor = RestoreRevisionEditorAsync;
        InitializeClipboardPaste();
        _preserveDraftFormatting = draft.Mode == ComposeMode.EditDraft;
        _settingsChanged = () => Ui.Post(() => { ApplyComposeToolbarLayout(); _ = ApplyEditorTypographyAsync(); });
        AppServices.Engine.Settings.Changed += _settingsChanged;
        _vm.CloseRequested += () => { _forceClose = true; Close(); };
        StateChanged += (_, _) => MaxRestoreButton.Content = WindowState == WindowState.Maximized ? "" : "";
        Loaded += async (_, _) => await InitEditorAsync();
        Loaded += (_, _) => RefreshAllRecipientChips();
        Closing += OnClosing;
        Closed += (_, _) => { SaveComposePlacement(); _vm.Detach(); ThemeManager.Changed -= OnThemeChanged; AppServices.Engine.Settings.Changed -= _settingsChanged; };
        Editor.DefaultBackgroundColor = ThemeManager.WebBackground;
        ThemeManager.Changed += OnThemeChanged;
        _vm.PropertyChanged += (_, a) =>
        {
            if (a.PropertyName == nameof(ComposeViewModel.AiPanelOpen)) OnAiPanelVisibilityChanged();
            if (!_editorReady && a.PropertyName is nameof(ComposeViewModel.To) or nameof(ComposeViewModel.Cc)
                    or nameof(ComposeViewModel.Bcc) or nameof(ComposeViewModel.Subject))
                _typedBeforeReady = true;
        };
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.A && Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift) && _vm.ShowAiRail)
            { e.Handled = true; _vm.ToggleAiPanelCommand.Execute(null); }
            else if (e.Key == Key.Enter && (Keyboard.Modifiers & ModifierKeys.Control) != 0 && ReplyAi.HasKeyboardFocus)
            {
                // AW1: Ctrl+Enter in the AI draft panel rewrites the draft; it never sends the email from there.
                e.Handled = true;
                if (_vm.GenerateReplyDraftCommand.CanExecute(null)) _ = _vm.GenerateReplyDraftCommand.ExecuteAsync(null);
            }
            else if (e.Key == Key.Enter && (Keyboard.Modifiers & ModifierKeys.Control) != 0) { e.Handled = true; _ = _vm.SendAsync(null, null); }
            else if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control) { e.Handled = true; ShowFindReplace(false); }
            else if (e.Key == Key.H && Keyboard.Modifiers == ModifierKeys.Control) { e.Handled = true; ShowFindReplace(true); }
            else if (e.Key == Key.Oem2 && Keyboard.Modifiers == ModifierKeys.Control) { e.Handled = true; ShowComposeShortcuts(); }
            else if (e.Key == Key.Escape && FormattingItems.IsOverflowOpen) { e.Handled = true; FormattingItems.IsOverflowOpen = false; }
            else if (e.Key == Key.Escape && FindReplacePanel.Visibility == Visibility.Visible) { e.Handled = true; HideFindReplace(); }
            else if (e.Key == Key.Escape && !SuggestPopup.IsOpen) { e.Handled = true; Close(); }
        };
        RestoreComposePlacement();
    }

    private void RestoreComposePlacement()
    {
        var placement = AppServices.Engine.Config.ComposeWindow;
        Width = placement.Width;
        Height = placement.Height;
        if (placement.HasSavedPlacement && placement.Left > SystemParameters.VirtualScreenLeft - 50
            && placement.Top > SystemParameters.VirtualScreenTop - 50
            && placement.Left < SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - 100
            && placement.Top < SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - 100)
        {
            Left = placement.Left;
            Top = placement.Top;
            WindowStartupLocation = WindowStartupLocation.Manual;
        }
        else if (Application.Current.MainWindow is { IsVisible: true } main)
        {
            Left = main.Left + 80;
            Top = main.Top + 60;
            WindowStartupLocation = WindowStartupLocation.Manual;
        }
        else WindowStartupLocation = WindowStartupLocation.CenterScreen;
        if (placement.Maximized) WindowState = WindowState.Maximized;
    }

    private void SaveComposePlacement()
    {
        try
        {
            var placement = AppServices.Engine.Config.ComposeWindow;
            var bounds = WindowState == WindowState.Normal ? new Rect(Left, Top, Width, Height) : RestoreBounds;
            if (bounds.Width < MinWidth || bounds.Height < MinHeight) return;
            placement.Left = bounds.Left;
            placement.Top = bounds.Top;
            placement.Width = bounds.Width;
            placement.Height = bounds.Height;
            placement.Maximized = WindowState == WindowState.Maximized;
            placement.HasSavedPlacement = true;
            AppServices.Engine.Settings.Save(notify: false);
        }
        catch (Exception ex) { Log.Warn("save compose placement: " + ex.Message); }
    }

    private async Task InitEditorAsync()
    {
        try
        {
            if (!await WebHost.InitAsync(Editor, scripts: true)) { UsePlainEditor(); return; }
            // Files dropped on the message become attachments: the page hands their paths over with
            // postMessageWithAdditionalObjects ("dropFiles"); anything else dropped there is ignored by the page.
            Editor.AllowExternalDrop = true;
            var core = Editor.CoreWebView2;
            core.NavigationStarting += (_, e) => { if (!WebHost.IsOwnPage(e.Uri)) e.Cancel = true; };
            core.NewWindowRequested += (_, e) => e.Handled = true;
            core.WebMessageReceived += OnEditorMessage;
            core.Navigate(WebHost.Publish(EditorPage.Html, "editor"));
        }
        catch (Exception ex)
        {
            Log.Error("editor init", ex);
            UsePlainEditor();
        }
    }

    /// <summary>Dark theme (design B1): the editor page follows; what is sent carries no theme colours.</summary>
    private void OnThemeChanged()
    {
        Editor.DefaultBackgroundColor = ThemeManager.WebBackground;
        if (_plain || !_editorReady || Editor.CoreWebView2 == null) return;
        _ = Editor.CoreWebView2.ExecuteScriptAsync($"setDark({(ThemeManager.IsDark ? "true" : "false")})");
    }

    private void UsePlainEditor()
    {
        _plainBodySectionsKnown = !_vm.BodySectionsLost;
        _vm.SupportsRichDraftRestore = false;
        _plain = true;
        Editor.Visibility = Visibility.Collapsed;
        PlainEditor.Visibility = Visibility.Visible;
        PlainEditor.Text = _vm.IsPlainText ? MimeText.EditorHtmlToPlainText(_vm.InitialHtml) : MimeText.HtmlToText(_vm.InitialHtml);
        SpellCheck.SetIsEnabled(PlainEditor, _spellcheckEnabled);
        _plainProtectedTail = ComposeBodySafety.CapturePlainProtectedTail(_vm.InitialHtml);
        PlainEditor.TextChanged += (_, _) => _vm.MarkEdited();
        PlainEditor.TextChanged += (_, _) => InspectPlainMention();
        PlainEditor.PreviewKeyDown += (_, e) =>
        {
            if (!_mentionSuggesting || !SuggestPopup.IsOpen) return;
            if (e.Key is not (Key.Up or Key.Down or Key.Enter or Key.Tab or Key.Escape)) return;
            e.Handled = true;
            HandleMentionKey(e.Key.ToString());
        };
        PlainEditor.SelectionChanged += (_, _) => _vm.SelectedText = PlainEditor.SelectedText;
        _editorReady = true;
        UpdatePlainTextControls();
        _ = ApplyEditorTypographyAsync();
        _ = _vm.CaptureDraftRevisionAsync();
        _ = _vm.ReplyEditorReadyAsync();
    }

    private async void OnEditorMessage(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        try
        {
            using var doc = JsonDocument.Parse(e.TryGetWebMessageAsString());
            var root = doc.RootElement;
            switch (root.GetProperty("t").GetString())
            {
                case "dropFiles":
                    var dropped = e.AdditionalObjects?.OfType<CoreWebView2File>().Select(f => f.Path).ToList() ?? [];
                    if (dropped.Count > 0) AttachDroppedFiles(dropped);
                    break;
                case "ready":
                    await Editor.CoreWebView2.ExecuteScriptAsync("setNativeAttachmentPaste(true)");
                    await Editor.CoreWebView2.ExecuteScriptAsync("setQuoteFoldingSupported(true)");
                    await Editor.CoreWebView2.ExecuteScriptAsync($"setDark({(ThemeManager.IsDark ? "true" : "false")})");
                    // Plain draft p-per-line storage must not acquire the browser's rich paragraph spacing.
                    var initialEditorHtml = _vm.IsPlainText
                        ? MimeText.PlainTextToEditorHtml(MimeText.EditorHtmlToPlainText(_vm.InitialHtml)) : _vm.InitialHtml;
                    await Editor.CoreWebView2.ExecuteScriptAsync($"setHtml({JsonSerializer.Serialize(initialEditorHtml)}, {(_vm.BodySectionsLost ? "true" : "false")})");
                    await Editor.CoreWebView2.ExecuteScriptAsync("setLinkBubbleEnabled(true)");
                    if (_vm.IsPlainText)
                        await Editor.CoreWebView2.ExecuteScriptAsync("setEditorPlainText(true,false)");
                    await Editor.CoreWebView2.ExecuteScriptAsync($"setEditorSpellcheck({(_spellcheckEnabled ? "true" : "false")})");
                    QuoteToggleButton.Visibility = _vm.InitialHtml.Contains("magpie-quote", StringComparison.OrdinalIgnoreCase)
                        ? Visibility.Visible : Visibility.Collapsed;
                    await ApplyQuoteFoldDefaultAsync();
                    _editorReady = true;
                    UpdatePlainTextControls();
                    await ApplyEditorTypographyAsync();
                    // Loading the initial HTML isn't an edit, but anything typed in To/Subject meanwhile is.
                    if (_vm.StartsUnsaved || _typedBeforeReady) _vm.MarkEdited(); else _vm.Dirty = false;
                    // Design RG3: a message to a group has its people already; typing starts at the subject.
                    if (_vm.HasGroup && string.IsNullOrWhiteSpace(_vm.Subject)) SubjectBox.Focus();
                    else if (!string.IsNullOrWhiteSpace(_vm.To)) Editor.Focus(); else ToBox.Focus();
                    await _vm.CaptureDraftRevisionAsync();
                    await _vm.ReplyEditorReadyAsync();
                    break;
                case "dirty": _vm.MarkEdited(); break;
                case "clipboardPaste": await PasteClipboardAttachmentAsync(showEmptyMessage: false); break;
                case "sel": _vm.SelectedText = root.GetProperty("text").GetString() ?? ""; break;
                case "send": await _vm.SendAsync(null, null); break;
                case "link": OnLink(this, new RoutedEventArgs()); break;
                case "find": ShowFindReplace(false); break;
                case "replace": ShowFindReplace(true); break;
                case "tableMenu": ShowTableContextMenu(); break;
                case "shortcuts": ShowComposeShortcuts(); break;
                case "mention": await ShowMentionSuggestionsAsync(root.GetProperty("q").GetString() ?? ""); break;
                case "mentionClosed": if (_mentionSuggesting) HideMentionSuggestions(); break;
                case "mentionKey": HandleMentionKey(root.GetProperty("key").GetString() ?? ""); break;
            }
        }
        catch (Exception ex) { Log.Warn("editor message: " + ex.Message); }
    }

    private async Task<string> GetHtmlAsync()
    {
        if (_plain)
        {
            // The saved paragraph representation cannot reconstruct this window's original protected tail.
            _vm.BodySectionsLost = true;
            return _vm.IsPlainText ? MimeText.PlainTextToEditorHtml(PlainEditor.Text) : ComposeViewModel.TextToParagraphs(PlainEditor.Text);
        }
        if (!_editorReady) return _vm.InitialHtml;
        var json = await Editor.CoreWebView2.ExecuteScriptAsync("getHtml()");
        if (await Editor.CoreWebView2.ExecuteScriptAsync("getBodySectionsLost()") == "true") _vm.BodySectionsLost = true;
        return JsonSerializer.Deserialize<string>(json) ?? "";
    }

    private async Task ApplyEditorTypographyAsync()
    {
        if (!_editorReady) return;
        try
        {
            var style = AppServices.Engine.Config.Typography.Resolve("composeBody");
            if (_plain)
            {
                PlainEditor.FontFamily = Services.Typography.ResolveFont(style.Family);
                PlainEditor.FontSize = style.Size;
                PlainEditor.FontWeight = FontWeights.Normal;
                return;
            }
            if (Editor.CoreWebView2 != null)
                await Editor.CoreWebView2.ExecuteScriptAsync(EditorPage.TypographyScript(AppServices.Engine.Config.Typography, _preserveDraftFormatting));
        }
        catch (Exception ex) { Log.Warn("editor typography: " + ex.Message); }
    }

    private string PlainNewText()
    {
        var text = PlainEditor.Text;
        return _plainProtectedTail.Length > 0 && text.EndsWith(_plainProtectedTail, StringComparison.Ordinal)
            ? text[..^_plainProtectedTail.Length].TrimEnd() : text;
    }

    private async Task<string> GetNewTextAsync()
    {
        if (_plain) return PlainNewText();
        if (!_editorReady || Editor.CoreWebView2 == null) return "";
        var value = await Editor.CoreWebView2.ExecuteScriptAsync("getNewText()");
        return JsonSerializer.Deserialize<string>(value) ?? "";
    }

    private (int Start, int Length, string Text)? _plainRewrite;

    private async Task EditorCommandAsync(string mode, string text)
    {
        if (ComposeBodySafety.IsFullBodyCommand(mode))
        {
            var safe = _plain
                ? _plainBodySectionsKnown && (_plainProtectedTail.Length == 0 || PlainEditor.Text.EndsWith(_plainProtectedTail, StringComparison.Ordinal))
                : !_vm.BodySectionsLost && await Editor.CoreWebView2.ExecuteScriptAsync("canReplaceBody()") == "true";
            if (!safe) throw new InvalidOperationException(ComposeBodySafety.RestrictionReason);
        }
        if (_plain)
        {
            if (mode == "replyDraft")
            {
                using var payload = JsonDocument.Parse(text);
                var root = payload.RootElement;
                var expected = root.GetProperty("expectedNewText").GetString() ?? "";
                if (PlainNewText() != expected) throw new InvalidOperationException("Your reply changed. Review the draft and choose Use draft again.");
                var insertion = root.GetProperty("text").GetString() ?? "";
                var how = root.GetProperty("mode").GetString();
                if (how is not ("replaceBody" or "appendBody")) throw new InvalidOperationException("Choose how to use the draft again.");
                if (_plainProtectedTail.Length > 0 && !PlainEditor.Text.EndsWith(_plainProtectedTail, StringComparison.Ordinal))
                    throw new InvalidOperationException("The signature or quoted message changed. Keep writing manually to preserve it.");
                var body = how == "appendBody" && expected.Trim().Length > 0 ? expected.TrimEnd() + "\n\n" + insertion : insertion;
                ReplacePlainBody(body);
                return;
            }
            if (mode == "captureRewrite")
            {
                if (PlainEditor.SelectionLength == 0 || PlainEditor.SelectedText != text)
                    throw new InvalidOperationException("Select the text again before rewriting it.");
                _plainRewrite = (PlainEditor.SelectionStart, PlainEditor.SelectionLength, PlainEditor.Text);
                return;
            }
            if (mode == "replaceSelection")
            {
                if (_plainRewrite is not { } saved || saved.Text != PlainEditor.Text)
                    throw new InvalidOperationException("Your message changed. Select the text and rewrite it again.");
                PlainEditor.Select(saved.Start, saved.Length);
                PlainEditor.SelectedText = text;
                _plainRewrite = null;
            }
            else if (mode is "replaceBody" or "appendBody")
            {
                if (_plainProtectedTail.Length > 0 && !PlainEditor.Text.EndsWith(_plainProtectedTail, StringComparison.Ordinal))
                    throw new InvalidOperationException("The signature or quoted message changed. Keep writing manually to preserve it.");
                var body = mode == "appendBody" ? PlainNewText().TrimEnd() + "\n\n" + text : text;
                ReplacePlainBody(body);
            }
            else PlainEditor.SelectedText = text;
            return;
        }
        var result = await Editor.CoreWebView2.ExecuteScriptAsync($"cmd({JsonSerializer.Serialize(mode)}, {JsonSerializer.Serialize(text)})");
        if (result == "false")
            throw new InvalidOperationException(mode == "replyDraft" ? "Your reply changed. Review the draft and choose Use draft again." : "Your message or selection changed. Select the text and rewrite it again.");
    }

    private void ReplacePlainBody(string body)
    {
        var updated = body + (_plainProtectedTail.Length > 0 ? "\n\n" + _plainProtectedTail : "");
        // Assigning Text resets the native undo manager. A selected-text change is one real edit.
        PlainEditor.BeginChange();
        try
        {
            PlainEditor.SelectAll();
            PlainEditor.SelectedText = updated;
            PlainEditor.Select(body.Length, 0);
        }
        finally { PlainEditor.EndChange(); }
        PlainEditor.Focus();
    }

    private async void OnFormat(object sender, RoutedEventArgs e)
    {
        if (!_editorReady || (sender as FrameworkElement)?.Tag is not string command) return;
        if (_plain)
        {
            if (command == "undo") PlainEditor.Undo();
            else if (command == "redo") PlainEditor.Redo();
            return;
        }
        if (_vm.IsPlainText && command is not ("undo" or "redo")) return;
        if (command is "foreColor" or "hiliteColor") { await ShowColourPaletteAsync(sender, command); return; }
        await Editor.CoreWebView2.ExecuteScriptAsync($"fmt({JsonSerializer.Serialize(command)}, null)");
    }

    private async void OnLink(object sender, RoutedEventArgs e)
    {
        if (!CanUseRichFormatting) return;
        try
        {
            if (await Editor.CoreWebView2.ExecuteScriptAsync("captureLinkSelection()") != "true") return;
            var current = JsonSerializer.Deserialize<string>(await Editor.CoreWebView2.ExecuteScriptAsync("selectedLinkUrl()")) ?? "";
            var url = TextPromptDialog.Ask(this, current.Length > 0 ? "Edit link" : "Insert link", "Web address (http, https or mailto)", current.Length > 0 ? current : "https://")?.Trim();
            if (string.IsNullOrWhiteSpace(url) || url == "https://") return;
            if (!ComposeSafety.ValidComposeLink(url)) { Ui.Error("Insert link", "Use an http, https or mailto address.", this); return; }
            var changed = await Editor.CoreWebView2.ExecuteScriptAsync($"setSelectedLink({JsonSerializer.Serialize(url)})");
            if (changed != "true") Ui.Error("Edit link", "The address is invalid or the selected text changed. Select the link or text and try again.", this);
        }
        catch (Exception ex) { Log.Warn("compose link: " + ex.Message); }
        finally
        {
            try { if (Editor.CoreWebView2 != null) await Editor.CoreWebView2.ExecuteScriptAsync("cancelLinkSelection()"); }
            catch (Exception ex) { Log.Warn("close compose link: " + ex.Message); }
        }
    }

    private async void OnRemoveLink(object sender, RoutedEventArgs e)
    {
        if (!CanUseRichFormatting) return;
        await Editor.CoreWebView2.ExecuteScriptAsync("removeSelectedLink()");
    }

    private void ShowComposeShortcuts()
    {
        MessageBox.Show(this,
            "Ctrl+Enter — Send (or rewrite when the AI panel is focused)\n"
            + "Ctrl+K — Insert or edit a link\n"
            + "Ctrl+F — Find text in this message\nCtrl+H — Find and replace\n"
            + "Ctrl+B — Bold\nCtrl+I — Italic\nCtrl+U — Underline\n"
            + "Ctrl+Z — Undo\nCtrl+Y — Redo\n"
            + "Ctrl+V — Paste text or files; choose inline/attachment for pictures\n"
            + "Ctrl+Shift+A — Open AI assistant when available\n"
            + "Ctrl+/ — Show this shortcut sheet\n"
            + "Esc — Close the compose window (asks about unsaved changes)",
            "Compose keyboard shortcuts", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    // ───────────────────────── send / schedule / draft ─────────────────────────

    private async void OnSend(object sender, RoutedEventArgs e) => await _vm.SendAsync(null, null);

    private async void OnSendAndArchive(object sender, RoutedEventArgs e) => await _vm.SendAsync(null, null, archiveAfterSend: true);

    private void OnSendLater(object sender, RoutedEventArgs e)
    {
        var menu = BuildSendLaterMenu((UIElement)sender);
        menu.IsOpen = true;
    }

    private ContextMenu BuildSendLaterMenu(UIElement target)
    {
        var menu = new ContextMenu { PlacementTarget = target, Placement = PlacementMode.Top };
        menu.Items.Add(new MenuItem
        {
            IsEnabled = false,
            Header = new TextBlock { Text = ScheduleTime.ExecutionHelp, TextWrapping = TextWrapping.Wrap, MaxWidth = 350 },
        });
        menu.Items.Add(new Separator());
        foreach (var p in TimePresets.For(DateTime.Now, sendLater: true))
        {
            var label = $"{p.Label}  ·  {ScheduleTime.Describe(p.When, DateTime.Now)}";
            var mi = new MenuItem
            {
                Header = new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap, MaxWidth = 440 },
                ToolTip = ScheduleTime.ExecutionHelp,
            };
            System.Windows.Automation.AutomationProperties.SetName(mi, label);
            mi.Click += async (_, _) => await _vm.SendAsync(p.When, null);
            menu.Items.Add(mi);
        }
        var pick = new MenuItem { Header = "Pick date & time…" };
        pick.Click += async (_, _) =>
        {
            var when = PickTimeDialog.Ask(this, "Send later", ScheduleTime.ExecutionHelp, DateTime.Now.AddDays(1).Date.AddHours(8));
            if (when != null) await _vm.SendAsync(when, null);
        };
        menu.Items.Add(pick);
        menu.Items.Add(new Separator());
        var remind = new MenuItem { Header = "Send now, remind me if nobody replies…" };
        remind.Click += async (_, _) =>
        {
            var when = PickTimeDialog.Ask(this, "Remind me if nobody replies", "If nobody has replied by then, the conversation comes back to the top of your inbox.", DateTime.Now.AddDays(3).Date.AddHours(9));
            if (when != null) await _vm.SendAsync(null, when);
        };
        menu.Items.Add(remind);
        return menu;
    }

    private void OnAttach(object sender, RoutedEventArgs e)
    {
        var dlg = new Microsoft.Win32.OpenFileDialog { Multiselect = true, Title = "Attach files" };
        if (dlg.ShowDialog(this) == true) _vm.AddAttachments(dlg.FileNames);
    }

    private void OnAttachEmail(object sender, RoutedEventArgs e)
    {
        var dlg = new Microsoft.Win32.OpenFileDialog
        {
            Multiselect = true,
            Title = "Attach a saved email",
            Filter = "Email messages (*.eml)|*.eml",
            DefaultExt = ".eml",
        };
        if (dlg.ShowDialog(this) == true) _vm.AddAttachments(dlg.FileNames);
    }

    /// <summary>
    /// Files dragged onto any part of the window (also the To / Cc / Bcc and Subject boxes, which would otherwise
    /// refuse or swallow them) become attachments. Wired as the window's Preview events so no text box sees a file
    /// drop first; any other drag (moving a recipient chip, dragging text) is left to the control under the mouse.
    /// The message editor is a web view and reports its own file drops (<see cref="AttachDroppedFiles"/>).
    /// </summary>
    private void OnDragOver(object sender, DragEventArgs e)
    {
        if (!e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            // Not handled: a recipient box (chips) or a text box (text) under the mouse can still allow it.
            e.Effects = DragDropEffects.None;
            return;
        }
        e.Effects = DragDropEffects.Copy;
        e.Handled = true;
    }

    private void OnDrop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is not string[] files) return;
        e.Handled = true;
        AttachDroppedFiles(files);
    }

    /// <summary>
    /// Only real files are attached; folders and paths that no longer exist are reported. Runs after the drop has
    /// finished, so a question or message (e.g. about a large file) never keeps File Explorer waiting.
    /// </summary>
    private void AttachDroppedFiles(IEnumerable<string> paths)
    {
        var all = paths.Where(p => !string.IsNullOrWhiteSpace(p)).ToList();
        Dispatcher.BeginInvoke(() =>
        {
            var files = all.Where(File.Exists).ToList();
            var folders = all.Count(Directory.Exists);
            var missing = all.Count - files.Count - folders;
            if (files.Count > 0) _vm.AddAttachments(files.ToArray());
            var notes = new List<string>();
            if (folders > 0) notes.Add("Folders can't be attached. Drop the files inside the folder instead.");
            if (missing > 0) notes.Add(missing == 1 ? "One dropped file could not be found." : $"{missing} dropped files could not be found.");
            if (notes.Count > 0) Ui.Error("Attach files", string.Join("\n", notes), this);
        });
    }

    private void OnTemplates(object sender, RoutedEventArgs e)
    {
        var menu = BuildTemplatesMenu((UIElement)sender);
        menu.IsOpen = true;
    }

    private ContextMenu BuildTemplatesMenu(UIElement placementTarget)
    {
        var menu = new ContextMenu { PlacementTarget = placementTarget, Placement = PlacementMode.Top };
        var categories = new Dictionary<string, MenuItem>(StringComparer.OrdinalIgnoreCase);
        foreach (var t in AppServices.Engine.Config.Templates)
        {
            var mi = new MenuItem
            {
                Header = t.Name,
                ToolTip = string.IsNullOrWhiteSpace(t.Subject) ? "Insert message text at the cursor" : "Subject: " + t.Subject + "\nInsert message text; an existing subject is replaced only after confirmation.",
            };
            mi.Click += async (_, _) => await UseQuickTemplateAsync(t);
            var category = ComposeTemplates.CategoryName(t.Category);
            if (category.Length == 0) menu.Items.Add(mi);
            else
            {
                if (!categories.TryGetValue(category, out var group))
                {
                    group = new MenuItem { Header = new TextBlock { Text = category } };
                    System.Windows.Automation.AutomationProperties.SetName(group, "Template category: " + category);
                    categories.Add(category, group);
                    menu.Items.Add(group);
                }
                group.Items.Add(mi);
            }
        }
        if (menu.Items.Count > 0) menu.Items.Add(new Separator());
        var quickReplies = new MenuItem
        {
            Header = "Quick replies",
            ToolTip = "Insert a saved reply at the cursor as editable text. This never sends the message.",
        };
        foreach (var reply in AppServices.Engine.Config.QuickReplies ?? new())
        {
            if (string.IsNullOrWhiteSpace(reply)) continue;
            // A TextBlock keeps underscores literal instead of treating them as menu access keys.
            var item = new MenuItem
            {
                Header = new TextBlock
                {
                    Text = reply.Replace('\r', ' ').Replace('\n', ' '),
                    MaxWidth = 340, TextTrimming = TextTrimming.CharacterEllipsis,
                },
                ToolTip = reply,
            };
            System.Windows.Automation.AutomationProperties.SetName(item, "Insert quick reply: " + reply);
            item.Click += async (_, _) => await UseQuickReplyAsync(reply);
            quickReplies.Items.Add(item);
        }
        if (quickReplies.Items.Count == 0)
            quickReplies.Items.Add(new MenuItem { Header = "No quick replies configured", IsEnabled = false });
        quickReplies.Items.Add(new Separator());
        var manageReplies = new MenuItem { Header = "Manage quick replies…" };
        manageReplies.Click += (_, _) => SettingsWindow.Open("Signatures");
        quickReplies.Items.Add(manageReplies);
        menu.Items.Add(quickReplies);
        menu.Items.Add(new Separator());
        var saveCurrent = new MenuItem { Header = "Save subject and message text as template…" };
        saveCurrent.Click += OnSaveCurrentAsTemplate;
        menu.Items.Add(saveCurrent);
        var manage = new MenuItem { Header = "Manage templates…" };
        manage.Click += (_, _) => SettingsWindow.Open("Templates");
        menu.Items.Add(manage);
        return menu;
    }

    private async void OnSaveCurrentAsTemplate(object sender, RoutedEventArgs e)
    {
        try
        {
            var text = _vm.GetNewText != null ? await _vm.GetNewText() : "";
            if (string.IsNullOrWhiteSpace(text))
            {
                Ui.Error("Save as template", "Write some message text before saving it as a reusable template.", this);
                return;
            }
            var subject = _vm.Subject;
            var name = TextPromptDialog.Ask(this, "Save as template", "Template name (subject + new message text; excludes signature, quoted email and attachments)", subject);
            if (name == null) return;
            name = name.Trim();
            if (name.Length is 0 or > 100)
            {
                Ui.Error("Save as template", "Enter a template name between 1 and 100 characters.", this);
                return;
            }
            var engine = AppServices.Engine;
            var existing = engine.Config.Templates.FirstOrDefault(t => string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase));
            var category = TextPromptDialog.Ask(this, "Template category", "Optional category (leave blank to keep this template at the top level)", existing?.Category ?? "");
            if (category == null) return;
            if (category.Trim().Length > 48 || category.Any(char.IsControl))
            {
                Ui.Error("Template category", "Enter a category of up to 48 characters on one line.", this);
                return;
            }
            category = ComposeTemplates.CategoryName(category);
            if (existing != null)
            {
                if (!Ui.Confirm("Replace template", $"A template called '{existing.Name}' already exists. Replace its saved subject and message text?", this)) return;
                existing.Subject = subject;
                existing.Body = text;
                existing.Category = category;
            }
            else engine.Config.Templates.Add(new Magpie.Core.Settings.QuickTemplate { Name = name, Category = category, Subject = subject, Body = text });
            engine.Settings.Save();
            MessageBox.Show(this, $"Template '{name}' was saved with its subject and message text. Choose Templates to use it in another message. Existing subjects are kept unless you explicitly choose to replace them.",
                "Template saved", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex) { Ui.Error("Save as template", ex.Message, this); }
    }

    private async void OnSaveDraft(object sender, RoutedEventArgs e) => await _vm.SaveDraftAsync();

    private async void OnSaveEml(object sender, RoutedEventArgs e)
    {
        var proposedName = string.Join("-", (_vm.Subject ?? "").Split(Path.GetInvalidFileNameChars(), StringSplitOptions.RemoveEmptyEntries)).Trim();
        if (string.IsNullOrWhiteSpace(proposedName)) proposedName = "Magpie-message";
        if (proposedName.Length > 80) proposedName = proposedName[..80];
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Title = "Save message as .eml",
            FileName = proposedName + ".eml",
            DefaultExt = ".eml",
            Filter = "Email message|*.eml",
            AddExtension = true,
        };
        if (dialog.ShowDialog(this) == true) await _vm.ExportEmlAsync(dialog.FileName);
    }

    private async void OnDiscardChanges(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show(this,
                "Discard the unsaved changes in this window?\n\nIf you opened a saved draft, its previously saved version will be kept.",
                "Discard changes", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        if (!await _vm.DiscardAsync()) return;
        _forceClose = true;
        Close();
    }

    private bool _asking;
    private bool _typedBeforeReady;

    private async void OnClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (_forceClose) return;
        if (_vm.AttachmentOperationBusy || _vm.Sending || _vm.RevisionBusy)
        {
            e.Cancel = true;
            _vm.Status = "Wait for the current send, attachment or restore operation to finish before closing.";
            return;
        }
        if (_vm.ArchivesBuilding)
        {
            // Design SM4: a draft kept now would miss the archive; wait for it, or Cancel it on its card first.
            e.Cancel = true;
            _vm.Status = "Wait until compression finishes, or press Cancel on the archive card, before closing.";
            return;
        }
        if (!_vm.Dirty) return;
        e.Cancel = true;
        if (await AskToKeepAsync("Keep this message as a draft?\n\nYes — keep it (it goes to your Drafts folder; if you are offline it waits on this PC and uploads later).\nNo — discard it."))
        {
            _forceClose = true;
            // Close() may not be called from inside this window's own Closing event (WPF throws), so post it.
            _ = Dispatcher.BeginInvoke(new Action(Close));
        }
    }

    /// <summary>Yes = save as draft, No = discard, Cancel = keep editing. Returns true when the window may close.</summary>
    private async Task<bool> AskToKeepAsync(string question)
    {
        if (_asking) return false;
        _asking = true;
        try
        {
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            Activate();
            var answer = MessageBox.Show(this, question, "Magpie", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
            if (answer == MessageBoxResult.Cancel) return false;
            if (answer == MessageBoxResult.No) return await _vm.DiscardAsync();
            // Keep: server Drafts, or this PC when offline — only "no account" can stop it.
            _vm.AskAboutGroupChangesNow();   // design RG4: the same question as at Send
            return await _vm.KeepAsDraftAsync(closing: true);
        }
        finally { _asking = false; }
    }

    /// <summary>Has unsaved content or an in-flight operation that must settle before app exit or Windows logoff.</summary>
    public bool HasUnsavedContent => !_forceClose && (_vm.Dirty || _vm.AttachmentOperationBusy || _vm.Sending || _vm.RevisionBusy || _vm.ArchivesBuilding);

    /// <summary>Called when Magpie quits: asks about an unsent message first. False = the user cancelled quitting.</summary>
    public async Task<bool> CloseForExitAsync()
    {
        if (!_forceClose && (_vm.AttachmentOperationBusy || _vm.Sending || _vm.RevisionBusy))
        {
            _vm.Status = "Wait for the current send, attachment or restore operation to finish before closing.";
            return false;
        }
        if (!_forceClose && _vm.ArchivesBuilding)
        {
            _vm.Status = "Wait until compression finishes, or press Cancel on the archive card, before closing.";
            return false;
        }
        if (!_forceClose && _vm.Dirty && !await AskToKeepAsync("Magpie is closing. Keep this message as a draft?\n\nYes — keep it (Drafts, or on this PC if offline).\nNo — discard it."))
            return false;
        _forceClose = true;
        Close();
        return true;
    }

    // ───────────────────────── contact suggestions ─────────────────────────

    private static string LastToken(string text)
    {
        var i = text.LastIndexOfAny(new[] { ',', ';' });
        return (i >= 0 ? text[(i + 1)..] : text).Trim();
    }

    private void OnAddressChanged(object sender, TextChangedEventArgs e)
    {
        if (sender is not TextBox box || _vm == null) return;
        UpdateRecipientValidation(box);
        if (!box.IsKeyboardFocusWithin) { RefreshRecipientChips(box); return; }
        if (_mentionSuggesting) HideMentionSuggestions();
        var token = LastToken(box.Text);
        if (token.Length < 2 || token.Contains('<') || token.Contains('@') && token.EndsWith('>')) { SuggestPopup.IsOpen = false; return; }
        var hits = AppServices.Engine.Contacts.Suggest(token);
        if (hits.Count == 0) { SuggestPopup.IsOpen = false; return; }
        SuggestList.ItemsSource = hits;
        SuggestList.SelectedIndex = 0;
        _suggestTarget = box;
        SuggestPopup.PlacementTarget = box;
        SuggestPopup.Width = Math.Max(320, box.ActualWidth);
        SuggestPopup.IsOpen = true;
    }

    private void OnAddressKey(object sender, KeyEventArgs e)
    {
        if (!SuggestPopup.IsOpen) return;
        switch (e.Key)
        {
            case Key.Down:
                SuggestList.SelectedIndex = Math.Min(SuggestList.Items.Count - 1, SuggestList.SelectedIndex + 1);
                e.Handled = true;
                break;
            case Key.Up:
                SuggestList.SelectedIndex = Math.Max(0, SuggestList.SelectedIndex - 1);
                e.Handled = true;
                break;
            case Key.Enter:
            case Key.Tab:
                AcceptSuggestion();
                e.Handled = true;
                break;
            case Key.Escape:
                SuggestPopup.IsOpen = false;
                e.Handled = true;
                break;
        }
    }

    private void OnSuggestKey(object sender, KeyEventArgs e)
    {
        if (e.Key is Key.Enter or Key.Tab) { AcceptSuggestion(); e.Handled = true; }
    }

    private void OnSuggestionClick(object sender, MouseButtonEventArgs e) => AcceptSuggestion();

    private void OnAddressLostFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (!SuggestList.IsKeyboardFocusWithin && !SuggestPopup.IsMouseOver) SuggestPopup.IsOpen = false;
        if (!SuggestPopup.IsOpen && sender is TextBox box) RefreshRecipientChips(box);
    }

    private async void AcceptSuggestion()
    {
        if (_mentionSuggesting)
        {
            if (SuggestList.SelectedItem is not ContactSuggestion suggested) { HideMentionSuggestions(); return; }
            var inserted = false;
            if (_plain)
            {
                var end = _plainMentionIndex + _plainMentionToken.Length;
                if (_plainMentionIndex >= 0 && end <= PlainEditor.Text.Length
                    && PlainEditor.Text.Substring(_plainMentionIndex, _plainMentionToken.Length) == _plainMentionToken)
                {
                    PlainEditor.Select(_plainMentionIndex, _plainMentionToken.Length);
                    PlainEditor.SelectedText = "@" + (string.IsNullOrWhiteSpace(suggested.Name) ? suggested.Address : suggested.Name) + " ";
                    inserted = true;
                }
            }
            else if (_editorReady && Editor.CoreWebView2 != null)
            {
                try
                {
                    inserted = await Editor.CoreWebView2.ExecuteScriptAsync($"insertMention({JsonSerializer.Serialize(string.IsNullOrWhiteSpace(suggested.Name) ? suggested.Address : suggested.Name)}, {JsonSerializer.Serialize(suggested.Address)})") == "true";
                }
                catch (Exception ex) { Log.Warn("insert mention: " + ex.Message); }
            }
            HideMentionSuggestions();
            if (inserted)
            {
                var result = ComposeSafety.AddMentionRecipient(_vm.To, _vm.Cc, _vm.Bcc, suggested.Name, suggested.Address);
                if (result.Added)
                {
                    _vm.To = result.To;
                    RefreshRecipientChips(ToBox);
                }
                _vm.MarkEdited();
            }
            if (_plain) PlainEditor.Focus(); else Editor.Focus();
            return;
        }
        if (_suggestTarget == null || SuggestList.SelectedItem == null) { SuggestPopup.IsOpen = false; return; }
        if (SuggestList.SelectedItem is not ContactSuggestion contact) { SuggestPopup.IsOpen = false; return; }
        var text = _suggestTarget.Text;
        var i = text.LastIndexOfAny(new[] { ',', ';' });
        var head = i >= 0 ? text[..(i + 1)] + " " : "";
        var entry = string.IsNullOrEmpty(contact.Name) ? contact.Address : $"{(contact.Name.Contains(',') ? "\"" + contact.Name + "\"" : contact.Name)} <{contact.Address}>";
        _suggestTarget.Text = head + entry + ", ";
        _suggestTarget.CaretIndex = _suggestTarget.Text.Length;
        SuggestPopup.IsOpen = false;
        _suggestTarget.Focus();
    }

    private async Task ShowMentionSuggestionsAsync(string query)
    {
        if (query.Length < 2 || query.Length > 64) { HideMentionSuggestions(); return; }
        var hits = AppServices.Engine.Contacts.Suggest(query);
        if (hits.Count == 0) { HideMentionSuggestions(); return; }
        _mentionSuggesting = true;
        _suggestTarget = null;
        SuggestList.ItemsSource = hits;
        SuggestList.SelectedIndex = 0;
        SuggestPopup.PlacementTarget = FormattingToolbar;
        SuggestPopup.Width = Math.Max(320, Math.Min(450, FormattingToolbar.ActualWidth));
        SuggestPopup.IsOpen = true;
        if (!_plain && Editor.CoreWebView2 != null)
            await Editor.CoreWebView2.ExecuteScriptAsync("setMentionSuggestionsOpen(true)");
    }

    private void InspectPlainMention()
    {
        if (!_plain || !_editorReady || PlainEditor.CaretIndex > PlainEditor.Text.Length) return;
        var before = PlainEditor.Text[..PlainEditor.CaretIndex];
        var match = Regex.Match(before, @"(?:^|\s)@([\p{L}\p{N}._-]{2,64})$");
        if (!match.Success) { if (_mentionSuggesting) HideMentionSuggestions(); return; }
        _plainMentionIndex = match.Index + match.Length - match.Groups[1].Length - 1;
        _plainMentionToken = "@" + match.Groups[1].Value;
        _ = ShowMentionSuggestionsAsync(match.Groups[1].Value);
    }

    private void HandleMentionKey(string key)
    {
        if (!_mentionSuggesting || !SuggestPopup.IsOpen) return;
        switch (key)
        {
            case "ArrowDown": case "Down": SuggestList.SelectedIndex = Math.Min(SuggestList.Items.Count - 1, SuggestList.SelectedIndex + 1); break;
            case "ArrowUp": case "Up": SuggestList.SelectedIndex = Math.Max(0, SuggestList.SelectedIndex - 1); break;
            case "Enter": case "Tab": AcceptSuggestion(); break;
            case "Escape": HideMentionSuggestions(); break;
        }
    }

    private void HideMentionSuggestions()
    {
        _mentionSuggesting = false;
        _plainMentionIndex = -1;
        _plainMentionToken = "";
        SuggestPopup.IsOpen = false;
        if (!_plain && _editorReady && Editor.CoreWebView2 != null)
            _ = Editor.CoreWebView2.ExecuteScriptAsync("setMentionSuggestionsOpen(false)");
    }

    // ───────────────────────── chrome ─────────────────────────

    private void OnMinimize(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void OnMaximizeRestore(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();
}
