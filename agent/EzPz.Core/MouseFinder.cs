using EzPz.Hidpp;
using EzPz.Platform;

namespace EzPz;

public enum MouseConnection { Bluetooth, Bolt }

/// <summary>A way to reach a mouse: its own HID++ collection over Bluetooth, or a slot of a Bolt receiver's.</summary>
/// <param name="ProductId">The mouse's own, not its receiver's.</param>
/// <param name="Receiver">The receiver it's paired to, or null over Bluetooth. The link doesn't own it.</param>
public sealed record MouseLink(HidDeviceInfo Interface, byte DeviceIndex, ushort ProductId, BoltReceiver? Receiver = null)
{
    public MouseConnection Connection => Receiver is null ? MouseConnection.Bluetooth : MouseConnection.Bolt;
}

/// <summary>
/// Finds Logitech mice over Bluetooth and through Bolt receivers. Receivers stay open between searches, since a
/// receiver stays plugged in while its mice come and go, and only its notifications tell.
/// </summary>
public sealed class MouseFinder(IHidBackend hid) : IAsyncDisposable
{
    // Bluetooth Logitech devices expose HID++ long reports on this vendor collection.
    private const ushort BluetoothHidppUsagePage = 0xFF43;
    private const ushort BluetoothHidppLongUsage = 0x0202;
    private const ushort ReceiverHidppUsagePage = 0xFF00;
    private const ushort ReceiverHidppShortUsage = 0x0001;
    private const ushort ReceiverHidppLongUsage = 0x0002;

    // How long a receiver just opened gets to announce its devices.
    private static readonly TimeSpan AnnounceTime = TimeSpan.FromMilliseconds(300);
    // A receiver forgets that notifications are on when it loses power, which sleep can do without closing it.
    private static readonly TimeSpan AnnounceInterval = TimeSpan.FromSeconds(30);

    private sealed record OpenReceiver(BoltReceiver Receiver)
    {
        public DateTime AnnouncedAt { get; set; } = DateTime.UtcNow;
    }

    private readonly Dictionary<string, OpenReceiver> _receivers = [];
    private string? _problem;

    /// <summary>A mouse came in reach of a receiver, on a thread that must not be held up.</summary>
    public event Action? Found;

    /// <summary>A receiver couldn't be used, for logging. The same problem isn't reported again while it lasts.</summary>
    public event Action<string>? Failed;

    /// <summary>
    /// The mice that may be reachable. Bolt ones come first, as those are known to be in reach, while the system can
    /// go on listing a Bluetooth mouse that isn't. Calls mustn't overlap.
    /// </summary>
    public async Task<IReadOnlyList<MouseLink>> FindAsync(CancellationToken cancel = default)
    {
        var devices = hid.Enumerate(MxDevice.LogitechVendorId);
        var receivers = devices.Where(d => d.ProductId == BoltReceiver.ProductId
            && d.UsagePage == ReceiverHidppUsagePage && d.Usage == ReceiverHidppLongUsage).ToArray();

        foreach (var (path, open) in _receivers.ToArray())
        {
            if (open.Receiver.Gone || receivers.All(r => r.Path != path))
                await CloseAsync(path);
        }

        var links = new List<MouseLink>();
        string? problem = null;
        foreach (var device in receivers)
        {
            try
            {
                if (await ReceiverAsync(device, devices, cancel) is { } receiver)
                    links.AddRange(receiver.Mice.Select(m => new MouseLink(device, m.Slot, m.ProductId, receiver)));
            }
            catch (Exception error) when (error is IOException or TimeoutException or UnauthorizedAccessException or ObjectDisposedException)
            {
                problem = error.Message;
                await CloseAsync(device.Path);
            }
        }
        if (problem is not null && problem != _problem)
            Failed?.Invoke(problem);
        _problem = problem;

        links.AddRange(devices
            .Where(d => d.UsagePage == BluetoothHidppUsagePage && d.Usage == BluetoothHidppLongUsage)
            .Select(d => new MouseLink(d, HidppChannel.DirectDevice, d.ProductId)));
        return links;
    }

    private async Task<BoltReceiver?> ReceiverAsync(HidDeviceInfo device, IReadOnlyList<HidDeviceInfo> all, CancellationToken cancel)
    {
        if (_receivers.TryGetValue(device.Path, out var open))
        {
            if (open.Receiver.Mice.Count == 0 && DateTime.UtcNow - open.AnnouncedAt > AnnounceInterval)
            {
                open.AnnouncedAt = DateTime.UtcNow;
                await open.Receiver.AnnounceAsync(cancel);
            }
            return open.Receiver;
        }

        if (ControlOf(device, all) is not { } control)
            return null;
        var receiver = new BoltReceiver(hid.Open(control));
        _receivers[device.Path] = new OpenReceiver(receiver);
        await receiver.AnnounceAsync(cancel);
        await Task.Delay(AnnounceTime, cancel);
        receiver.MouseFound += () => Found?.Invoke();
        return receiver;
    }

    /// <summary>Opens a receiver for pairing, the first if there are several, or returns null without one. Mustn't overlap a search.</summary>
    public async Task<BoltPairing?> OpenPairingAsync(CancellationToken cancel = default)
    {
        // Opens the receivers, which turns on the notifications pairing needs.
        await FindAsync(cancel);
        var devices = hid.Enumerate(MxDevice.LogitechVendorId);
        if (devices.FirstOrDefault(d => _receivers.ContainsKey(d.Path)) is not { } device || ControlOf(device, devices) is not { } control)
            return null;
        var shortReports = hid.Open(control);
        try
        {
            return new BoltPairing(shortReports, hid.Open(device));
        }
        catch
        {
            await shortReports.DisposeAsync();
            throw;
        }
    }

    // The short report collection beside a receiver's long one.
    private static HidDeviceInfo? ControlOf(HidDeviceInfo receiver, IReadOnlyList<HidDeviceInfo> all) =>
        all.FirstOrDefault(d => d.Group == receiver.Group && d.UsagePage == ReceiverHidppUsagePage && d.Usage == ReceiverHidppShortUsage);

    private async Task CloseAsync(string path)
    {
        if (_receivers.Remove(path, out var open))
            await open.Receiver.DisposeAsync();
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var path in _receivers.Keys.ToArray())
            await CloseAsync(path);
    }
}
