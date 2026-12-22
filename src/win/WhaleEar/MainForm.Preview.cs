using WhaleEar.Core;

namespace WhaleEar;

internal sealed partial class MainForm
{
    /// <summary>Only used by the --shot preview mode to fake UI states without audio.</summary>
    internal void ApplyPreview(string? theme, bool listening, SongMatch? match, string? bgPath)
    {
        if (theme == "dark" || theme == "light") _settings.Theme = theme;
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
        if (listening) _status = "正在听… 把歌放出来吧";
        Invalidate();
    }

    /// <summary>Only used by the --live self-test mode.</summary>
    internal void StartListeningForTest() => StartListening();

    internal (string status, string title, string artist, bool cover, bool listening) TestState =>
        (_status, _current?.Title ?? "", _current?.Artist ?? "", _cover != null, _listening);
}
