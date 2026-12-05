using System.IO;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Magpie.App;
using Magpie.App.ViewModels;
using Magpie.App.Views;
using Magpie.App.Services;
using Magpie.Core.Updates;
using System.Reflection;
using Magpie.Core;
using Magpie.Core.Models;
using Magpie.Core.Mail;
using Magpie.Core.Security;

namespace ProductivitySmoke;

internal static partial class Program
{
    private static int _assertions;
    [STAThread]
    public static int Main(string[] args)
    {
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        // WebView2's COM callbacks need the real WPF message loop while the smoke awaits initialization/scripts.
        app.Startup += async (_, _) => app.Shutdown(await RunSmokeAsync(app, args));
        return app.Run();
    }

    private static async Task<int> RunSmokeAsync(Application app, string[] args)
    {
        var root = Path.Combine(Path.GetTempPath(), "magpie-productivity-" + Guid.NewGuid().ToString("N"));
        try
        {
            var http = new RejectHttp();
            using var engine = new MailEngine(new AppPaths(root), new TestProtector(), http);
            engine.Config.MarkReadOnOpen = false;
            AppServices.Engine = engine;
            engine.Config.Accounts.Add(new Account { Id = "A", Email = "me@example.test" });
            var inbox = engine.Store.UpsertFolder(new MailFolder { AccountId = "A", Path = "INBOX", Name = "Inbox", Role = FolderRole.Inbox });
            var now = DateTimeOffset.Now;
            var rows = engine.Store.InsertMessages(new[]
            {
                new MessageRow { AccountId = "A", FolderId = inbox, Uid = 1, MessageId = "one", ThreadKey = "one",
                    FromAddress = "boss@example.test", Subject = "Invoice", Date = now, SortDate = now, Flags = MessageFlags.Flagged },
                new MessageRow { AccountId = "A", FolderId = inbox, Uid = 2, MessageId = "two", ThreadKey = "two",
                    FromAddress = "friend@other.test", Subject = "Lunch", Date = now.AddMinutes(-1), SortDate = now.AddMinutes(-1) }
            });
            foreach (var row in rows) engine.Store.SaveBody(row.Id, new MessageBody { Html = "<p>Cached locally</p>", Text = "Cached locally", ImagesComplete = true });
            var owner = new Window { Width = 200, Height = 100, ShowActivated = false, Left = -3000, Top = -3000 };
            owner.Show();
            var output = args.Length > 0 ? args[0] : Path.Combine(root, "captures");
            Directory.CreateDirectory(output);
            var expectStartupFailure = args.Contains("--expect-startup-style-failure");
            foreach (var theme in new[] { "Light", "Dark" })
            {
                app.Resources.MergedDictionaries.Clear();
                app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("pack://application:,,,/Magpie;component/Themes/" + theme + ".xaml") });
                app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("pack://application:,,,/Magpie;component/Styles/Magpie.xaml") });
                CheckMainWindow(expectStartupFailure);
                if (expectStartupFailure) continue;
                CheckFeatureSettings(owner, engine, output, theme);
                CheckComposeToolbar(owner, engine, theme);
                CheckComposeRecipients(engine, theme);
                CheckClipboardPictureControls(theme);
                await CheckComposeWritingToolsAsync(engine, theme);
                await CheckComposeBusyCloseAsync(theme);
                await CheckInlineImageInsertionAsync(root, engine, theme);
                await CheckCloudComposeAsync(root, engine, theme);
                await CheckComposeReviewCorrectionsAsync(engine, theme);
                await CheckComposeRemainingFeaturesAsync(engine, theme);
                await CheckDeliveryReceiptOptionsAsync(engine, theme);
                CheckScheduleClarity(theme);
                CheckPalette(owner, output, theme);
                CheckSavedView(owner, engine, output, theme);
                CheckVersionManager(owner, output, theme);
                CheckInfoWindow(owner, output, theme);
                CheckHeadersWindow(owner, output, theme);
            }
            if (expectStartupFailure)
            {
                owner.Close();
                Console.WriteLine("STARTUP_STYLE_REGRESSION_REPRODUCED assertions=" + _assertions);
                return 0;
            }
            var vm = new MainViewModel();
            vm.OpenWorkspaceView(vm.Smart.First(n => n.Kind == NavKind.Important));
            Assert(vm.Threads.Count == 1 && vm.Threads[0].Row.ThreadKey == "one", "Important uses pinned inbox thread");
            vm.OpenWorkspaceView(vm.Smart.First(n => n.Kind == NavKind.Other));
            Assert(vm.Threads.Count == 1 && vm.Threads[0].Row.ThreadKey == "two", "Other excludes pinned inbox thread");
            vm.SaveWorkspaceView("Only A", "domain:example.test", "A", true);
            Assert(vm.Threads.Count == 1 && vm.Threads[0].Row.ThreadKey == "one", "Saved query is applied in native view model");
            var id = vm.Current!.FolderId;
            vm.SaveWorkspaceView("Removed scope", "domain:example.test", "missing", true, id);
            Assert(vm.Threads.Count == 0, "Removed account does not broaden saved view");
            CheckCachedReader(vm, engine, inbox);
            Assert(http.Requests == 0, "Local workspace and cached reader made no HTTP calls");
            CheckAiReplyFlow(root, engine);
            CheckAiReplySentOnlyFallback(root, engine);
            CheckAiWritingFlow(root, engine);
            await CheckDraftHistoryAsync(root, engine);
            await CheckComposeMessageSizeAsync(root, engine);
            // These stages own independent windows/profiles and clean them up in finally blocks.
            // Run every stage so one native failure does not hide the other Windows-only checks.
            var nativeFailures = new List<Exception>();
            async Task CheckNativeStageAsync(string stage, Func<Task> check)
            {
                try { await check(); }
                catch (Exception ex) { nativeFailures.Add(new InvalidOperationException(stage + " smoke failed", ex)); }
            }
            await CheckNativeStageAsync("Editor", () => CheckEditorPageAsync(root));
            await CheckNativeStageAsync("Office preview", () => CheckOfficePreviewAsync(root));
            await CheckNativeStageAsync("Secure mail", () => CheckSecureMailAsync(root, engine));
            if (nativeFailures.Count > 0)
            {
                owner.Close();
                throw new AggregateException("Independent native smoke stages failed", nativeFailures);
            }
            vm.RemoveWorkspaceView(id);
            Assert(vm.Current?.Kind == NavKind.Inbox, "Removing current view restores inbox");
            CheckPersonList(vm, engine, inbox);
            CheckAutoDeletedTrash(vm, engine, inbox);
            CheckEmailWindow(vm, engine, inbox);
            CheckRecipientGroups(vm, engine);
            await CheckGroupsReorderSaveAsync(owner, vm, engine, root, inbox);
            owner.Close();
            Console.WriteLine("PRODUCTIVITY_SMOKE_PASSED assertions=" + _assertions);
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            return 1;
        }
        finally
        {
            // The data folder goes when the process ends, not here. A stage that changes an account starts a real mail
            // check for it (ComposeRemainingFeaturesSmoke), and that check can still report "could not connect" some
            // 30 seconds later: the status bar of that stage then reads its mail file. With the folder already deleted
            // that late line crashed a run in which every check had passed (SQLite "unable to open database file").
            AppDomain.CurrentDomain.ProcessExit += (_, _) =>
            {
                Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
                try { Directory.Delete(root, true); } catch { }
            };
        }
    }

    private static void CheckMainWindow(bool expectStartupFailure)
    {
        Exception? failure = null;
        MainWindow? window = null;
        try
        {
            try { window = new MainWindow(); }
            catch (Exception ex) { failure = ex; }
            if (expectStartupFailure)
            {
                Assert(failure is System.Windows.Markup.XamlParseException
                    && failure.GetBaseException().Message.Contains("ToggleButton", StringComparison.Ordinal),
                    "The old style fails when the real main window is constructed");
                return;
            }
            if (failure != null) throw new InvalidOperationException("MainWindow failed before it could open", failure);
            Assert(window?.FindName("SearchBox") is TextBox, "Full main window constructs the search box");
            Assert(window?.FindName("ThreadList") is ListBox, "Full main window constructs the mail list");
            CheckUpdateButton(window!);
            CheckPriorityIndicator(window!);
            CheckAutoDeletedRow(window!);
            CheckEmailWindowLook(window!);
            CheckInfoEntryPoints(window!);
        }
        finally
        {
            if (window != null)
            {
                // This fixture tests the real constructor/XAML without showing the window (Loaded starts WebView2).
                // Its Closing callback exits the production App, which this isolated Application does not run.
                // Detach only that callback and close the fixture before normal WPF application shutdown.
                var exitHandler = typeof(MainWindow).GetMethod("OnClosing", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                    ?? throw new InvalidOperationException("The main-window fixture's application-exit handler was not found.");
                window.Closing -= exitHandler.CreateDelegate<System.ComponentModel.CancelEventHandler>(window);
                window.Close();
                Assert(!Application.Current.Windows.Cast<Window>().Contains(window),
                    "Construction-only main window is closed before application shutdown");
            }
        }
    }


    private static void CheckUpdateButton(MainWindow window)
    {
        var host = (Grid)window.FindName("UpdateHost");
        var button = (Button)window.FindName("UpdateButton");
        Assert(host.Visibility == Visibility.Collapsed, "Update host is collapsed before service attachment");
        var service = new UpdateService();
        window.AttachUpdates(service);
        var releaseField = typeof(UpdateService).GetField("_release", BindingFlags.Instance | BindingFlags.NonPublic)!;
        void Check(UpdateState state, bool shown)
        {
            service.State = state;
            host.GetBindingExpression(FrameworkElement.DataContextProperty)?.UpdateTarget();
            window.Dispatcher.Invoke(() => { }, DispatcherPriority.DataBind);
            Assert(service.IsUpdateVisible == shown && host.Visibility == (shown ? Visibility.Visible : Visibility.Collapsed),
                "Title-bar update visibility follows " + state);
            if (shown)
            {
                button.ApplyTemplate();
                Assert(service.ButtonText == "Update to v" + service.NewVersion, "Update label includes the offered version");
                Assert(System.Windows.Automation.AutomationProperties.GetName(button) == service.ButtonText,
                    "Accessible update name tracks the version");
                Assert(Descendants(button).OfType<TextBlock>().Any(t => t.Text == service.ButtonText),
                    "Rendered update label tracks the version");
            }
        }
        foreach (var state in Enum.GetValues<UpdateState>()) Check(state, false);
        var newer = AppVersion.TryParse((int.Parse(UpdateService.Current.ToString().Split('.')[0]) + 1) + ".0.0")!;
        releaseField.SetValue(service, new ReleaseInfo { Version = newer });
        Check(UpdateState.Available, true);
        service.Progress = 0.42;
        Check(UpdateState.Downloading, true);
        Check(UpdateState.Ready, true);
        Check(UpdateState.Error, true); // A failed download still has a confirmed newer release.
        service.OpenFlyout();
        Check(UpdateState.Checking, false);
        Assert(!service.FlyoutOpen, "Hiding an offer closes its flyout");
        Check(UpdateState.UpToDate, false);
        Check(UpdateState.Idle, false);
        releaseField.SetValue(service, new ReleaseInfo { Version = UpdateService.Current });
        Check(UpdateState.Available, false);
        releaseField.SetValue(service, new ReleaseInfo { Version = AppVersion.TryParse(newer + "-beta.123")! });
        Check(UpdateState.Downloading, true);
        Check(UpdateState.Ready, true);
        service.LaterCommand.Execute(null);
        Assert(host.Visibility == Visibility.Collapsed, "Later hides the title-bar offer");
        Check(UpdateState.Available, true);
        service.SkipCommand.Execute(null);
        Assert(host.Visibility == Visibility.Collapsed, "Skip hides the title-bar offer");
    }

    private static void CheckCachedReader(MainViewModel vm, MailEngine engine, long inbox)
    {
        var threads = engine.Store.ListThreads(new Magpie.Core.Storage.ListQuery { FolderIds = new[] { inbox } }, DateTimeOffset.Now);
        var first = threads.First(t => t.ThreadKey == "one");
        var second = threads.First(t => t.ThreadKey == "two");
        ReaderPage? page = null;
        var loading = 0;
        vm.Reader.PageReady += value => page = value;
        vm.Reader.Loading += _ => loading++;
        vm.Reader.Neighbours = Array.Empty<ThreadRow>();
        var bucket = DateTimeOffset.Now.ToUnixTimeSeconds() / 600;
        vm.Reader.Show(first, vm);
        PumpUntil(() => page?.Key == "A\none");
        var firstHtml = page!.Html;
        vm.Reader.Show(second, vm);
        PumpUntil(() => page?.Key == "A\ntwo");
        var beforeReturn = loading;
        vm.Reader.Show(first, vm);
        if (bucket == DateTimeOffset.Now.ToUnixTimeSeconds() / 600)
        {
            Assert(page?.Key == "A\none", "Returning to prepared conversation publishes its page immediately");
            Assert(ReferenceEquals(firstHtml, page!.Html), "Returning reuses the prepared HTML instead of sanitizing again");
            Assert(loading == beforeReturn, "Returning to cached mail shows no loading placeholder");
        }
        else PumpUntil(() => page?.Key == "A\none"); // natural relative-date bucket invalidation

    }

    private static void PumpUntil(Func<bool> done)
    {
        var timer = System.Diagnostics.Stopwatch.StartNew();
        while (!done() && timer.Elapsed < TimeSpan.FromSeconds(5))
        {
            var frame = new DispatcherFrame();
            var tick = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(10) };
            tick.Tick += (_, _) => { tick.Stop(); frame.Continue = false; };
            tick.Start();
            Dispatcher.PushFrame(frame);
        }
        Assert(done(), "Reader finished rendering within the smoke-test deadline");
    }

    private static void CheckPalette(Window owner, string output, string theme)
    {
        var executed = false;
        var palette = new CommandPaletteWindow(owner, new[]
        {
            new WorkspaceCommand("Reply", "Open a reply draft", "R", "respond", () => executed = true, () => false, "Pick a conversation first"),
            new WorkspaceCommand("Draft with AI", "Review before inserting", "", "write compose", () => executed = true)
        });
        Exception? failure = null;
        palette.Dispatcher.BeginInvoke(() =>
        {
            try
            {
                var query = Descendants(palette).OfType<TextBox>().Single();
                var list = Descendants(palette).OfType<ListBox>().Single();
                var run = Descendants(palette).OfType<Button>().Single(b => Equals(b.Content, "Run command"));
                Assert(list.Items.Count == 2 && !run.IsEnabled, "Unavailable command stays visible and cannot run");
                Capture(palette, Path.Combine(output, theme + "-commands.png"));
                query.Text = "draft ai";
                Assert(list.Items.Count == 1 && run.IsEnabled, "Palette matches multiple words");
                Assert(!executed, "Matching and selection never execute a command");
                run.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            }
            catch (Exception ex) { failure = ex; palette.Close(); }
        }, DispatcherPriority.ApplicationIdle);
        Assert(palette.ShowDialog() == true, "Enter/button selects a command");
        if (failure != null) throw failure;
        Assert(!executed && palette.Picked?.Title == "Draft with AI", "Action is returned for execution after modal closes");
        palette.Picked!.Run();
        Assert(executed, "Chosen action executes only when caller requests it");
    }

    private static void CheckSavedView(Window owner, MailEngine engine, string output, string theme)
    {
        Exception? failure = null;
        var dialog = new InboxViewDialog(owner, "domain:example.test")
        {
            Save = (name, query, account, inbox) => engine.Store.SaveInboxView(name, query, account, inbox)
        };
        dialog.Dispatcher.BeginInvoke(() =>
        {
            try
            {
                var fields = Descendants(dialog).OfType<TextBox>().Where(t => t.Parent is StackPanel).ToArray();
                Assert(fields.Length == 2, "Name and query fields are present");
                fields[0].Text = theme + " view";
                var run = Descendants(dialog).OfType<Button>().Single(b => Equals(b.Content, "Save view"));
                Capture(dialog, Path.Combine(output, theme + "-saved-view.png"));
                run.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            }
            catch (Exception ex) { failure = ex; dialog.Close(); }
        }, DispatcherPriority.ApplicationIdle);
        Assert(dialog.ShowDialog() == true, "Saved-view dialog completes");
        if (failure != null) throw failure;
        Assert(engine.Store.GetInboxViews().Any(v => v.Name == theme + " view" && v.InboxOnly), "Dialog stores a local view");
    }

    private static IEnumerable<DependencyObject> Descendants(DependencyObject node)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
        {
            var child = VisualTreeHelper.GetChild(node, i);
            yield return child;
            foreach (var next in Descendants(child)) yield return next;
        }
    }

    private static void Capture(Window window, string path)
    {
        window.UpdateLayout();
        var target = (FrameworkElement)window.Content;
        var bitmap = new RenderTargetBitmap((int)Math.Ceiling(target.ActualWidth), (int)Math.Ceiling(target.ActualHeight), 96, 96, PixelFormats.Pbgra32);
        var background = new DrawingVisual();
        using (var drawing = background.RenderOpen())
            drawing.DrawRectangle(window.Background, null, new Rect(0, 0, target.ActualWidth, target.ActualHeight));
        bitmap.Render(background);
        bitmap.Render(target);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var file = File.Create(path);
        encoder.Save(file);
    }

    private static void Assert(bool value, string reason)
    {
        if (!value) throw new InvalidOperationException(reason);
        _assertions++;
    }

    private sealed class TestProtector : ISecretProtector
    {
        public byte[] Protect(byte[] plain) => plain;
        public byte[] Unprotect(byte[] cipher) => cipher;
    }

    private sealed class RejectHttp : HttpMessageHandler
    {
        public int Requests { get; private set; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests++;
            throw new InvalidOperationException("The productivity smoke test must not make network requests.");
        }
    }
}
