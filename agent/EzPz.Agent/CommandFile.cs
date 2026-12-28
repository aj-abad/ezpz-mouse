namespace EzPz.Agent;

/// <summary>The <c>ezpz</c> command, where the build folded it into the executable.</summary>
public static class CommandFile
{
    private const string Resource = "command/ezpz.exe";

    public static bool Exists { get; } = typeof(CommandFile).Assembly.GetManifestResourceInfo(Resource) is not null;

    public static byte[] Read()
    {
        using var source = typeof(CommandFile).Assembly.GetManifestResourceStream(Resource)
            ?? throw new InvalidOperationException("This build doesn't include the ezpz command.");
        var bytes = new byte[source.Length];
        source.ReadExactly(bytes);
        return bytes;
    }
}
