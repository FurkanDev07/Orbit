using System.Text.Json;
using System.Runtime.InteropServices;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace Orbit;

internal sealed class ViewerForm : Form
{
    private readonly WebView2 view;
    private string[] launchFiles;
    private bool fullScreen;
    private Rectangle normalBounds;
    private FormWindowState previousState;
    private bool failed;

    internal ViewerForm(string[] args)
    {
        launchFiles = args;
        Text = "Orbit — 3B Model Görüntüleyici";
        using var iconData = EmbeddedSite.Open("Orbit.ico");
        Icon = new Icon(iconData, 32, 32);
        BackColor = Color.FromArgb(25, 25, 25);
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1344, 816);
        MinimumSize = new Size(630, 410);

        view = new WebView2 { Dock = DockStyle.Fill, DefaultBackgroundColor = BackColor };
        Controls.Add(view);
    }

    [DllImport("dwmapi.dll", ExactSpelling = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 17763)) return;
        int on = 1;
        int darkTitleBar = OperatingSystem.IsWindowsVersionAtLeast(10, 0, 18985) ? 20 : 19;
        _ = DwmSetWindowAttribute(Handle, darkTitleBar, ref on, sizeof(int));
        if (OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000))
        {
            int title = 0x191919;
            _ = DwmSetWindowAttribute(Handle, 35, ref title, sizeof(int));
        }
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        var area = Screen.FromControl(this).WorkingArea;
        if (Width >= area.Width - 40 || Height >= area.Height - 40)
        {
            Size = new Size(area.Width * 9 / 10, area.Height * 9 / 10);
            CenterToScreen();
            WindowState = FormWindowState.Maximized;
        }
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        try
        {
            string profile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Orbit", "WebView2");
            Directory.CreateDirectory(profile);
            var options = new CoreWebView2EnvironmentOptions { Language = "tr-TR" };
            var env = await CoreWebView2Environment.CreateAsync(null, profile, options);
            if (IsDisposed) return;
            await view.EnsureCoreWebView2Async(env);
            if (IsDisposed) return;
            var core = view.CoreWebView2;
            try { view.AllowExternalDrop = true; } catch (NotImplementedException) { }
            core.DocumentTitleChanged += (_, _) =>
            {
                if (EmbeddedSite.IsViewer(core.Source) && core.DocumentTitle.Contains("Orbit"))
                    Text = core.DocumentTitle;
            };
            core.ContainsFullScreenElementChanged += (_, _) => SetFullScreen(core.ContainsFullScreenElement);
            core.ProcessFailed += (_, info) =>
            {
                if (info.ProcessFailedKind is CoreWebView2ProcessFailedKind.BrowserProcessExited
                    or CoreWebView2ProcessFailedKind.RenderProcessExited)
                    Fail("Görüntüleyici beklenmedik şekilde kapandı. Lütfen Orbit'i yeniden başlatın.");
            };
            core.DownloadStarting += SaveDownload;
            core.WebMessageReceived += OnMessage;
            core.NavigationCompleted += (_, result) =>
            {
                if (!result.IsSuccess)
                {
                    if (result.WebErrorStatus != CoreWebView2WebErrorStatus.OperationCanceled)
                        Fail("Gömülü görüntüleyici açılamadı: " + result.WebErrorStatus);
                    return;
                }
                view.Focus();
                if (launchFiles.Length == 0 || !EmbeddedSite.IsViewer(core.Source)) return;
                string[] files = launchFiles;
                launchFiles = [];
                try { ModelFiles.Open(core, files); }
                catch (Exception) { ReportOpenFailure(); }
            };
            await EmbeddedSite.StartAsync(core);
        }
        catch (Exception ex)
        {
            if (IsDisposed || Disposing) return;
            if (ex.GetBaseException() is WebView2RuntimeNotFoundException) Program.ShowRuntimeHelp();
            else Program.ShowError("Görüntüleyici açılamadı. WebView2 Runtime'ın güncel olduğundan emin olun.", ex);
            Close();
        }
    }

    private static readonly Desktop.DefaultApps Defaults = new("Orbit", "3B model ve animasyon görüntüleyici",
        ModelFiles.Associable);

    private async void OnMessage(object? sender, CoreWebView2WebMessageReceivedEventArgs msg)
    {
        if (failed || IsDisposed || Disposing || !EmbeddedSite.IsViewer(msg.Source)) return;
        string action = msg.WebMessageAsJson;
        if (action == "\"file-error\"") { ReportOpenFailure(); return; }
        if (action is not ("\"defaults\"" or "\"setDefaults\"")) return;
        try
        {
            var state = await Defaults.QueryAsync(configure: action == "\"setDefaults\"");
            if (failed || IsDisposed || Disposing) return;
            var core = view.CoreWebView2;
            if (core != null && EmbeddedSite.IsViewer(core.Source))
                core.PostWebMessageAsJson(JsonSerializer.Serialize(new { kind = "defaults", state }, JsonSerializerOptions.Web));
        }
        catch (Exception ex) when (ex is InvalidOperationException or COMException)
        {
            // Kapanan pencereye sonuç gönderilmez. Arayüzde bekleme süreyle sınırlı.
        }
    }

    private void Fail(string text)
    {
        if (failed || IsDisposed || Disposing) return;
        failed = true;
        BeginInvoke(() =>
        {
            MessageBox.Show(this, text, "Orbit", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Close();
        });
    }

    private void ReportOpenFailure() => BeginInvoke(() =>
        MessageBox.Show(this, "Dosya doğrudan açılamadı. Modeli pencereye sürükleyin veya “Model aç” ile seçin.",
            "Orbit", MessageBoxButtons.OK, MessageBoxIcon.Information));

    private void SetFullScreen(bool enabled)
    {
        if (enabled == fullScreen || IsDisposed) return;
        fullScreen = enabled;
        SuspendLayout();
        try
        {
            if (enabled)
            {
                previousState = WindowState;
                normalBounds = previousState == FormWindowState.Normal ? Bounds : RestoreBounds;
                var monitor = Screen.FromControl(this).Bounds;
                WindowState = FormWindowState.Normal;
                FormBorderStyle = FormBorderStyle.None;
                Bounds = monitor;
            }
            else
            {
                FormBorderStyle = FormBorderStyle.Sizable;
                Bounds = normalBounds;
                WindowState = previousState;
            }
        }
        finally { ResumeLayout(true); }
    }

    private async void SaveDownload(object? sender, CoreWebView2DownloadStartingEventArgs e)
    {
        // Sayfa yalnızca kendi oluşturduğu PNG ve örnek GLB dosyalarını kaydedebilir.
        string name = Path.GetFileName(e.ResultFilePath);
        string ext = Path.GetExtension(name).ToLowerInvariant();
        e.Handled = true;
        if (!EmbeddedSite.IsViewer(view.CoreWebView2.Source) || (ext != ".png" && ext != ".glb"))
        {
            e.Cancel = true;
            return;
        }

        using var deferral = e.GetDeferral();
        // WebView2 olayının içinde modal bir pencere açmadan önce UI döngüsüne dön.
        await Task.Yield();
        try
        {
            if (IsDisposed || Disposing) { e.Cancel = true; return; }
            bool image = ext == ".png";
            using var dialog = new SaveFileDialog
            {
                Title = image ? "Görüntüyü kaydet" : "Örnek modeli kaydet",
                FileName = name,
                Filter = image ? "PNG görüntüsü (*.png)|*.png" : "GLB modeli (*.glb)|*.glb",
                DefaultExt = ext[1..],
                AddExtension = true,
                OverwritePrompt = true,
                RestoreDirectory = true
            };
            if (dialog.ShowDialog(this) != DialogResult.OK) { e.Cancel = true; return; }
            if (!string.Equals(Path.GetExtension(dialog.FileName), ext, StringComparison.OrdinalIgnoreCase))
            {
                e.Cancel = true;
                MessageBox.Show(this, "Dosya adı " + ext + " uzantısıyla bitmelidir.", "Orbit");
                return;
            }
            e.ResultFilePath = dialog.FileName;
        }
        catch (Exception ex)
        {
            if (IsDisposed || Disposing) return;
            e.Cancel = true;
            Program.ShowError("Dosya kaydedilemedi.", ex);
        }
    }
}
