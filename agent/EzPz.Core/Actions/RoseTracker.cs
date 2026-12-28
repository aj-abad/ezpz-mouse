namespace EzPz.Actions;

/// <summary>
/// Turns pointer movement while a rose is open into a position in it and the option there. Movement is in
/// sensor counts at the mouse's DPI, y growing downwards. The position stays inside the rose: pushing past the edge
/// drags its reach along, so turning back towards the middle answers at once rather than after the overshoot.
/// </summary>
/// <remarks>
/// Within <see cref="CenterMm"/> of the middle nothing is highlighted, so a press can always be let go of
/// without running anything. Leaving a highlighted option takes a little more than reaching it, at the
/// middle and between neighbours, so a hand resting on a boundary doesn't flicker between the two.
/// Distances in millimetres are desk travel until <see cref="CountsToRim"/> is set, which stretches them all alike.
/// </remarks>
public sealed class RoseTracker
{
    /// <summary>Desk travel from the middle to the rose's edge.</summary>
    public const double RadiusMm = 12;

    /// <summary>Desk travel from the middle before an option is highlighted.</summary>
    public const double CenterMm = 3.6;

    /// <summary>Desk travel from the middle at which a highlighted folder opens: just short of the rim, where the position stops.</summary>
    public const double FolderMm = RadiusMm - 0.75;

    /// <summary>
    /// The least desk travel to the rim at the pointer's speed. At a high DPI the middle would otherwise be so small
    /// that the hand's shake during a click would leave it.
    /// </summary>
    private const double MinRimTravelMm = 3;

    private const double CenterHysteresisMm = 0.8;
    private const double AngleHysteresis = 6 * Math.PI / 180;

    private double _xMm, _yMm;
    private bool _stale;

    /// <summary>The sensor's resolution, which distances are converted with.</summary>
    public int Dpi { get; set; } = 1000;

    /// <summary>
    /// Sensor counts from the middle to the rim, so the rose speeds up with the DPI as the pointer does, or null
    /// for <see cref="RadiusMm"/> of desk travel at any DPI.
    /// </summary>
    public double? CountsToRim { get; set; }

    /// <summary>The highlighted option's index, or null in the middle.</summary>
    public int? Selected { get; private set; }

    /// <summary>Whether the position has left the middle at any point in this press.</summary>
    public bool LeftCenter { get; private set; }

    /// <summary>The position, -1 to 1 across the rose, y growing downwards.</summary>
    public double X => _xMm / RadiusMm;

    public double Y => _yMm / RadiusMm;

    /// <summary>Whether the position has been pushed out to the rim, where a highlighted folder opens.</summary>
    public bool AtRim => Math.Sqrt(_xMm * _xMm + _yMm * _yMm) >= FolderMm;

    /// <summary>How far the position is from the middle's edge to where a folder opens, 0 to 1.</summary>
    public double Reach => Math.Clamp((Math.Sqrt(_xMm * _xMm + _yMm * _yMm) - CenterMm) / (FolderMm - CenterMm), 0, 1);

    /// <summary>How many options the ring showing has.</summary>
    public int Count { get; private set; } = RoseMenu.MinItems;

    public void Reset(int count)
    {
        _xMm = _yMm = 0;
        Count = Math.Clamp(count, RoseMenu.MinItems, RoseMenu.MaxItems);
        Selected = null;
        LeftCenter = false;
        // As with gestures, the first raw report of a press carries movement from before it.
        _stale = true;
    }

    /// <summary>
    /// Starts again in the middle of another ring, as opening or leaving a folder does, keeping the next movement.
    /// </summary>
    /// <param name="leftCenter">Whether the press counts as having left the middle, so letting go isn't a click.</param>
    public void Enter(int count, bool leftCenter = true)
    {
        _xMm = _yMm = 0;
        Count = Math.Clamp(count, RoseMenu.MinItems, RoseMenu.MaxItems);
        Selected = null;
        LeftCenter = leftCenter;
    }

    /// <summary>Moves the position; returns whether <see cref="Selected"/> changed.</summary>
    public bool Add(int dx, int dy)
    {
        if (_stale)
        {
            _stale = false;
            return false;
        }
        double mmPerCount = CountsToRim is { } counts
            ? RadiusMm / Math.Max(counts, MinRimTravelMm / 25.4 * Dpi)
            : 25.4 / Dpi;
        _xMm += dx * mmPerCount;
        _yMm += dy * mmPerCount;
        double distance = Math.Sqrt(_xMm * _xMm + _yMm * _yMm);
        if (distance > RadiusMm)
        {
            _xMm *= RadiusMm / distance;
            _yMm *= RadiusMm / distance;
        }
        var before = Selected;
        Select();
        return Selected != before;
    }

    private void Select()
    {
        double distance = Math.Sqrt(_xMm * _xMm + _yMm * _yMm);
        if (distance < (Selected is null ? CenterMm : CenterMm - CenterHysteresisMm))
        {
            Selected = null;
            return;
        }
        LeftCenter = true;
        double width = 2 * Math.PI / Count;
        // Clockwise from straight up, with the first option centred on it.
        double angle = Math.Atan2(_xMm, -_yMm);
        if (Selected is { } current && Math.Abs(Wrap(angle - current * width)) < width / 2 + AngleHysteresis)
            return;
        double turned = (angle + width / 2) % (2 * Math.PI);
        if (turned < 0)
            turned += 2 * Math.PI;
        Selected = Math.Min(Count - 1, (int)(turned / width));
    }

    /// <summary>An angle brought into -π to π.</summary>
    private static double Wrap(double angle)
    {
        angle %= 2 * Math.PI;
        return angle > Math.PI ? angle - 2 * Math.PI : angle < -Math.PI ? angle + 2 * Math.PI : angle;
    }
}
