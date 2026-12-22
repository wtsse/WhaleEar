using WhaleEar.Core;

namespace WhaleEar;

internal sealed partial class MainForm
{
    /// <summary>Only used by the --shot preview mode to fake UI states without audio.</summary>
    internal void ApplyPreview(string? theme, bool listening, SongMatch? match, string? bgPath, string? lang = null, bool menu = false)
    {
        if (theme == "dark" || theme == "light") _settings.Theme = theme;
        if (!string.IsNullOrEmpty(lang))
        {
            _settings.Language = L.Normalize(lang);
            L.Lang = _settings.Language;
            Text = L.S("鲸耳") + " WhaleEar";
        }
        _listening = listening;
        if (match != null) _current = match;
        if (!string.IsNullOrEmpty(bgPath) && File.Exists(bgPath))
        {
            try
            {
                using var fs = File.OpenRead(bgPath);
                using var tmp = Image.FromStream(fs);
                _background = new Bitmap(tmp);
            }
            catch { }
        }
        _langMenuOpen = menu;
        if (listening) _status = L.S("正在听… 把歌放出来吧");
        else _status = L.S("点我开始听，或按一下 ") + HotkeyText(false);
        Invalidate();
    }

    /// <summary>Only used by the --live self-test mode.</summary>
    internal void StartListeningForTest() => StartListening();

    internal (string status, string title, string artist, bool cover, bool listening) TestState =>
        (_status, _current?.Title ?? "", _current?.Artist ?? "", _cover != null, _listening);
}
