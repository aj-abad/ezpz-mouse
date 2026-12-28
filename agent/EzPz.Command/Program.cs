using System.Text.Json;
using EzPz.Agent;

const string Usage = """
    Usage:
      ezpz event <id> [--strict]   Play a haptic event. Silent unless --strict, which reports why one didn't play
      ezpz events                  List the haptic events
    """;

switch (args)
{
    case ["event", .. var rest]:
        return await EventCommand.RunAsync(rest, Usage);
    case ["events"]:
        return await ListAsync();
    case [] or ["help"] or ["--help"] or ["-h"]:
        Console.WriteLine(Usage);
        return 0;
    default:
        Console.Error.WriteLine(Usage);
        return 1;
}

static async Task<int> ListAsync()
{
    try
    {
        var (error, result) = await AgentClient.CallForResultAsync(
            "getState", "{}", connectTimeoutMs: 2000, replyTimeout: TimeSpan.FromSeconds(5));
        if (error is not null)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
        using var state = JsonDocument.Parse(result!, Protocol.Document);
        if (!state.RootElement.TryGetProperty("hapticEvents", out var events))
        {
            Console.Error.WriteLine("The ezPz that's running is too old for haptic events.");
            return 1;
        }
        var rows = events.EnumerateArray()
            .Select(e => (Id: e.GetProperty("id").GetString()!, Waveform: e.GetProperty("waveform").GetString()!))
            .OrderBy(e => e.Id, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        int width = rows.Select(r => r.Id.Length).DefaultIfEmpty().Max();
        foreach (var (id, waveform) in rows)
            Console.WriteLine($"{id.PadRight(width)}  {waveform}");
        return 0;
    }
    catch (TimeoutException)
    {
        Console.Error.WriteLine("ezPz isn't running.");
    }
    catch (Exception error) when (error is IOException or OperationCanceledException or UnauthorizedAccessException or JsonException)
    {
        Console.Error.WriteLine($"ezPz didn't reply: {error.Message}");
    }
    return 1;
}
