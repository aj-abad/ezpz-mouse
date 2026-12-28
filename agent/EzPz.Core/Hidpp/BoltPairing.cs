using System.Globalization;
using System.Text;
using System.Threading.Channels;

namespace EzPz.Hidpp;

/// <summary>A device in pairing mode that a Bolt receiver has found.</summary>
public sealed record BoltCandidate(string Name, byte Kind, byte Authentication, byte[] Address)
{
    private const byte MouseKind = 0x02;

    public bool IsMouse => Kind == MouseKind;
}

/// <summary>
/// Pairs a mouse to a Bolt receiver: finds one in pairing mode, then has the receiver pair it once the user has
/// clicked the passkey on it. Logitech doesn't document these registers; the layouts are those Solaar found.
/// The receiver must have wireless notifications on, as <see cref="BoltReceiver.AnnounceAsync"/> leaves them.
/// </summary>
public sealed class BoltPairing : IAsyncDisposable
{
    public static readonly TimeSpan DiscoveryTime = TimeSpan.FromSeconds(30);

    private const byte ShortReportId = 0x10, LongReportId = 0x11;
    private const int ShortReportLength = 7, LongReportLength = 20;
    private const byte Receiver = 0xFF;
    private const byte WriteShort = 0x80, WriteLong = 0x82, Error = 0x8F;
    private const byte DiscoveryRegister = 0xC0, PairingRegister = 0xC1;
    private const byte StartDiscovery = 0x01, CancelDiscovery = 0x02;
    private const byte StartPairing = 0x01, CancelPairing = 0x02;
    private const byte PasskeyRequested = 0x4D, DeviceDiscovered = 0x4F, DiscoveryStatus = 0x53, PairingStatus = 0x54;
    private const byte Opened = 0x00, Paired = 0x02;
    private const byte TimedOut = 0x01;
    // The passkey's length in bits, which is the number of clicks a mouse takes.
    private const byte PasskeyBits = 10;
    // The receiver ends both steps itself; these only cover one that doesn't.
    private static readonly TimeSpan DiscoveryLimit = DiscoveryTime + TimeSpan.FromSeconds(5);
    private static readonly TimeSpan PairingLimit = TimeSpan.FromSeconds(90);

    private readonly Stream _short;
    private readonly Stream _long;
    private readonly CancellationTokenSource _stop = new();
    private readonly Task _readers;
    private readonly Channel<byte[]> _reports = Channel.CreateUnbounded<byte[]>(new UnboundedChannelOptions { SingleReader = true });

    /// <summary>Every report sent or received, for logging.</summary>
    public event Action<string>? Traced;

    /// <param name="shortReports">The receiver's short report collection. The pairing owns both streams.</param>
    /// <param name="longReports">The long report collection beside it.</param>
    public BoltPairing(Stream shortReports, Stream longReports)
    {
        _short = shortReports;
        _long = longReports;
        // Each takes only its own reports, since on a Mac both streams carry both.
        _readers = Task.WhenAll(
            Task.Run(() => ReadLoop(_short, ShortReportId, ShortReportLength)),
            Task.Run(() => ReadLoop(_long, LongReportId, LongReportLength)));
    }

