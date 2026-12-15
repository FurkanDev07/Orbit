using System.Diagnostics;
using System.Globalization;
using Microsoft.Web.WebView2.Core;

namespace Orbit;

internal static class Program
{
    private const string WebView2Page = "https://developer.microsoft.com/microsoft-edge/webview2/#download-section";

    [STAThread]
    private static void Main(string[] args)
    {
        CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("tr-TR");
        ApplicationConfiguration.Initialize();
        try
        {
            // Tek dosyalı dağıtımda yerel DLL'ler .NET'in açtığı dizindedir.
            var searchPaths = AppContext.GetData("NATIVE_DLL_SEARCH_DIRECTORIES") as string ?? "";
            foreach (string dir in searchPaths.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
                                                .Append(AppContext.BaseDirectory))
            {
                string native = Path.Combine(dir, "runtimes", "win-x64", "native");
                string loader = File.Exists(Path.Combine(native, "WebView2Loader.dll")) ? native : dir;
                if (!File.Exists(Path.Combine(loader, "WebView2Loader.dll"))) continue;
                CoreWebView2Environment.SetLoaderDllFolderPath(loader);
                break;
            }
            _ = CoreWebView2Environment.GetAvailableBrowserVersionString();
            using var form = new ViewerForm(args);
            Application.Run(form);
        }
        catch (WebView2RuntimeNotFoundException) { ShowRuntimeHelp(); }
        catch (Exception ex) { ShowError("Orbit başlatılamadı.", ex); }
    }

    internal static void ShowRuntimeHelp()
    {
        var result = MessageBox.Show(
            "Microsoft Edge WebView2 Runtime bulunamadı.\n\n" +
            "Evergreen Runtime'ı yükledikten sonra Orbit'i yeniden açın. " +
            "Microsoft'un resmi indirme sayfası açılsın mı?",
            "Orbit • WebView2 gerekiyor", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
        if (result != DialogResult.Yes) return;
        try { Process.Start(new ProcessStartInfo(WebView2Page) { UseShellExecute = true }); }
        catch { MessageBox.Show("İndirme adresi:\n" + WebView2Page, "Orbit"); }
    }

    internal static void ShowError(string message, Exception error) =>
        MessageBox.Show($"{message}\n\n{error.GetBaseException().Message}", "Orbit",
            MessageBoxButtons.OK, MessageBoxIcon.Error);
}
