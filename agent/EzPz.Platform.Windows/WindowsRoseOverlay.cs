using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using EzPz.Svg;

namespace EzPz.Platform.Windows;

/// <summary>
/// The rose as an acrylic dial around the pointer, icons in its ring and the highlighted option's name in its middle:
/// a layered, click-through, topmost window on a thread of its own, drawn with GDI+ into a premultiplied bitmap. The thread starts with the first rose. Calls only store the latest view and wake the
/// thread, so a burst of movement draws once.
/// </summary>
[SupportedOSPlatform("windows")]
internal sealed unsafe partial class WindowsRoseOverlay : IRoseOverlay
{
    private const float SizeDip = 320;
    private const float RadiusDip = 124, HubDip = 54;
    private const float IconRingDip = 88, IconDip = 20;
    private const float LineDip = 16;

    // Pointer travel to the rim. It's more than the dial's radius, so a small dial doesn't make for a twitchy one.
    private const float RimDip = 180;

    // WinUI's "faster" and "fast" durations.
    private const int FadeInMs = 83;
    private const int GrowMs = 167;
    private const float GrowFrom = 0.92f;

    private const string CancelGlyph = "\uE711", BackGlyph = "\uE72B", FolderGlyph = "\uE8B7";

    private const uint WmApp = 0x8000 + 1;
    private const uint WmTimer = 0x0113;
    private const nint FadeTimer = 1;

    // The window procedure is a static function pointer, so it finds the overlay here; the agent has just one.
    private static WindowsRoseOverlay? s_overlay;

    private readonly object _lock = new();
    private RoseView? _pending;
    private bool _posted;
    private Thread? _thread;
    private nint _hwnd;

    // The thread's own.
    private bool _visible;
    private long _shownAt, _levelAt, _frameAt;
    private int _x, _y, _size;
    private float _scale = 1;
    private nint _memoryDc, _dib, _bits;
    private nint _bitmap, _graphics;
    private nint _font, _glyphFont, _iconFont, _format;
    private bool _animate;
    private FluentTheme? _theme;
    private RoseView? _level;
    // How far each option's highlight has faded in, 0 to 1, and the hub's after them.
    private float[] _lit = [];
    // The acrylic disc and its shadow, painted once as the rose opens and drawn under every frame.
    private uint* _platePixels;
    private nint _plate;
    private nint _backdropDc, _backdropDib;
    private uint* _backdropPixels;
    private readonly Dictionary<string, IReadOnlyList<PathFigure>?> _icons = [];

    /// <summary>
    /// From the DPI scale and the pointer speed slider. "Enhance pointer precision" isn't followed: its curve
    /// depends on how fast the hand moves.
    /// </summary>
    public double? CountsToRim
    {
        get
        {
            // The agent's process sees every monitor at 96 DPI unless the thread asks otherwise.
            nint context = Native.SetThreadDpiAwarenessContext(Native.PerMonitorAwareV2);
            try
            {
                Native.GetCursorPos(out var cursor);
                float scale = ScaleOf(Native.MonitorFromPoint(cursor, Native.MonitorNearest));
                int speed;
                if (!Native.SystemParametersInfoW(Native.GetMouseSpeed, 0, &speed, 0))
                    speed = 10;
                return RimDip * scale / PixelsPerCount(speed);
            }
            finally
            {
                if (context != 0)
                    Native.SetThreadDpiAwarenessContext(context);
            }
        }
    }

    /// <summary>What Windows multiplies counts by at each step of the pointer speed slider, 1 to 20, with 10 the default.</summary>
    private static double PixelsPerCount(int speed) => speed switch
    {
        <= 1 => 1 / 32d,
        2 => 1 / 16d,
        <= 10 => (speed - 2) / 8d,
        _ => 1 + (Math.Min(speed, 20) - 10) / 4d,
    };

    private static float ScaleOf(nint monitor) => Native.GetDpiForMonitor(monitor, 0, out uint dpi, out _) == 0 ? dpi / 96f : 1;

    public void Show(RoseView view) => Post(view);

    public void Hide() => Post(null);

    private void Post(RoseView? view)
    {
        lock (_lock)
        {
            _pending = view;
            if (_thread is null)
            {
                if (view is null)
                    return;
                _thread = new Thread(Run) { IsBackground = true, Name = "Radial menu overlay" };
                _thread.Start();
                return;
            }
            if (_hwnd == 0 || _posted)
                return;
            _posted = true;
        }
        Native.PostMessageW(_hwnd, WmApp, 0, 0);
    }

