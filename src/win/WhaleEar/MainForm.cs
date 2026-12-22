using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using WhaleEar.Core;

namespace WhaleEar;

internal sealed partial class MainForm : Form
{
    private const int WmHotkey = 0x0312;
    private const int HotkeyId = 0x5748;
    private const uint ModAlt = 0x1, ModControl = 0x2, ModShift = 0x4, ModWin = 0x8, ModNoRepeat = 0x4000;

    [DllImport("user32.dll")] private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
    [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
    [DllImport("user32.dll")] private static extern bool ReleaseCapture();
    [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
    [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    private const float DesignW = 440f, DesignH = 704f;

    private enum Hot
    {
        None, Header, Close, Min, Src0, Src1, Src2, Big, Open, Copy,
        ThLight, ThDark, BgPick, BgClear, Hotkey, Lang, Lang0, Lang1, Lang2, Lang3
    }

    private readonly AppSettings _settings;
    private readonly LiveCapture _capture = new();
    private readonly ShazamClient _client = new();
    private readonly System.Windows.Forms.Timer _animTimer = new() { Interval = 40 };

    private float S = 1f;
    private bool _useRegion = true;
    private Hot _hover = Hot.None;

    private RectangleF _rcHeader, _rcClose, _rcMin;
    private RectangleF _rcCard1, _rcCard2, _rcCard3;
    private RectangleF _rcSrc0, _rcSrc1, _rcSrc2, _rcBig;
    private RectangleF _rcCover, _rcOpen, _rcCopy;
    private RectangleF _rcThLight, _rcThDark, _rcBgPick, _rcBgClear, _rcHotkey, _rcLang;
    private RectangleF _rcLangPanel;
    private readonly RectangleF[] _rcLangOpt = new RectangleF[4];

    // Fonts
    private Font _fLogo = null!, _fTitle = null!, _fSub = null!, _fCardTitle = null!;
    private Font _fSeg = null!, _fSegBold = null!, _fBig = null!, _fStatus = null!;
    private Font _fSong = null!, _fArtist = null!, _fBtn = null!, _fSmall = null!, _fGlyph = null!;

    // Runtime state
    private bool _listening;
    private CancellationTokenSource? _cts;
    private string _status = "";
    private SongMatch? _current;
    private Image? _cover;
    private Image? _background;
    private float _phase;
    private bool _capturingHotkey;
    private bool _langMenuOpen;
}
