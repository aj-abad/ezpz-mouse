using System.Reflection;
using System.Runtime.InteropServices;

namespace EzPz.Agent.Ui;

/// <summary>
/// The page and the webview's native libraries, when the build folded them into the executable (<c>-p:Portable=true</c>),
/// so the agent is one file. Native libraries can only be loaded from disk, so they are written out once per build.
/// </summary>
public static class EmbeddedSite
{
    private static readonly Assembly Self = typeof(EmbeddedSite).Assembly;

    public static bool HasPage { get; } = Self.GetManifestResourceInfo("ui/index.html") is not null;

    /// <summary>A file of the page, by its path under the site's root, or null.</summary>
    public static Stream? OpenPage(string path) => Self.GetManifestResourceStream("ui/" + path.Replace('\\', '/'));

    /// <summary>Writes out and loads the embedded native libraries; a no-op when there are none.</summary>
    public static void LoadNatives()
    {
        if (!OperatingSystem.IsWindows() || Self.GetManifestResourceInfo("native/Photino.Native.dll") is null)
            return;
        // Keyed by the build, so an updated portable copy doesn't meet its predecessor's libraries.
        var folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EzPz", "native", (AgentBuild.Hash ?? "unknown")[..12]);
        Directory.CreateDirectory(folder);
        // The loader dependency first, so Photino.Native finds it already loaded.
        foreach (var name in new[] { "WebView2Loader.dll", "Photino.Native.dll" })
        {
            var path = Path.Combine(folder, name);
            using (var source = Self.GetManifestResourceStream("native/" + name)!)
            {
                if (!File.Exists(path) || new FileInfo(path).Length != source.Length)
                {
                    try
                    {
                        using var target = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read);
                        source.CopyTo(target);
                    }
                    // Another copy of this build is running and has the file loaded; it is the same file.
                    catch (IOException) when (File.Exists(path)) { }
                }
            }
            NativeLibrary.Load(path);
        }
    }
}
