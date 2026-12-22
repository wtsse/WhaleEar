using System.Drawing.Drawing2D;
using WhaleEar.Core;

namespace WhaleEar;

internal sealed partial class MainForm
{
    private static RectangleF Deflate(RectangleF r, float d) => new(r.X + d, r.Y + d, r.Width - 2 * d, r.Height - 2 * d);

    private void DrawCard1(Graphics g)
    {
        float s = S;
        float x = _rcCard1.X, y = _rcCard1.Y;
        DrawText(g, L.S("听一听"), _fCardTitle, TextMain, new RectangleF(x + 20 * s, y + 10 * s, 160 * s, 26 * s));

        var group = new RectangleF(x + 20 * s, y + 42 * s, _rcCard1.Width - 40 * s, 34 * s);
        using (var gp = RoundRect(group, 14 * s))
        using (var gb = new SolidBrush(SegBack))
            g.FillPath(gb, gp);

        float inset = 2.5f * s;
        DrawSegItem(g, Deflate(_rcSrc0, inset), L.S("电脑声音"), _settings.Source == 0, _hover == Hot.Src0);
        DrawSegItem(g, Deflate(_rcSrc1, inset), L.S("麦克风"), _settings.Source == 1, _hover == Hot.Src1);
        DrawSegItem(g, Deflate(_rcSrc2, inset), L.S("两边都听"), _settings.Source == 2, _hover == Hot.Src2);

        if (_listening)
        {
            float lvl = 0f;
            try { lvl = _capture.GetLevel(); } catch { }
            float pulse = (MathF.Sin(_phase) + 1f) / 2f;
            float grow = (7f + pulse * 6f + MathF.Min(lvl * 70f, 16f)) * s;
            for (int i = 0; i < 3; i++)
            {
                float k = i + 1;
                var ring = new RectangleF(_rcBig.X - grow * k * 0.9f, _rcBig.Y - grow * k * 0.55f,
                    _rcBig.Width + grow * k * 1.8f, _rcBig.Height + grow * k * 1.1f);
                using var rp = RoundRect(ring, ring.Height / 2f);
                using var rb = new SolidBrush(Color.FromArgb(Math.Max(8, 40 / (i + 1)), Accent));
                g.FillPath(rb, rp);
            }
        }

        DrawPillButton(g, _rcBig, _listening ? L.S("正在听…") : L.S("开始听"), _hover == Hot.Big, true);

        if (_listening)
        {
            float a = 0.35f + 0.65f * ((MathF.Sin(_phase * 2.4f) + 1f) / 2f);
            using var dot = new SolidBrush(Color.FromArgb((int)(a * 255), 255, 255, 255));
            float d = 8 * s;
            g.FillEllipse(dot, _rcBig.X + 26 * s, _rcBig.Y + (_rcBig.Height - d) / 2f, d, d);
        }
        else
        {
            float cx = _rcBig.X + 28 * s, cy = _rcBig.Y + _rcBig.Height / 2f;
            using var tri = new SolidBrush(Color.FromArgb(240, 255, 255, 255));
            var pts = new[] { new PointF(cx, cy - 6 * s), new PointF(cx + 10 * s, cy), new PointF(cx, cy + 6 * s) };
            g.FillPolygon(tri, pts);
        }

        DrawText(g, _status, _fStatus, TextSub, new RectangleF(x + 20 * s, y + 152 * s, _rcCard1.Width - 40 * s, 46 * s), StringAlignment.Center, StringAlignment.Near, wrap: true);
    }