    private void Run()
    {
        // Pixels, not the 96 DPI the agent's process is scaled to, so the rose is sharp on every monitor.
        Native.SetThreadDpiAwarenessContext(Native.PerMonitorAwareV2);
        s_overlay = this;
        var input = new Gdip.StartupInput { Version = 1 };
        if (Gdip.GdiplusStartup(out _, &input, 0) != 0)
            return;
        CreateTextResources();

        nint module = Native.GetModuleHandleW(null);
        fixed (char* name = "EzPzRose")
        {
            var windowClass = new Native.WindowClass
            {
                Size = (uint)sizeof(Native.WindowClass),
                WindowProc = (nint)(delegate* unmanaged<nint, uint, nint, nint, nint>)&WindowProc,
                Instance = module,
                ClassName = (nint)name,
            };
            Native.RegisterClassExW(&windowClass);
            nint hwnd = Native.CreateWindowExW(
                Native.ExLayered | Native.ExTransparent | Native.ExTopmost | Native.ExToolWindow | Native.ExNoActivate,
                name, name, Native.Popup, 0, 0, 1, 1, 0, 0, module, 0);
            lock (_lock)
            {
                _hwnd = hwnd;
                _posted = true;
            }
            if (hwnd == 0)
                return;
        }
        Native.PostMessageW(_hwnd, WmApp, 0, 0);
        while (Native.GetMessageW(out var message, 0, 0, 0) > 0)
            Native.DispatchMessageW(&message);
    }

    [UnmanagedCallersOnly]
    private static nint WindowProc(nint hwnd, uint message, nint wParam, nint lParam)
    {
        if ((message == WmApp || (message == WmTimer && wParam == FadeTimer)) && s_overlay is { } overlay)
        {
            try
            {
                overlay.Render();
            }
            catch
            {
                // An exception can't cross into Windows; the next view draws again.
            }
            return 0;
        }
        return Native.DefWindowProcW(hwnd, message, wParam, lParam);
    }

    private void Render()
    {
        RoseView? view;
        lock (_lock)
        {
            view = _pending;
            _posted = false;
        }
        if (view is null)
        {
            if (_visible)
            {
                // No exit animation: the chosen action has already run, and a screenshot would catch the rose fading.
                Native.KillTimer(_hwnd, FadeTimer);
                Native.ShowWindow(_hwnd, Native.Hidden);
                _visible = false;
            }
            return;
        }
        if (!_visible)
            Place();
        if (!_visible || _level is not { } level || level.Folder != view.Folder || !level.Slots.SequenceEqual(view.Slots))
            Arrange(view);

        long now = Environment.TickCount64;
        byte alpha = _animate ? (byte)Math.Clamp((now - _shownAt) * 255 / FadeInMs, 0, 255) : (byte)255;
        long elapsed = _animate ? now - _levelAt : GrowMs;
        bool settled = FadeHighlights(view, now);
        // Fluent's curve for things entering, cubic-bezier(0, 0, 0, 1), solved for its parameter.
        float u = MathF.Cbrt(Math.Clamp(elapsed / (float)GrowMs, 0, 1));
        float grown = GrowFrom + (1 - GrowFrom) * u * u * (3 - 2 * u);

        Gdip.GdipGraphicsClear(_graphics, 0);
        Gdip.GdipResetWorldTransform(_graphics);
        if (elapsed < GrowMs)
        {
            float shift = _size / 2f * (1 - grown);
            Gdip.GdipTranslateWorldTransform(_graphics, shift, shift, 0);
            Gdip.GdipScaleWorldTransform(_graphics, grown, grown, 0);
        }
        Draw(view);

        if (elapsed < GrowMs || !settled)
            Native.SetTimer(_hwnd, FadeTimer, 10, 0);
        else
            Native.KillTimer(_hwnd, FadeTimer);

        nint screen = Native.GetDC(0);
        var position = new Native.Point(_x, _y);
        var size = new Native.Size(_size, _size);
        var origin = new Native.Point(0, 0);
        var blend = new Native.Blend { Operation = 0, ConstantAlpha = alpha, AlphaFormat = 1 };
        Native.UpdateLayeredWindow(_hwnd, screen, &position, &size, _memoryDc, &origin, 0, &blend, Native.UpdateAlpha);
        Native.ReleaseDC(0, screen);

        if (!_visible)
        {
            Native.ShowWindow(_hwnd, Native.ShowNoActivate);
            Native.SetWindowPos(_hwnd, Native.Topmost, 0, 0, 0, 0, Native.NoMove | Native.NoSize | Native.NoActivate);
            _visible = true;
        }
    }

