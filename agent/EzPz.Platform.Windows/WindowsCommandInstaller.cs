using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32;
using EzPz.Platform;

namespace EzPz.Platform.Windows;

/// <summary>
/// Keeps the command in a folder of its own on the user's PATH. The app's folder won't do: the app is portable, so
/// that can be Downloads, and everything else in there would become a command too.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed partial class WindowsCommandInstaller : ICommandInstaller
{
    private const string EnvironmentKey = "Environment";
    private const string PathValue = "Path";

    private static readonly string Folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EzPz", "bin");
    private static readonly string Executable = Path.Combine(Folder, "ezpz.exe");
    private static readonly string Replaced = Executable + ".old";

    public void Install(byte[] executable)
    {
        Directory.CreateDirectory(Folder);
        TryDelete(Replaced);
        if (!File.Exists(Executable) || !File.ReadAllBytes(Executable).AsSpan().SequenceEqual(executable))
        {
            var incoming = Executable + ".new";
            File.WriteAllBytes(incoming, executable);
            // Windows won't overwrite an executable while it runs, but lets it be renamed.
            if (File.Exists(Executable))
                File.Move(Executable, Replaced, overwrite: true);
            File.Move(incoming, Executable);
        }
        ChangePath(entries => entries.Any(IsFolder) ? entries : [.. entries, Folder]);
    }

    public void Remove()
    {
        ChangePath(entries => entries.Where(e => !IsFolder(e)).ToArray());
        TryDelete(Executable);
        TryDelete(Replaced);
    }

    private static bool IsFolder(string entry) => string.Equals(
        Environment.ExpandEnvironmentVariables(entry).Trim().Trim('"').TrimEnd('\\'), Folder, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Edits the registry value itself. <see cref="Environment.SetEnvironmentVariable(string, string)"/> would store
    /// variables in other entries, such as %USERPROFILE%, expanded, and setx cuts a long PATH short.
    /// </summary>
    private static void ChangePath(Func<string[], string[]> change)
    {
        using var key = Registry.CurrentUser.CreateSubKey(EnvironmentKey);
        var kind = RegistryValueKind.ExpandString;
        var current = "";
        if (key.GetValue(PathValue, null, RegistryValueOptions.DoNotExpandEnvironmentNames) is { } value)
        {
            kind = key.GetValueKind(PathValue);
            current = value as string ?? throw new InvalidOperationException("The user PATH in the registry isn't text.");
        }
        var entries = current.Length == 0 ? [] : current.TrimEnd(';').Split(';');
        var next = change(entries);
        if (next.SequenceEqual(entries))
            return;
        key.SetValue(PathValue, string.Join(';', next), kind);
        // Has Explorer give the new PATH to the programs it starts from here on.
        SendMessageTimeoutW(Broadcast, SettingChange, 0, EnvironmentKey, AbortIfHung, 1000, out _);
    }

    /// <summary>One that's running can't be deleted; it's off the PATH by then, and the next install cleans it up.</summary>
    private static void TryDelete(string path)
    {
        try { File.Delete(path); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
    }

    private const nint Broadcast = 0xFFFF;
    private const uint SettingChange = 0x001A;
    private const uint AbortIfHung = 0x0002;

    [LibraryImport("user32.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static partial nint SendMessageTimeoutW(
        nint hwnd, uint message, nint wParam, string lParam, uint flags, uint timeoutMs, out nint result);
}
