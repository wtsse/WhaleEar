using System.Drawing.Drawing2D;

namespace WhaleEar;

internal sealed partial class MainForm
{
    private static GraphicsPath RoundRect(RectangleF r, float radius)
    {
        var path = new GraphicsPath();
        float d = MathF.Min(radius * 2f, MathF.Min(r.Width, r.Height));
        var arc = new RectangleF(r.X, r.Y, d, d);
        if (d <= 0.01f) { path.AddRectangle(r); return path; }
        path.AddArc(arc, 180, 90);
        arc.X = r.Right - d;
        path.AddArc(arc, 270, 90);
        arc.Y = r.Bottom - d;
        path.AddArc(arc, 0, 90);
        arc.X = r.X;
        path.AddArc(arc, 90, 90);
        path.CloseFigure();
        return path;
    }

    private void RecalcLayout()
    {
        float s = S;
        float pw = DesignW * s;
        _rcHeader = new RectangleF(0, 0, pw, 52 * s);
        _rcMin = new RectangleF(pw - 84 * s, 12 * s, 30 * s, 30 * s);
        _rcClose = new RectangleF(pw - 46 * s, 12 * s, 30 * s, 30 * s);

        float pad = 16 * s, w = pw - 2 * pad;
        _rcCard1 = new RectangleF(pad, 54 * s, w, 210 * s);
        _rcCard2 = new RectangleF(pad, 278 * s, w, 182 * s);
        _rcCard3 = new RectangleF(pad, 474 * s, w, 180 * s);

        float c1x = _rcCard1.X, c1y = _rcCard1.Y;
        float segX = c1x + 20 * s, segW = w - 40 * s, segY = c1y + 42 * s, segH = 34 * s;
        float sw = segW / 3f;
        _rcSrc0 = new RectangleF(segX, segY, sw, segH);
        _rcSrc1 = new RectangleF(segX + sw, segY, sw, segH);
        _rcSrc2 = new RectangleF(segX + sw * 2, segY, sw, segH);
        _rcBig = new RectangleF(c1x + (w - 232 * s) / 2f, c1y + 90 * s, 232 * s, 56 * s);

        float c2x = _rcCard2.X, c2y = _rcCard2.Y;
        _rcCover = new RectangleF(c2x + 20 * s, c2y + 44 * s, 96 * s, 96 * s);
        _rcOpen = new RectangleF(c2x + 132 * s, c2y + 124 * s, 132 * s, 30 * s);
        _rcCopy = new RectangleF(c2x + 272 * s, c2y + 124 * s, 80 * s, 30 * s);

        float c3x = _rcCard3.X, c3y = _rcCard3.Y;
        _rcThLight = new RectangleF(c3x + 68 * s, c3y + 42 * s, 52 * s, 32 * s);
        _rcThDark = new RectangleF(c3x + 120 * s, c3y + 42 * s, 52 * s, 32 * s);
        _rcBgPick = new RectangleF(c3x + 184 * s, c3y + 42 * s, 100 * s, 32 * s);
        _rcBgClear = new RectangleF(c3x + 292 * s, c3y + 42 * s, 76 * s, 32 * s);
        _rcHotkey = new RectangleF(c3x + 80 * s, c3y + 88 * s, 176 * s, 34 * s);
    }

    private Hot HitTest(PointF p)
    {
        if (_rcClose.Contains(p)) return Hot.Close;
        if (_rcMin.Contains(p)) return Hot.Min;
        if (_rcSrc0.Contains(p)) return Hot.Src0;
        if (_rcSrc1.Contains(p)) return Hot.Src1;
        if (_rcSrc2.Contains(p)) return Hot.Src2;
        if (_rcBig.Contains(p)) return Hot.Big;
        if (_current != null)
        {
            if (_rcOpen.Contains(p)) return Hot.Open;
            if (_rcCopy.Contains(p)) return Hot.Copy;
        }
        if (_rcThLight.Contains(p)) return Hot.ThLight;
        if (_rcThDark.Contains(p)) return Hot.ThDark;
        if (_rcBgPick.Contains(p)) return Hot.BgPick;
        if (_rcBgClear.Contains(p)) return Hot.BgClear;
        if (_rcHotkey.Contains(p)) return Hot.Hotkey;
        if (_rcHeader.Contains(p)) return Hot.Header;
        return Hot.None;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Hot h = HitTest(e.Location);
        if (h == Hot.Src0 || h == Hot.Src1 || h == Hot.Src2)
        {
            int src = _settings.Source;
            if ((h == Hot.Src0 && src == 0) || (h == Hot.Src1 && src == 1) || (h == Hot.Src2 && src == 2)) h = Hot.None;
        }
        if (h == Hot.ThLight && Dark) h = Hot.None;
        if (h == Hot.ThDark && !Dark) h = Hot.None;
        if (h == Hot.Header && _rcMin.Contains(e.Location) == false && _rcClose.Contains(e.Location) == false)
            Cursor = Cursors.SizeAll;
        else if (h == Hot.None) Cursor = Cursors.Default;
        else Cursor = Cursors.Hand;

        if (h != _hover) { _hover = h; Invalidate(); }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hover != Hot.None) { _hover = Hot.None; Invalidate(); }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left || _capturingHotkey) return;

        Hot h = HitTest(e.Location);
        switch (h)
        {
            case Hot.Close:
                Close();
                return;
            case Hot.Min:
                WindowState = FormWindowState.Minimized;
                return;
            case Hot.Header:
                ReleaseCapture();
                SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero);
                return;
            case Hot.Src0: SetSource(0); break;
            case Hot.Src1: SetSource(1); break;
            case Hot.Src2: SetSource(2); break;
            case Hot.Big: ToggleListening(); break;
            case Hot.Open: OpenShazam(); break;
            case Hot.Copy: CopySong(); break;
            case Hot.ThLight: SetTheme("light"); break;
            case Hot.ThDark: SetTheme("dark"); break;
            case Hot.BgPick: PickBackground(); break;
            case Hot.BgClear: ClearBackground(); break;
            case Hot.Hotkey: BeginHotkeyCapture(); break;
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
    }
}