    /// <summary>Centres the rose on the pointer, kept on its monitor, and sizes it for that monitor's DPI.</summary>
    private void Place()
    {
        Native.GetCursorPos(out var cursor);
        nint monitor = Native.MonitorFromPoint(cursor, Native.MonitorNearest);
        float scale = ScaleOf(monitor);
        var info = new Native.MonitorInfo { Size = (uint)sizeof(Native.MonitorInfo) };
        Native.GetMonitorInfoW(monitor, &info);
        int size = (int)MathF.Ceiling(SizeDip * scale);
        if (size != _size || scale != _scale)
        {
            _scale = scale;
            Allocate(size);
        }
        var area = info.Monitor;
        _x = Math.Clamp(cursor.X - size / 2, area.Left, Math.Max(area.Left, area.Right - size));
        _y = Math.Clamp(cursor.Y - size / 2, area.Top, Math.Max(area.Top, area.Bottom - size));
        _theme = FluentTheme.Read();
        AcrylicDisc.Paint(_platePixels, _size, RadiusDip * _scale, _scale, _theme, _theme.Transparency ? CaptureBackdrop(_theme) : null);
        int animate;
        _animate = !Native.SystemParametersInfoW(Native.GetClientAreaAnimation, 0, &animate, 0) || animate != 0;
        _shownAt = Environment.TickCount64;
    }

    /// <summary>Starts on a ring of options, the rose's own or a folder's, with nothing highlighted yet.</summary>
    private void Arrange(RoseView view)
    {
        _lit = new float[view.Slots.Count + 1];
        _level = view;
        _levelAt = _frameAt = Environment.TickCount64;
    }

    /// <summary>Moves every highlight towards where it belongs; returns whether they're all there.</summary>
    private bool FadeHighlights(RoseView view, long now)
    {
        float step = _animate ? (now - _frameAt) / (float)FadeInMs : 1;
        _frameAt = now;
        int target = view.Selected ?? _lit.Length - 1;
        bool settled = true;
        for (int i = 0; i < _lit.Length; i++)
        {
            float to = i == target ? 1 : 0;
            _lit[i] = Math.Clamp(to, _lit[i] - step, _lit[i] + step);
            settled &= _lit[i] == to;
        }
        return settled;
    }

    /// <summary>
    /// The screen where the rose is about to show, as acrylic, or null if it can't be read. It's taken once, while
    /// the rose is hidden, so what moves behind an open rose doesn't move in it.
    /// </summary>
    private System.Numerics.Vector3[]? CaptureBackdrop(FluentTheme theme)
    {
        const int side = AcrylicDisc.BackdropSize;
        if (_backdropDc == 0)
        {
            _backdropDc = Native.CreateCompatibleDC(0);
            _backdropDib = CreateDib(_backdropDc, side, out nint bits);
            _backdropPixels = (uint*)bits;
            Native.SelectObject(_backdropDc, _backdropDib);
            Native.SetStretchBltMode(_backdropDc, Native.Halftone);
        }
        if (_backdropPixels == null)
            return null;
        nint screen = Native.GetDC(0);
        bool copied = Native.StretchBlt(_backdropDc, 0, 0, side, side, screen, _x, _y, _size, _size, Native.SourceCopy);
        Native.ReleaseDC(0, screen);
        // GDI batches its calls, so the pixels aren't sure to be there until it's flushed.
        Native.GdiFlush();
        return copied ? AcrylicDisc.Backdrop(_backdropPixels, theme) : null;
    }

    private static nint CreateDib(nint dc, int size, out nint bits)
    {
        var header = new Native.BitmapInfoHeader
        {
            Size = (uint)sizeof(Native.BitmapInfoHeader),
            Width = size,
            // Negative for rows top to bottom, the order GDI+ writes them in.
            Height = -size,
            Planes = 1,
            BitCount = 32,
        };
        nint pixels;
        nint dib = Native.CreateDIBSection(dc, &header, 0, &pixels, 0, 0);
        bits = pixels;
        return dib;
    }

