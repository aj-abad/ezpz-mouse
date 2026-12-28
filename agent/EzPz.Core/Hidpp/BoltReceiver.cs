namespace EzPz.Hidpp;

/// <summary>
/// A Logi Bolt receiver's own side: which of the mice paired to it are in reach. It speaks HID++ 1.0 short reports,
/// while the mice are called over the long report collection beside it, by their pairing slot.
/// </summary>
public sealed class BoltReceiver : IAsyncDisposable
{
    public const ushort ProductId = 0xC548;

    private const byte ShortReportId = 0x10;
    private const int ShortReportLength = 7;
    private const byte Receiver = 0xFF;
    private const byte MaxSlot = 6;
    private const byte WriteRegister = 0x80, ReadRegister = 0x81;
    private const byte Unpaired = 0x40, LinkChanged = 0x41;
    private const byte NotificationsRegister = 0x00, ConnectionsRegister = 0x02;
    private const byte WirelessNotifications = 0x01;
    private const byte AnnounceDevices = 0x02;
    private const byte KindMask = 0x0F, MouseKind = 0x02, LinkDown = 0x40;
    private static readonly TimeSpan ReplyTimeout = TimeSpan.FromSeconds(1);

    private readonly Stream _stream;
    private readonly CancellationTokenSource _stop = new();
    private readonly Task _reader;
    private readonly object _gate = new();
    private readonly Dictionary<byte, ushort> _mice = [];
    private volatile TaskCompletionSource<byte[]>? _notifications;
    private volatile bool _gone;

    /// <summary>A mouse came in reach. Raised on the reading thread, as is <see cref="MouseLost"/>.</summary>
    public event Action? MouseFound;

    /// <summary>The mouse in this slot slept, switched to another computer or was unpaired, or the receiver was unplugged.</summary>
    public event Action<byte>? MouseLost;

    /// <param name="stream">The short report collection. The receiver owns it.</param>
    public BoltReceiver(Stream stream)
    {
        _stream = stream;
        _reader = Task.Run(ReadLoop);
    }

    /// <summary>The receiver was unplugged or stopped responding to reads, so it has to be opened again.</summary>
    public bool Gone => _gone;

    /// <summary>The mice in reach, by slot, each with the product ID it also has over Bluetooth.</summary>
    public IReadOnlyList<(byte Slot, ushort ProductId)> Mice
    {
        get
        {
            lock (_gate)
                return _mice.OrderBy(m => m.Key).Select(m => (m.Key, m.Value)).ToArray();
        }
    }

    public bool InReach(byte slot)
    {
        lock (_gate)
            return _mice.ContainsKey(slot);
    }

    /// <summary>Turns on link notifications and has the receiver announce every paired device, which arrive shortly after.</summary>
    public async Task AnnounceAsync(CancellationToken cancel = default)
    {
        var reply = new TaskCompletionSource<byte[]>(TaskCreationOptions.RunContinuationsAsynchronously);
        _notifications = reply;
        byte[] flags;
        try
        {
            await SendAsync(ReadRegister, NotificationsRegister, 0, 0, 0, cancel);
            flags = await reply.Task.WaitAsync(ReplyTimeout, cancel);
        }
        finally
        {
            _notifications = null;
        }
        // Options+ shares the receiver, so the flags it set stay.
        if ((flags[1] & WirelessNotifications) == 0)
            await SendAsync(WriteRegister, NotificationsRegister, flags[0], (byte)(flags[1] | WirelessNotifications), flags[2], cancel);
        await SendAsync(WriteRegister, ConnectionsRegister, AnnounceDevices, 0, 0, cancel);
    }

    private ValueTask SendAsync(byte command, byte register, byte p0, byte p1, byte p2, CancellationToken cancel) =>
        _stream.WriteAsync(new[] { ShortReportId, Receiver, command, register, p0, p1, p2 }, cancel);

    private async Task ReadLoop()
    {
        var buffer = new byte[64];
        try
        {
            while (!_stop.IsCancellationRequested)
            {
                int read = await _stream.ReadAsync(buffer, _stop.Token);
                if (read >= ShortReportLength && buffer[0] == ShortReportId)
                    Dispatch(buffer);
            }
        }
        catch (Exception) when (_stop.IsCancellationRequested)
        {
        }
        catch (Exception error)
        {
            _gone = true;
            _notifications?.TrySetException(new IOException("The Bolt receiver disconnected.", error));
            byte[] lost;
            lock (_gate)
            {
                lost = [.. _mice.Keys];
                _mice.Clear();
            }
            foreach (var slot in lost)
                MouseLost?.Invoke(slot);
        }
    }

    private void Dispatch(byte[] report)
    {
        byte slot = report[1], message = report[2];
        if (slot == Receiver)
        {
            if (message == ReadRegister && report[3] == NotificationsRegister)
                _notifications?.TrySetResult(report[4..ShortReportLength]);
            return;
        }
        if (slot is 0 or > MaxSlot || message is not (Unpaired or LinkChanged))
            return;

        bool inReach = message == LinkChanged && (report[4] & LinkDown) == 0 && (report[4] & KindMask) == MouseKind;
        bool changed;
        lock (_gate)
        {
            if (inReach)
            {
                changed = !_mice.ContainsKey(slot);
                _mice[slot] = (ushort)(report[5] | report[6] << 8);
            }
            else
            {
                changed = _mice.Remove(slot);
            }
        }
        if (!changed)
            return;
        if (inReach)
            MouseFound?.Invoke();
        else
            MouseLost?.Invoke(slot);
    }

    public async ValueTask DisposeAsync()
    {
        _stop.Cancel();
        await _stream.DisposeAsync();
        try { await _reader; } catch { }
        _stop.Dispose();
    }
}
