using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using WhaleEar.Core;

namespace WhaleEar;

internal sealed partial class MainForm
{
    private bool Dark => _settings.Theme == "dark";
    private Color WindowTop => Dark ? Color.FromArgb(22, 24, 31) : Color.FromArgb(246, 248, 253);
    private Color WindowBottom => Dark ? Color.FromArgb(33, 36, 48) : Color.FromArgb(226, 232, 248);
    private Color CardBack => Dark ? Color.FromArgb(38, 42, 55) : Color.FromArgb(255, 255, 255);
    private Color TextMain => Dark ? Color.FromArgb(236, 239, 247) : Color.FromArgb(28, 34, 50);
    private Color TextSub => Dark ? Color.FromArgb(148, 156, 176) : Color.FromArgb(118, 128, 150);
    private Color Accent => Dark ? Color.FromArgb(126, 144, 255) : Color.FromArgb(78, 98, 240);
    private Color Accent2 => Dark ? Color.FromArgb(170, 130, 255) : Color.FromArgb(148, 110, 246);
    private Color SegBack => Dark ? Color.FromArgb(27, 30, 40) : Color.FromArgb(236, 240, 250);
    private Color PillBack => Dark ? Color.FromArgb(30, 34, 45) : Color.FromArgb(240, 243, 251);
    private Color LineCol => Dark ? Color.FromArgb(60, 66, 84) : Color.FromArgb(222, 227, 240);
    private Color HoverBack => Dark ? Color.FromArgb(54, 60, 80) : Color.FromArgb(230, 235, 248);
    private Color AccentSoft => Dark ? Color.FromArgb(60, 70, 120) : Color.FromArgb(227, 232, 255);

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        var bounds = new RectangleF(0, 0, ClientSize.Width, ClientSize.Height);

        using (var brush = new LinearGradientBrush(new RectangleF(0, 0, bounds.Width, bounds.Height + 1), WindowTop, WindowBottom, 90f))
            g.FillRectangle(brush, bounds);

        if (_background != null)
        {
            DrawImageCover(g, _background, bounds);
            using var tint = new SolidBrush(Dark ? Color.FromArgb(120, 12, 14, 22) : Color.FromArgb(96, 248, 249, 255));
            g.FillRectangle(tint, bounds);
        }
        else
        {
            using var b1 = new SolidBrush(Color.FromArgb(Dark ? 26 : 30, Accent2));
            g.FillEllipse(b1, -90 * S, -110 * S, 300 * S, 300 * S);
            using var b2 = new SolidBrush(Color.FromArgb(Dark ? 18 : 22, Accent));
            g.FillEllipse(b2, bounds.Width - 190 * S, bounds.Height - 200 * S, 320 * S, 320 * S);
        }