    private void DrawCard2(Graphics g)
    {
        float s = S;
        float x = _rcCard2.X, y = _rcCard2.Y;
        DrawText(g, L.S("刚才听到的"), _fCardTitle, TextMain, new RectangleF(x + 20 * s, y + 10 * s, 200 * s, 26 * s));

        float colX = x + 132 * s;
        float colW = _rcCard2.Width - 132 * s - 20 * s;

        using (var pp = RoundRect(_rcCover, 16 * s))
        using (var pb = new SolidBrush(PillBack))
            g.FillPath(pb, pp);

        if (_current == null)
        {
            using (var pen = new Pen(LineCol, MathF.Max(1f, s)))
            using (var pp2 = RoundRect(_rcCover, 16 * s))
                g.DrawPath(pen, pp2);
            DrawText(g, "♪", _fBig, TextSub, _rcCover, StringAlignment.Center, StringAlignment.Center);

            DrawText(g, L.S("还没听到歌"), _fSong, TextSub, new RectangleF(colX, y + 46 * s, colW, 30 * s));
            DrawText(g, L.S("点上面「开始听」，认出来的歌会出现在这里。"), _fSmall, TextSub, new RectangleF(colX, y + 80 * s, colW, 46 * s), StringAlignment.Near, StringAlignment.Near, wrap: true);
            return;
        }

        if (_cover != null) DrawImageCover(g, _cover, _rcCover, 16 * s);
        else DrawText(g, "♪", _fBig, Accent, _rcCover, StringAlignment.Center, StringAlignment.Center);
        using (var pen = new Pen(Color.FromArgb(90, LineCol), MathF.Max(1f, s)))
        using (var pp2 = RoundRect(_rcCover, 16 * s))
            g.DrawPath(pen, pp2);

        DrawText(g, _current.Title, _fSong, TextMain, new RectangleF(colX, y + 40 * s, colW, 46 * s), StringAlignment.Near, StringAlignment.Near, wrap: true);
        DrawText(g, string.IsNullOrEmpty(_current.Artist) ? "—" : _current.Artist, _fArtist, TextSub, new RectangleF(colX, y + 88 * s, colW, 22 * s));

        DrawPillButton(g, _rcOpen, L.S("在 Shazam 打开"), _hover == Hot.Open, true);
        DrawPillButton(g, _rcCopy, L.S("复制歌名"), _hover == Hot.Copy, false);
    }

    private void DrawCard3(Graphics g)
    {
        float s = S;
        float x = _rcCard3.X, y = _rcCard3.Y;
        DrawText(g, L.S("设置"), _fCardTitle, TextMain, new RectangleF(x + 20 * s, y + 10 * s, 120 * s, 26 * s));

        DrawText(g, L.S("外观"), _fSmall, TextSub, new RectangleF(x + 20 * s, y + 42 * s, 44 * s, 32 * s));
        var tg = new RectangleF(_rcThLight.X, _rcThLight.Y, _rcThDark.Right - _rcThLight.X, _rcThLight.Height);
        using (var gp = RoundRect(tg, 15 * s))
        using (var gb = new SolidBrush(SegBack))
            g.FillPath(gb, gp);
        DrawSegItem(g, Deflate(_rcThLight, 2.5f * s), L.S("白"), !Dark, _hover == Hot.ThLight);
        DrawSegItem(g, Deflate(_rcThDark, 2.5f * s), L.S("黑灰"), Dark, _hover == Hot.ThDark);
        DrawPillButton(g, _rcBgPick, L.S("换背景图"), _hover == Hot.BgPick, false);
        DrawPillButton(g, _rcBgClear, L.S("清除"), _hover == Hot.BgClear, false);

        DrawText(g, L.S("快捷键"), _fSmall, TextSub, new RectangleF(x + 20 * s, y + 88 * s, 80 * s, 34 * s));
        using (var path = RoundRect(_rcHotkey, _rcHotkey.Height / 2f))
        {
            using var fill = new SolidBrush(_capturingHotkey ? AccentSoft : (_hover == Hot.Hotkey ? HoverBack : PillBack));
            g.FillPath(fill, path);
            using var pen = new Pen(_capturingHotkey ? Accent : LineCol, MathF.Max(1f, s));
            g.DrawPath(pen, path);
        }
        DrawText(g, HotkeyText(_capturingHotkey), _fSegBold, _capturingHotkey ? Accent : TextMain, _rcHotkey, StringAlignment.Center, StringAlignment.Center);
        DrawText(g, _capturingHotkey ? L.S("Esc 取消") : L.S("点一下就能换"), _fSmall, TextSub, new RectangleF(_rcHotkey.Right + 8 * s, _rcHotkey.Y, 112 * s, _rcHotkey.Height));

        // language row (opens a second-level menu drawn on top)
        DrawText(g, L.S("语言"), _fSmall, TextSub, new RectangleF(x + 20 * s, y + 130 * s, 80 * s, 34 * s));
        using (var path = RoundRect(_rcLang, _rcLang.Height / 2f))
        {
            using var fill = new SolidBrush(_langMenuOpen ? AccentSoft : (_hover == Hot.Lang ? HoverBack : PillBack));
            g.FillPath(fill, path);
            using var pen = new Pen(_langMenuOpen ? Accent : LineCol, MathF.Max(1f, s));
            g.DrawPath(pen, path);
        }
        DrawText(g, L.Label(_settings.Language) + " ▾", _fSegBold, _langMenuOpen ? Accent : TextMain, _rcLang, StringAlignment.Center, StringAlignment.Center);

        DrawText(g, L.S("只在你点「听」的时候录音 · 识别结果来自 Shazam"), _fSmall, TextSub, new RectangleF(x + 20 * s, y + 174 * s, _rcCard3.Width - 40 * s, 22 * s));
    }
}
