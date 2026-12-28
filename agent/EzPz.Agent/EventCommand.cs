using System.Text.Json;

namespace EzPz.Agent;

/// <summary>Sends a haptic event from the command line, for <c>ezpz event</c> and <c>ezPz.exe --event</c>.</summary>
public static class EventCommand
{
    /// <summary>
    /// Stays silent and returns 0 whatever happens to the event, so an app sending one never sees an error, unless
    /// <c>--strict</c> asks for them. Never returns 2, which a Claude Code hook takes as "keep working".
    /// </summary>
    public static async Task<int> RunAsync(string[] args, string usage)
    {
        bool strict = args.Contains("--strict");
        if (args.Where(a => a != "--strict").ToArray() is not [var id])
        {
            Console.Error.WriteLine(usage);
            return 1;
        }
        var problem = await SendAsync(id);
        if (!strict || problem is null)
            return 0;
        Console.Error.WriteLine(problem);
        return 1;
    }

    /// <returns>Why the event didn't play, or null if it did.</returns>
    private static async Task<string?> SendAsync(string id)
    {
        try
        {
            var (error, result) = await AgentClient.CallForResultAsync(
                "triggerHapticEvent", $$"""{"event":"{{JsonEncodedText.Encode(id)}}"}""",
                connectTimeoutMs: 500, replyTimeout: TimeSpan.FromSeconds(3));
            return error ?? result switch
            {
                "\"played\"" => null,
                "\"unknown\"" => $"There's no haptic event '{id}'.",
                "\"disconnected\"" => "The mouse isn't connected.",
                "\"off\"" => "Haptic feedback is off.",
                _ => $"The ezPz agent gave an unexpected reply: {result}",
            };
        }
        catch (TimeoutException)
        {
            return "ezPz isn't running.";
        }
        catch (Exception error)
        {
            return $"ezPz didn't reply: {error.Message}";
        }
    }
}