        DrawHeader(g);
        DrawCard(g, _rcCard1);
        DrawCard(g, _rcCard2);
        DrawCard(g, _rcCard3);
        DrawCard1(g);
        DrawCard2(g);
        DrawCard3(g);
        DrawLangMenu(g);
    }

    // ---------- shared drawing helpers ----------

    private static void DrawText(Graphics g, string text, Font font, Color color, RectangleF rect,
        StringAlignment align = StringAlignment.Near, StringAlignment valign = StringAlignment.Center, bool wrap = false)
    {
        using var sf = new StringFormat(StringFormat.GenericTypographic);
        sf.Alignment = align;
        sf.LineAlignment = valign;
        sf.Trimming = StringTrimming.EllipsisCharacter;
        sf.FormatFlags |= wrap ? StringFormatFlags.LineLimit : StringFormatFlags.NoWrap;
        sf.HotkeyPrefix = HotkeyPrefix.None;
        using var brush = new SolidBrush(color);
        g.DrawString(text, font, brush, rect, sf);
    }

    private void DrawHeader(Graphics g)
    {
        float s = S;
        var logo = new RectangleF(16 * s, 12 * s, 28 * s, 28 * s);
        using (var lp = RoundRect(logo, 9 * s))
        using (var grad = new LinearGradientBrush(new RectangleF(logo.X - 2, logo.Y - 2, logo.Width + 4, logo.Height + 4), Accent2, Accent, 35f))
            g.FillPath(grad, lp);
        DrawText(g, "♪", _fLogo, Color.White, logo, StringAlignment.Center, StringAlignment.Center);
        DrawText(g, L.S("鲸耳"), _fTitle, TextMain, new RectangleF(52 * s, 6 * s, 160 * s, 26 * s), StringAlignment.Near, StringAlignment.Center);
        DrawText(g, L.S("WhaleEar · 听歌识曲"), _fSub, TextSub, new RectangleF(53 * s, 29 * s, 240 * s, 16 * s), StringAlignment.Near, StringAlignment.Center);

        DrawWindowButton(g, _rcMin, "—", _hover == Hot.Min, false);
        DrawWindowButton(g, _rcClose, "×", _hover == Hot.Close, true);
    }

    private void DrawWindowButton(Graphics g, RectangleF r, string glyph, bool hovered, bool danger)
    {
        if (hovered)
        {
            using var back = new SolidBrush(danger ? Color.FromArgb(235, 72, 88) : HoverBack);
            using var path = RoundRect(r, 10 * S);
            g.FillPath(back, path);
        }
        Color c = hovered ? (danger ? Color.White : TextMain) : TextSub;
        DrawText(g, glyph, _fGlyph, c, r, StringAlignment.Center, StringAlignment.Center);
    }

    private void DrawCard(Graphics g, RectangleF r)
    {
        float radius = 20 * S;
        using (var shadowPath = RoundRect(new RectangleF(r.X, r.Y + 3 * S, r.Width, r.Height), radius))
        using (var shadow = new SolidBrush(Color.FromArgb(Dark ? 70 : 16, 16, 22, 48)))
            g.FillPath(shadow, shadowPath);
        using var path = RoundRect(r, radius);
        int alpha = _background != null ? (Dark ? 214 : 202) : 255;
        using (var fill = new SolidBrush(Color.FromArgb(alpha, CardBack)))
            g.FillPath(fill, path);
        using var pen = new Pen(Color.FromArgb(_background != null ? 180 : 255, LineCol), MathF.Max(1f, S));
        g.DrawPath(pen, path);
    }

    private void DrawImageCover(Graphics g, Image img, RectangleF rect, float radius = 0f)
    {
        if (img.Width <= 0 || img.Height <= 0) return;
        float scale = MathF.Max(rect.Width / img.Width, rect.Height / img.Height);
        float w = img.Width * scale, h = img.Height * scale;
        float x = rect.X + (rect.Width - w) / 2f, y = rect.Y + (rect.Height - h) / 2f;
        var dest = new RectangleF(x, y, w, h);

        if (radius > 0f)
        {
            using var path = RoundRect(rect, radius);
            var saved = g.Save();
            g.SetClip(path, CombineMode.Intersect);
            g.DrawImage(img, dest);
            g.Restore(saved);
        }
        else
        {
            g.DrawImage(img, dest);
        }
    }

    private void DrawSegItem(Graphics g, RectangleF r, string label, bool selected, bool hovered)
    {
        float rad = 12 * S;
        using var path = RoundRect(r, rad);
        if (selected)
        {
            using var grad = new LinearGradientBrush(new RectangleF(r.X - 2, r.Y - 2, r.Width + 4, r.Height + 4), Accent2, Accent, 25f);
            g.FillPath(grad, path);
        }
        else if (hovered)
        {
            using var hb = new SolidBrush(HoverBack);
            g.FillPath(hb, path);
        }
        DrawText(g, label, selected ? _fSegBold : _fSeg, selected ? Color.White : TextMain, r, StringAlignment.Center, StringAlignment.Center);
    }

    private void DrawPillButton(Graphics g, RectangleF r, string label, bool hovered, bool filled)
    {
        using var path = RoundRect(r, r.Height / 2f);
        if (filled)
        {
            using var grad = new LinearGradientBrush(new RectangleF(r.X - 2, r.Y - 2, r.Width + 4, r.Height + 4), Accent2, Accent, 25f);
            g.FillPath(grad, path);
            if (hovered)
            {
                using var hi = new SolidBrush(Color.FromArgb(34, 255, 255, 255));
                g.FillPath(hi, path);
            }
            DrawText(g, label, _fBtn, Color.White, r, StringAlignment.Center, StringAlignment.Center);
        }
        else
        {
            using var fill = new SolidBrush(hovered ? HoverBack : PillBack);
            g.FillPath(fill, path);
            using var pen = new Pen(LineCol, MathF.Max(1f, S));
            g.DrawPath(pen, path);
            DrawText(g, label, _fBtn, TextMain, r, StringAlignment.Center, StringAlignment.Center);
        }
    }
}