    private void Allocate(int size)
    {
        if (_graphics != 0)
            Gdip.GdipDeleteGraphics(_graphics);
        if (_bitmap != 0)
            Gdip.GdipDisposeImage(_bitmap);
        if (_dib != 0)
            Native.DeleteObject(_dib);
        if (_memoryDc == 0)
            _memoryDc = Native.CreateCompatibleDC(0);

        _dib = CreateDib(_memoryDc, size, out _bits);
        Native.SelectObject(_memoryDc, _dib);
        Gdip.GdipCreateBitmapFromScan0(size, size, size * 4, Gdip.PixelFormat32bppPArgb, (byte*)_bits, out _bitmap);
        if (_plate != 0)
            Gdip.GdipDisposeImage(_plate);
        _platePixels = (uint*)NativeMemory.Realloc(_platePixels, (nuint)size * (nuint)size * 4);
        Gdip.GdipCreateBitmapFromScan0(size, size, size * 4, Gdip.PixelFormat32bppPArgb, (byte*)_platePixels, out _plate);
        Gdip.GdipGetImageGraphicsContext(_bitmap, out _graphics);
        Gdip.GdipSetSmoothingMode(_graphics, Gdip.SmoothingAntiAlias);
        Gdip.GdipSetPixelOffsetMode(_graphics, Gdip.PixelOffsetHighQuality);
        Gdip.GdipSetTextRenderingHint(_graphics, Gdip.TextAntiAliasGridFit);
        _size = size;
        RecreateFonts();
    }

    private void CreateTextResources()
    {
        Gdip.GdipCreateStringFormat(Gdip.LineLimit, 0, out _format);
        Gdip.GdipSetStringFormatTrimming(_format, Gdip.TrimEllipsisCharacter);
        Gdip.GdipSetStringFormatAlign(_format, 1);
        Gdip.GdipSetStringFormatLineAlign(_format, 1);
    }

    private void RecreateFonts()
    {
        if (_font != 0)
            Gdip.GdipDeleteFont(_font);
        if (_glyphFont != 0)
            Gdip.GdipDeleteFont(_glyphFont);
        if (_iconFont != 0)
            Gdip.GdipDeleteFont(_iconFont);
        // The second of each pair is Windows 10's; the icon fonts share their code points.
        _font = CreateFont("Segoe UI Variable Text", "Segoe UI", 12 * _scale);
        _glyphFont = CreateFont("Segoe Fluent Icons", "Segoe MDL2 Assets", 12 * _scale);
        _iconFont = CreateFont("Segoe Fluent Icons", "Segoe MDL2 Assets", IconDip * _scale);
    }

    private static nint CreateFont(string name, string fallback, float size)
    {
        if (Gdip.GdipCreateFontFamilyFromName(name, 0, out var family) != 0)
            Gdip.GdipCreateFontFamilyFromName(fallback, 0, out family);
        Gdip.GdipCreateFont(family, size, 0, Gdip.UnitPixel, out var font);
        Gdip.GdipDeleteFontFamily(family);
        return font;
    }

    private void Draw(RoseView view)
    {
        Gdip.GdipDrawImageRect(_graphics, _plate, 0, 0, _size, _size);
        float width = 360f / view.Slots.Count;
        for (int i = 0; i < view.Slots.Count; i++)
            DrawOption(view.Slots[i], i * width - 90, width, _lit[i], view.Selected == i ? (float)view.Reach : 0);
        DrawHub(view);
    }

    /// <param name="middle">Where the option is, in degrees clockwise from the right.</param>
    private void DrawOption(RoseSlot slot, float middle, float width, float lit, float reach)
    {
        var theme = _theme!;
        float s = _scale, c = _size / 2f, inner = HubDip * s, outer = RadiusDip * s;
        if (lit > 0)
        {
            Fill(Fade(slot.Empty ? theme.HoverFillEmpty : theme.HoverFill, lit),
                path => Sector(path, c, inner + 4 * s, outer - 4 * s, middle - width / 2, width, 4 * s, 6 * s));
            if (!slot.Empty)
            {
                // A folder's mark grows across its slice as the hand pushes on, and the folder opens when it's full.
                float rim = outer - 8.5f * s, rest = 28 * s / rim * 180 / MathF.PI, full = width - 20 * s / rim * 180 / MathF.PI;
                float sweep = slot.Folder ? rest + (full - rest) * reach : rest;
                Stroke(Fade(theme.Accent, lit), 3 * s,
                    path => Gdip.GdipAddPathArc(path, c - rim, c - rim, 2 * rim, 2 * rim, middle - sweep / 2, sweep), round: true);
            }
        }

        var (uy, ux) = MathF.SinCos(middle * MathF.PI / 180);
        float ring = IconRingDip * s, x = c + ux * ring, y = c + uy * ring, size = IconDip * s;
        uint color = slot.Empty ? theme.TextDisabled : theme.TextPrimary;
        if (slot.IconPath is { } data && Icon(data) is { } icon)
            Fill(color, path => AddIcon(path, icon, x - size / 2, y - size / 2, size), winding: true);
        else if (slot.Folder)
            Text(FolderGlyph, _iconFont, color, x - size, y - size, 2 * size, 2 * size);
        else
        {
            string label = slot.Empty && slot.Label.Length == 0 ? "—" : slot.Label;
            float chord = MathF.Min(66 * s, 2 * ring * MathF.Sin(width * MathF.PI / 360) - 4 * s), height = (2 * LineDip + 2) * s;
            Text(label, _font, color, x - chord / 2, y - height / 2, chord, height);
        }

        if (slot.Folder)
        {
            // By the rim, pointing out, since pushing on to the rim is what opens it.
            float tip = outer - 13 * s, back = tip - 3.5f * s, arm = 3.5f * s;
            float tipX = c + ux * tip, tipY = c + uy * tip, baseX = c + ux * back, baseY = c + uy * back;
            Line(color, 1.25f * s, baseX - uy * arm, baseY + ux * arm, tipX, tipY);
            Line(color, 1.25f * s, baseX + uy * arm, baseY - ux * arm, tipX, tipY);
        }
    }

