using Microsoft.Web.WebView2.Core;

namespace Orbit;

// Yerel bir HTTP sunucusu çalıştırılmaz. İstek, ağ katmanına gitmeden önce
// derlenmiş uygulamadaki kaynak akışıyla yanıtlanır.
internal static class EmbeddedSite
{
    private const string Page = "https://orbit.invalid/index.html";
    private const string Headers =
        "Content-Type: text/html; charset=utf-8\r\n" +
        "Cache-Control: no-store\r\n" +
        "X-Content-Type-Options: nosniff\r\n" +
        "Content-Security-Policy: default-src 'none'; base-uri 'none'; form-action 'none'; " +
        "script-src 'unsafe-inline' 'wasm-unsafe-eval'; style-src 'unsafe-inline'; " +
        "img-src data: blob:; font-src data:; connect-src data: blob:; worker-src blob:; " +
        "frame-ancestors 'none'\r\n";

    internal static Stream Open(string name) =>
        typeof(EmbeddedSite).Assembly.GetManifestResourceStream("Orbit." + name)
        ?? throw new InvalidDataException("Gömülü kaynak bulunamadı: " + name);

    internal static bool IsViewer(string uri) => string.Equals(uri, Page, StringComparison.Ordinal);

    internal static async Task StartAsync(CoreWebView2 core)
    {
        var settings = core.Settings;
        settings.AreHostObjectsAllowed = false;
        settings.AreBrowserAcceleratorKeysEnabled = false;
        settings.AreDefaultContextMenusEnabled = false;
        settings.AreDevToolsEnabled = false;
        settings.IsStatusBarEnabled = false;
        settings.IsZoomControlEnabled = false;
        settings.IsBuiltInErrorPageEnabled = false;
        settings.IsWebMessageEnabled = true;
        try
        {
            settings.IsPinchZoomEnabled = false;
            settings.IsSwipeNavigationEnabled = false;
        }
        catch (NotImplementedException) { /* Eski WebView2 sürümü. */ }

        core.NewWindowRequested += (_, e) => e.Handled = true;
        core.NavigationStarting += (_, e) => e.Cancel = !IsViewer(e.Uri);
        core.PermissionRequested += (_, e) => e.State = CoreWebView2PermissionState.Deny;
        core.WebResourceRequested += (_, e) =>
        {
            if (IsViewer(e.Request.Uri) && e.Request.Method == "GET" &&
                e.ResourceContext == CoreWebView2WebResourceContext.Document)
            {
                // WebView2 yanıtı olaydan sonra okur; bu akışı burada kapatma.
                e.Response = core.Environment.CreateWebResourceResponse(Open("index.html"), 200, "OK", Headers);
            }
            else
            {
                e.Response = core.Environment.CreateWebResourceResponse(Stream.Null, 403, "Forbidden", "");
            }
        };
        foreach (var pattern in new[] { "https://*", "http://*" })
        {
            try
            {
                core.AddWebResourceRequestedFilter(pattern, CoreWebView2WebResourceContext.All,
                    CoreWebView2WebResourceRequestSourceKinds.All);
            }
            catch (NotImplementedException)
            {
                // Çerçeve yüklenmediği için eski iki parametreli API de yeterlidir.
                core.AddWebResourceRequestedFilter(pattern, CoreWebView2WebResourceContext.All);
            }
        }
        using var script = new StreamReader(Open("Desktop.js"));
        await core.AddScriptToExecuteOnDocumentCreatedAsync(script.ReadToEnd());
        core.Navigate(Page);
    }
}
