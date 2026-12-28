namespace EzPz.Agent;

/// <summary>A name other apps send to play a waveform.</summary>
/// <param name="Id">What apps send. Unique ignoring case.</param>
/// <param name="Folder">The ID of the folder the app lists it in, or null. Apps never see it, so moving an event breaks nothing.</param>
public sealed record HapticEvent(string Id, string Waveform, string? Folder = null)
{
    public const int MaxIdLength = 80;

    /// <summary>Whether it can be typed in any shell without quotes.</summary>
    public static bool IsId(string? id) =>
        id is { Length: > 0 and <= MaxIdLength } && char.IsAsciiLetterOrDigit(id[0])
        && id.All(c => c is '.' or '-' or '_' or ':' || char.IsAsciiLetterOrDigit(c));

    public bool Is(string? id) => string.Equals(Id, id, StringComparison.OrdinalIgnoreCase);
}

public sealed record HapticFolder(string Id, string Name);