    /// <summary>
    /// The middle: the highlighted option's name, or a cross where letting go runs nothing. In a folder, resting here
    /// leads back, so it shows a back arrow and the folder's name. Everything sits above the centre, clear of the real
    /// pointer, which rests there.
    /// </summary>
    private void DrawHub(RoseView view)
    {
        var theme = _theme!;
        float s = _scale, c = _size / 2f, hub = HubDip * s;
        void Disc(nint path) => Gdip.GdipAddPathEllipse(path, c - hub, c - hub, 2 * hub, 2 * hub);
        Fill(theme.ControlFill, Disc);
        if (_lit[^1] > 0)
            Fill(Fade(theme.HoverFill, _lit[^1]), Disc);
        Stroke(theme.Divider, 1 * s, Disc);

        float glyph = 24 * s, width = 84 * s, bottom = c - 5 * s;
        var slot = view.Selected is { } selected ? view.Slots[selected] : null;
        if (slot is { Empty: false })
        {
            float height = (2 * LineDip + 2) * s;
            Text(slot.Label, _font, theme.TextPrimary, c - width / 2, bottom - height, width, height, align: 2);
        }
        else if (slot is null && view.Folder is { } folder)
        {
            float height = (LineDip + 2) * s;
            Text(BackGlyph, _glyphFont, theme.TextPrimary, c - glyph / 2, bottom - height - 20 * s, glyph, glyph);
            Text(folder, _font, theme.TextPrimary, c - width / 2, bottom - height, width, height, align: 2);
        }
        else
            Text(CancelGlyph, _glyphFont, slot is null ? theme.TextPrimary : theme.TextDisabled, c - glyph / 2, c - 32 * s, glyph, glyph);
    }

    private IReadOnlyList<PathFigure>? Icon(string data)
    {
        if (!_icons.TryGetValue(data, out var figures))
        {
            if (_icons.Count > 64)
                _icons.Clear();
            figures = SvgPath.TryParse(data, out var parsed) ? parsed : null;
            _icons[data] = figures;
        }
        return figures;
    }

    private static void AddIcon(nint path, IReadOnlyList<PathFigure> figures, float left, float top, float size)
    {
        float k = size / 256;
        foreach (var figure in figures)
        {
            Gdip.GdipStartPathFigure(path);
            var from = figure.Start;
            foreach (var segment in figure.Segments)
            {
                Gdip.GdipAddPathBezier(path,
                    left + (float)from.X * k, top + (float)from.Y * k,
                    left + (float)segment.Control1.X * k, top + (float)segment.Control1.Y * k,
                    left + (float)segment.Control2.X * k, top + (float)segment.Control2.Y * k,
                    left + (float)segment.End.X * k, top + (float)segment.End.Y * k);
                from = segment.End;
            }
            if (figure.Closed)
                Gdip.GdipClosePathFigure(path);
        }
    }

