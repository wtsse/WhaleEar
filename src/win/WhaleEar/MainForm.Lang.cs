using WhaleEar.Core;

namespace WhaleEar;

internal sealed partial class MainForm
{
    /// <summary>Second-level language menu, drawn on top of the cards while open.</summary>
    private void DrawLangMenu(Graphics g)
    {
        if (!_langMenuOpen) return;
        float s = S;

        using (var shadowPath = RoundRect(new RectangleF(_rcLangPanel.X, _rcLangPanel.Y + 3 * s, _rcLangPanel.Width, _rcLangPanel.Height), 14 * s))
        using (var shadow = new SolidBrush(Color.FromArgb(Dark ? 90 : 40, 16, 22, 48)))
            g.FillPath(shadow, shadowPath);
        using (var path = RoundRect(_rcLangPanel, 14 * s))
        using (var fill = new SolidBrush(CardBack))
            g.FillPath(fill, path);
        using (var pen = new Pen(LineCol, MathF.Max(1f, s)))
        using (var path2 = RoundRect(_rcLangPanel, 14 * s))
            g.DrawPath(pen, path2);

        for (int i = 0; i < L.Languages.Length; i++)
        {
            bool sel = _settings.Language == L.Languages[i].code;
            bool hov = _hover == (Hot)((int)Hot.Lang0 + i);
            using var op = RoundRect(_rcLangOpt[i], 10 * s);
            if (sel)
            {
                using var b = new SolidBrush(AccentSoft);
                g.FillPath(b, op);
            }
            else if (hov)
            {
                using var b = new SolidBrush(HoverBack);
                g.FillPath(b, op);
            }
            DrawText(g, L.Languages[i].label, sel ? _fSegBold : _fSeg, sel ? Accent : TextMain, _rcLangOpt[i], StringAlignment.Center, StringAlignment.Center);
        }
    }

    private void SetLanguage(string code)
    {
        code = L.Normalize(code);
        if (_settings.Language == code) return;
        _settings.Language = code;
        _settings.Save();
        L.Lang = code;
        Text = L.S("鲸耳") + " WhaleEar";
        if (_listening) _status = L.S("正在听… 把歌放出来吧");
        else if (_current == null) _status = L.S("点我开始听，或按一下 ") + HotkeyText(false);
        else _status = L.S("认出来了：") + _current;
        Invalidate();
    }
}