    /// <summary>Looks for devices in pairing mode until one is chosen. Null if none was by the time the receiver stopped looking.</summary>
    /// <param name="choose">Called once for each device found; true pairs with it.</param>
    public async Task<BoltCandidate?> DiscoverAsync(Func<BoltCandidate, bool> choose, CancellationToken cancel = default)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        limit.CancelAfter(DiscoveryLimit);
        // A device is announced in two parts, its address and its name, which share a number.
        var addresses = new Dictionary<int, byte[]>();
        var names = new Dictionary<int, string>();
        var seen = new HashSet<string>();
        bool looking = true;
        try
        {
            await SendAsync(ShortReportId, WriteShort, DiscoveryRegister, [(byte)DiscoveryTime.TotalSeconds, StartDiscovery], cancel);
            while (true)
            {
                var report = await NextAsync(limit.Token, cancel);
                ThrowIfRefused(report, WriteShort, DiscoveryRegister);
                if (report[2] == DiscoveryStatus && report[3] != Opened)
                {
                    looking = false;
                    return report[4] is 0 or TimedOut
                        ? null
                        : throw new InvalidOperationException($"The receiver stopped looking (error {report[4]}).");
                }
                if (report[2] != DeviceDiscovered || report.Length < LongReportLength)
                    continue;

                int number = report[3] | report[4] << 8;
                if (report[5] == 0)
                    addresses[number] = report;
                else if (report[5] == 1)
                    names[number] = Encoding.UTF8.GetString(report, 7, Math.Min((int)report[6], LongReportLength - 7));
                if (!addresses.TryGetValue(number, out var found) || !names.TryGetValue(number, out var name))
                    continue;

                var candidate = new BoltCandidate(name, (byte)(found[7] & 0x0F), found[18], found[10..16]);
                if (!seen.Add(Convert.ToHexString(candidate.Address)) || !choose(candidate))
                    continue;
                // Starting to pair ends the search.
                looking = false;
                return candidate;
            }
        }
        finally
        {
            if (looking)
                await TrySendAsync(ShortReportId, WriteShort, DiscoveryRegister, [0, CancelDiscovery]);
        }
    }

    /// <summary>Pairs a mouse just found and returns its slot in the receiver.</summary>
    /// <param name="passkey">
    /// Called with the buttons to click on the mouse, true for right and false for left, to be followed by both at once.
    /// </param>
    public async Task<byte> PairAsync(BoltCandidate mouse, Action<IReadOnlyList<bool>> passkey, CancellationToken cancel = default)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        limit.CancelAfter(PairingLimit);
        bool pairing = true;
        try
        {
            // Slot 0 leaves the choice to the receiver.
            await SendAsync(LongReportId, WriteLong, PairingRegister,
                [StartPairing, 0, .. mouse.Address, mouse.Authentication, PasskeyBits], cancel);
            while (true)
            {
                var report = await NextAsync(limit.Token, cancel);
                ThrowIfRefused(report, WriteLong, PairingRegister);
                if (report[2] == PasskeyRequested && report.Length == LongReportLength)
                {
                    var digits = Encoding.ASCII.GetString(report, 4, 6);
                    if (!int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out int key) || key >> PasskeyBits != 0)
                        throw new InvalidOperationException("The receiver sent a passkey a mouse can't enter.");
                    passkey(Enumerable.Range(1, PasskeyBits).Select(i => (key >> PasskeyBits - i & 1) != 0).ToArray());
                }
                if (report[2] != PairingStatus || report[3] == Opened)
                    continue;

                pairing = false;
                if (report[3] == Paired && report[4] == 0 && report.Length == LongReportLength)
                    return report[11];
                throw new InvalidOperationException(report[4] == TimedOut
                    ? "Pairing timed out before the clicks were finished."
                    : "The mouse and the receiver couldn't pair. The clicks may not have matched.");
            }
        }
        finally
        {
            if (pairing)
                await TrySendAsync(LongReportId, WriteLong, PairingRegister, [CancelPairing]);
        }
    }

    private static void ThrowIfRefused(byte[] report, byte command, byte register)
    {
        if (report[2] != Error || report[3] != command || report[4] != register)
            return;
        throw new InvalidOperationException(report[5] switch
        {
            0x05 => "The receiver has no free slot; remove a device from it first.",
            0x07 => "The receiver is busy. Another app may be pairing with it.",
            var code => $"The receiver refused (error 0x{code:X2}).",
        });
    }

    private async Task<byte[]> NextAsync(CancellationToken limit, CancellationToken cancel)
    {
        try
        {
            return await _reports.Reader.ReadAsync(limit);
        }
        catch (OperationCanceledException) when (!cancel.IsCancellationRequested)
        {
            throw new TimeoutException("The receiver stopped answering.");
        }
        catch (ChannelClosedException error)
        {
            throw new IOException("The Bolt receiver disconnected.", error);
        }
    }

    private async Task SendAsync(byte reportId, byte command, byte register, byte[] values, CancellationToken cancel)
    {
        var report = new byte[reportId == ShortReportId ? ShortReportLength : LongReportLength];
        (report[0], report[1], report[2], report[3]) = (reportId, Receiver, command, register);
        values.CopyTo(report, 4);
        Traced?.Invoke($"> {Convert.ToHexString(report)}");
        await (reportId == ShortReportId ? _short : _long).WriteAsync(report, cancel);
    }

    // For cancelling, when what went wrong matters more than whether the receiver heard.
    private async Task TrySendAsync(byte reportId, byte command, byte register, byte[] values)
    {
        try { await SendAsync(reportId, command, register, values, CancellationToken.None); } catch { }
    }

    private async Task ReadLoop(Stream stream, byte reportId, int length)
    {
        var buffer = new byte[64];
        try
        {
            while (!_stop.IsCancellationRequested)
            {
                int read = await stream.ReadAsync(buffer, _stop.Token);
                if (read < length || buffer[0] != reportId || buffer[1] != Receiver)
                    continue;
                var report = buffer[..length];
                Traced?.Invoke($"< {Convert.ToHexString(report)}");
                _reports.Writer.TryWrite(report);
            }
        }
        catch (Exception error)
        {
            _reports.Writer.TryComplete(error);
        }
    }

    public async ValueTask DisposeAsync()
    {
        _stop.Cancel();
        await _short.DisposeAsync();
        await _long.DisposeAsync();
        await _readers;
        _stop.Dispose();
    }
}