    /// <summary>A slice of the ring with rounded corners, its straight sides half of <paramref name="gap"/> inside the slice's.</summary>
    private static void Sector(nint path, float c, float inner, float outer, float start, float sweep, float gap, float corner)
    {
        const float degrees = 180 / MathF.PI;
        float end = start + sweep, side = gap / 2 + corner;
        // How far each corner's centre is turned from the slice's side for its circle to touch that side.
        float far = MathF.Asin(side / (outer - corner)) * degrees, near = MathF.Asin(side / (inner + corner)) * degrees;
        void Arc(float x, float y, float radius, float from, float turn) =>
            Gdip.GdipAddPathArc(path, x - radius, y - radius, 2 * radius, 2 * radius, from, turn);
        void Corner(float distance, float angle, float from, float turn) =>
            Arc(c + distance * MathF.Cos(angle / degrees), c + distance * MathF.Sin(angle / degrees), corner, from, turn);

        Arc(c, c, outer, start + far, sweep - 2 * far);
        Corner(outer - corner, end - far, end - far, 90 + far);
        Corner(inner + corner, end - near, end + 90, 90 - near);
        Arc(c, c, inner, end - near, 2 * near - sweep);
        Corner(inner + corner, start + near, start + near + 180, 90 - near);
        Corner(outer - corner, start + far, start - 90, 90 + far);
        Gdip.GdipClosePathFigure(path);
    }

    private void Fill(uint color, Action<nint> shape, bool winding = false)
    {
        Gdip.GdipCreatePath(winding ? 1 : 0, out var path);
        shape(path);
        Gdip.GdipCreateSolidFill(color, out var brush);
        Gdip.GdipFillPath(_graphics, brush, path);
        Gdip.GdipDeleteBrush(brush);
        Gdip.GdipDeletePath(path);
    }

    private void Stroke(uint color, float width, Action<nint> shape, bool round = false)
    {
        Gdip.GdipCreatePath(0, out var path);
        shape(path);
        Gdip.GdipCreatePen1(color, width, Gdip.UnitWorld, out var pen);
        if (round)
            Gdip.GdipSetPenLineCap197819(pen, Gdip.CapRound, Gdip.CapRound, 0);
        Gdip.GdipDrawPath(_graphics, pen, path);
        Gdip.GdipDeletePen(pen);
        Gdip.GdipDeletePath(path);
    }

    private void Line(uint color, float width, float x1, float y1, float x2, float y2)
    {
        Gdip.GdipCreatePen1(color, width, Gdip.UnitWorld, out var pen);
        Gdip.GdipSetPenLineCap197819(pen, Gdip.CapRound, Gdip.CapRound, 0);
        Gdip.GdipDrawLine(_graphics, pen, x1, y1, x2, y2);
        Gdip.GdipDeletePen(pen);
    }

    private void Text(string text, nint font, uint color, float x, float y, float width, float height, int align = 1)
    {
        if (text.Length == 0)
            return;
        Gdip.GdipSetStringFormatLineAlign(_format, align);
        Gdip.GdipCreateSolidFill(color, out var brush);
        var rect = new Gdip.RectF(x, y, width, height);
        Gdip.GdipDrawString(_graphics, text, text.Length, font, &rect, _format, brush);
        Gdip.GdipDeleteBrush(brush);
    }

    private static uint Fade(uint color, float opacity) => (uint)((color >> 24) * opacity + 0.5f) << 24 | color & 0xFFFFFF;

    private static partial class Native
    {
        public const uint ExLayered = 0x00080000, ExTransparent = 0x00000020, ExTopmost = 0x00000008;
        public const uint ExToolWindow = 0x00000080, ExNoActivate = 0x08000000;
        public const uint Popup = 0x80000000;
        public const int Hidden = 0, ShowNoActivate = 4;
        public const uint NoSize = 0x1, NoMove = 0x2, NoActivate = 0x10;
        public const uint UpdateAlpha = 2;
        public const uint MonitorNearest = 2;
        public const uint GetMouseSpeed = 0x0070, GetClientAreaAnimation = 0x1042;
        public const int Halftone = 4;
        public const uint SourceCopy = 0x00CC0020;
        public static readonly nint Topmost = -1;
        public static readonly nint PerMonitorAwareV2 = -4;

        [StructLayout(LayoutKind.Sequential)]
        public struct WindowClass
        {
            public uint Size, Style;
            public nint WindowProc;
            public int ClassExtra, WindowExtra;
            public nint Instance, Icon, Cursor, Background, MenuName, ClassName, SmallIcon;
        }

        [StructLayout(LayoutKind.Sequential)]
        public record struct Point(int X, int Y);

        [StructLayout(LayoutKind.Sequential)]
        public record struct Size(int Width, int Height);

