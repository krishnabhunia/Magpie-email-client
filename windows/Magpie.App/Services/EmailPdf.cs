using System.Windows;
using Magpie.Core;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace Magpie.App.Services;

/// <summary>
/// Design SE1: an email as a PDF. The page <see cref="Core.Mail.EmailSaver.HtmlOf"/> made is loaded in a web view the
/// user never sees (scripts off) and printed to a file by it.
/// </summary>
public static class EmailPdf
{
    public const string NeedsRuntime = "A PDF needs Microsoft Edge WebView2, which is not on this PC. Choose Email file, Web page or Text instead.";

    public static bool Available => WebHost.RuntimeAvailable(out _);

    public static async Task WriteAsync(string html, string path, CancellationToken ct)
    {
        if (!Available) throw new InvalidOperationException(NeedsRuntime);
        var web = new WebView2();
        // A web view needs a real window; this one sits off every screen and is never activated.
        var host = new Window
        {
            Width = 900, Height = 1100, Left = -20000, Top = -20000, ShowInTaskbar = false, ShowActivated = false,
            WindowStyle = WindowStyle.ToolWindow, WindowStartupLocation = WindowStartupLocation.Manual, Focusable = false, Content = web,
        };
        host.Show();
        var temp = path + ".part";
        try
        {
            if (!await WebHost.InitAsync(web, scripts: false)) throw new InvalidOperationException(NeedsRuntime);
            var core = web.CoreWebView2;
            var loaded = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            void OnDone(object? s, CoreWebView2NavigationCompletedEventArgs a) => loaded.TrySetResult(a.IsSuccess);
            core.NavigationCompleted += OnDone;
            core.Navigate(WebHost.Publish(html, "pdf"));
            using (ct.Register(() => loaded.TrySetCanceled(ct)))
            {
                var done = await Task.WhenAny(loaded.Task, Task.Delay(TimeSpan.FromSeconds(60), ct));
                core.NavigationCompleted -= OnDone;
                if (done != loaded.Task) throw new TimeoutException("The email took too long to lay out for a PDF.");
                await loaded.Task;   // a page whose remote pictures failed still prints
            }
            var settings = core.Environment.CreatePrintSettings();
            settings.ShouldPrintBackgrounds = true;
            settings.ShouldPrintHeaderAndFooter = false;
            settings.MarginTop = settings.MarginBottom = 0.5;
            settings.MarginLeft = settings.MarginRight = 0.5;
            if (!await core.PrintToPdfAsync(temp, settings)) throw new IOException("The PDF could not be written.");
            ct.ThrowIfCancellationRequested();
            File.Move(temp, path);
        }
        catch
        {
            try { if (File.Exists(temp)) File.Delete(temp); } catch (Exception ex) { Log.Warn("pdf temp: " + ex.Message); }
            throw;
        }
        finally
        {
            host.Close();
            web.Dispose();
        }
    }
}
