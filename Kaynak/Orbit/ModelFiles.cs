using Microsoft.Web.WebView2.Core;

namespace Orbit;

// Gezginde “Birlikte aç” veya Orbit.exe üzerine bırakılan dosyalar.
// Web sayfası dosya yolu gönderemez; dizin ya da yazma izni verilmez.
internal static class ModelFiles
{
    private static readonly HashSet<string> Models = new(StringComparer.OrdinalIgnoreCase)
        { ".glb", ".gltf", ".fbx", ".obj", ".stl", ".ply", ".dae", ".vrm", ".zip" };
    // Bir ZIP her zaman 3B model değildir. Arşivler yine uygulama içinden açılabilir.
    internal static IEnumerable<string> Associable => Models.Where(ext => ext != ".zip");
    private static readonly HashSet<string> Resources = new(StringComparer.OrdinalIgnoreCase)
        { ".mtl", ".bin", ".dat", ".png", ".webp", ".jpg", ".jpeg", ".gif", ".bmp", ".avif", ".tga", ".dds", ".ktx2" };

    internal static void Open(CoreWebView2 core, string[] args)
    {
        var handles = new List<object>();
        bool hasModel = false;
        foreach (string arg in args)
        {
            string path = Path.GetFullPath(arg);
            string ext = Path.GetExtension(path);
            if (path.StartsWith(@"\\", StringComparison.Ordinal) ||
                (!Models.Contains(ext) && !Resources.Contains(ext)) || !File.Exists(path)) continue;
            hasModel |= Models.Contains(ext);
            handles.Add(core.Environment.CreateWebFileSystemFileHandle(path, CoreWebView2FileSystemHandlePermission.ReadOnly));
        }
        if (!hasModel) throw new InvalidDataException("Desteklenen bir model bulunamadı.");
        if (EmbeddedSite.IsViewer(core.Source)) core.PostWebMessageAsJson("\"open\"", handles);
    }
}