        [StructLayout(LayoutKind.Sequential)]
        public struct Rect
        {
            public int Left, Top, Right, Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MonitorInfo
        {
            public uint Size;
            public Rect Monitor, Work;
            public uint Flags;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct Blend
        {
            public byte Operation, Flags, ConstantAlpha, AlphaFormat;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct BitmapInfoHeader
        {
            public uint Size;
            public int Width, Height;
            public ushort Planes, BitCount;
            public uint Compression, SizeImage;
            public int XPelsPerMeter, YPelsPerMeter;
            public uint ColorsUsed, ColorsImportant;
        }

        [LibraryImport("user32.dll")] public static partial nint SetThreadDpiAwarenessContext(nint context);
        [LibraryImport("user32.dll")] public static partial ushort RegisterClassExW(WindowClass* windowClass);
        [LibraryImport("user32.dll")]
        public static partial nint CreateWindowExW(uint exStyle, char* className, char* name, uint style, int x, int y, int width, int height,
            nint parent, nint menu, nint instance, nint param);
        [LibraryImport("user32.dll")] public static partial nint DefWindowProcW(nint hwnd, uint message, nint wParam, nint lParam);
        [LibraryImport("user32.dll")] public static partial int GetMessageW(out WindowsKeyCapture.Msg message, nint hwnd, uint min, uint max);
        [LibraryImport("user32.dll")] public static partial nint DispatchMessageW(WindowsKeyCapture.Msg* message);
        [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] public static partial bool PostMessageW(nint hwnd, uint message, nint wParam, nint lParam);
        [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] public static partial bool ShowWindow(nint hwnd, int command);
        [LibraryImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static partial bool SetWindowPos(nint hwnd, nint after, int x, int y, int width, int height, uint flags);
        [LibraryImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static partial bool UpdateLayeredWindow(nint hwnd, nint screen, Point* position, Size* size, nint source, Point* origin,
            uint key, Blend* blend, uint flags);
        [LibraryImport("user32.dll")] public static partial nint SetTimer(nint hwnd, nint id, uint ms, nint callback);
        [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] public static partial bool KillTimer(nint hwnd, nint id);
        [LibraryImport("user32.dll")] public static partial nint GetDC(nint hwnd);
        [LibraryImport("user32.dll")] public static partial int ReleaseDC(nint hwnd, nint dc);
        [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] public static partial bool GetCursorPos(out Point point);
        [LibraryImport("user32.dll")] public static partial nint MonitorFromPoint(Point point, uint flags);
        [LibraryImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] public static partial bool GetMonitorInfoW(nint monitor, MonitorInfo* info);
        [LibraryImport("shcore.dll")] public static partial int GetDpiForMonitor(nint monitor, int type, out uint dpiX, out uint dpiY);
        [LibraryImport("kernel32.dll", StringMarshalling = StringMarshalling.Utf16)] public static partial nint GetModuleHandleW(string? name);
        [LibraryImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static partial bool SystemParametersInfoW(uint action, uint parameter, int* value, uint flags);
        [LibraryImport("gdi32.dll")] public static partial int SetStretchBltMode(nint dc, int mode);
        [LibraryImport("gdi32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static partial bool StretchBlt(nint dc, int x, int y, int width, int height, nint source, int sourceX, int sourceY,
            int sourceWidth, int sourceHeight, uint operation);
        [LibraryImport("gdi32.dll")] [return: MarshalAs(UnmanagedType.Bool)] public static partial bool GdiFlush();
        [LibraryImport("gdi32.dll")] public static partial nint CreateCompatibleDC(nint dc);
        [LibraryImport("gdi32.dll")] public static partial nint CreateDIBSection(nint dc, BitmapInfoHeader* info, uint usage, nint* bits, nint section, uint offset);
        [LibraryImport("gdi32.dll")] public static partial nint SelectObject(nint dc, nint item);
        [LibraryImport("gdi32.dll")] [return: MarshalAs(UnmanagedType.Bool)] public static partial bool DeleteObject(nint item);
    }

    private static partial class Gdip
    {
        private const string Library = "gdiplus.dll";
        public const int PixelFormat32bppPArgb = 0x000E200B;
        public const int SmoothingAntiAlias = 4;
        public const int PixelOffsetHighQuality = 2;
        public const int TextAntiAliasGridFit = 3;
        public const int UnitWorld = 0;
        public const int UnitPixel = 2;
        public const int CapRound = 2;
        public const int LineLimit = 0x2000;
        public const int TrimEllipsisCharacter = 3;

        [StructLayout(LayoutKind.Sequential)]
        public struct StartupInput
        {
            public uint Version;
            public nint DebugEventCallback;
            public int SuppressBackgroundThread, SuppressExternalCodecs;
        }

        [StructLayout(LayoutKind.Sequential)]
        public record struct RectF(float X, float Y, float Width, float Height);

        [LibraryImport(Library)] public static partial int GdiplusStartup(out nuint token, StartupInput* input, nint output);
        [LibraryImport(Library)] public static partial int GdipCreateBitmapFromScan0(int width, int height, int stride, int format, byte* scan0, out nint bitmap);
        [LibraryImport(Library)] public static partial int GdipGetImageGraphicsContext(nint image, out nint graphics);
        [LibraryImport(Library)] public static partial int GdipDisposeImage(nint image);
        [LibraryImport(Library)] public static partial int GdipDeleteGraphics(nint graphics);
        [LibraryImport(Library)] public static partial int GdipSetSmoothingMode(nint graphics, int mode);
        [LibraryImport(Library)] public static partial int GdipSetPixelOffsetMode(nint graphics, int mode);
        [LibraryImport(Library)] public static partial int GdipSetTextRenderingHint(nint graphics, int hint);
        [LibraryImport(Library)] public static partial int GdipGraphicsClear(nint graphics, uint color);
        [LibraryImport(Library)] public static partial int GdipResetWorldTransform(nint graphics);
        [LibraryImport(Library)] public static partial int GdipTranslateWorldTransform(nint graphics, float x, float y, int order);
        [LibraryImport(Library)] public static partial int GdipScaleWorldTransform(nint graphics, float x, float y, int order);
        [LibraryImport(Library)] public static partial int GdipDrawImageRect(nint graphics, nint image, float x, float y, float width, float height);
        [LibraryImport(Library)] public static partial int GdipSetPenLineCap197819(nint pen, int start, int end, int dash);
        [LibraryImport(Library)] public static partial int GdipSetStringFormatTrimming(nint format, int trimming);
        [LibraryImport(Library)] public static partial int GdipCreateSolidFill(uint color, out nint brush);
        [LibraryImport(Library)] public static partial int GdipDeleteBrush(nint brush);
        [LibraryImport(Library)] public static partial int GdipCreatePen1(uint color, float width, int unit, out nint pen);
        [LibraryImport(Library)] public static partial int GdipDeletePen(nint pen);
        [LibraryImport(Library)] public static partial int GdipCreatePath(int fillMode, out nint path);
        [LibraryImport(Library)] public static partial int GdipDeletePath(nint path);
        [LibraryImport(Library)] public static partial int GdipStartPathFigure(nint path);
        [LibraryImport(Library)] public static partial int GdipClosePathFigure(nint path);
        [LibraryImport(Library)] public static partial int GdipAddPathArc(nint path, float x, float y, float width, float height, float start, float sweep);
        [LibraryImport(Library)] public static partial int GdipAddPathEllipse(nint path, float x, float y, float width, float height);
        [LibraryImport(Library)]
        public static partial int GdipAddPathBezier(nint path, float x1, float y1, float x2, float y2, float x3, float y3, float x4, float y4);
        [LibraryImport(Library)] public static partial int GdipFillPath(nint graphics, nint brush, nint path);
        [LibraryImport(Library)] public static partial int GdipDrawPath(nint graphics, nint pen, nint path);
        [LibraryImport(Library)] public static partial int GdipDrawLine(nint graphics, nint pen, float x1, float y1, float x2, float y2);
        [LibraryImport(Library, StringMarshalling = StringMarshalling.Utf16)]
        public static partial int GdipCreateFontFamilyFromName(string name, nint collection, out nint family);
        [LibraryImport(Library)] public static partial int GdipDeleteFontFamily(nint family);
        [LibraryImport(Library)] public static partial int GdipCreateFont(nint family, float size, int style, int unit, out nint font);
        [LibraryImport(Library)] public static partial int GdipDeleteFont(nint font);
        [LibraryImport(Library)] public static partial int GdipCreateStringFormat(int flags, ushort language, out nint format);
        [LibraryImport(Library)] public static partial int GdipSetStringFormatAlign(nint format, int align);
        [LibraryImport(Library)] public static partial int GdipSetStringFormatLineAlign(nint format, int align);
        [LibraryImport(Library, StringMarshalling = StringMarshalling.Utf16)]
        public static partial int GdipDrawString(nint graphics, string text, int length, nint font, RectF* layout, nint format, nint brush);
    }
}
