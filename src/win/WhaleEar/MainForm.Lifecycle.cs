using WhaleEar.Core;

namespace WhaleEar;

internal sealed partial class MainForm
{
    public MainForm()
    {
        _settings = AppSettings.Load();
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        DoubleBuffered = true;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        Text = L.S("鲸耳") + " WhaleEar";
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Color.FromArgb(244, 246, 252);
        CreateFonts();
        LoadBackground();
        _status = L.S("点我开始听，或按一下 ") + HotkeyText(false);
        _capture.Faulted += OnCaptureFault;
        _animTimer.Tick += OnAnimTick;
    }

    private void CreateFonts()
    {
        const string ui = "Microsoft YaHei UI";
        _fLogo = new Font("Segoe UI Symbol", 11.5f, FontStyle.Bold, GraphicsUnit.Point);
        _fTitle = new Font(ui, 14.5f, FontStyle.Bold, GraphicsUnit.Point);
        _fSub = new Font(ui, 8.25f, FontStyle.Regular, GraphicsUnit.Point);
        _fCardTitle = new Font(ui, 9.75f, FontStyle.Bold, GraphicsUnit.Point);
        _fSeg = new Font(ui, 9.25f, FontStyle.Regular, GraphicsUnit.Point);
        _fSegBold = new Font(ui, 9.25f, FontStyle.Bold, GraphicsUnit.Point);
        _fBig = new Font(ui, 14f, FontStyle.Bold, GraphicsUnit.Point);
        _fStatus = new Font(ui, 9f, FontStyle.Regular, GraphicsUnit.Point);
        _fSong = new Font(ui, 13f, FontStyle.Bold, GraphicsUnit.Point);
        _fArtist = new Font(ui, 10f, FontStyle.Regular, GraphicsUnit.Point);
        _fBtn = new Font(ui, 8.75f, FontStyle.Bold, GraphicsUnit.Point);
        _fSmall = new Font(ui, 8.25f, FontStyle.Regular, GraphicsUnit.Point);
        _fGlyph = new Font("Segoe UI Symbol", 11f, FontStyle.Regular, GraphicsUnit.Point);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        int pref = 2;
        try { _useRegion = DwmSetWindowAttribute(Handle, 33, ref pref, sizeof(int)) != 0; }
        catch { _useRegion = true; }
        ApplyWindowSize();
        if (!ApplyHotkey()) _status = L.S("快捷键被别的程序占了，点「设置」里的快捷键换一个");
        if (_useRegion) UpdateRegion();
    }

    private void ApplyWindowSize()
    {
        S = DeviceDpi / 96f;
        var size = new Size((int)MathF.Round(DesignW * S), (int)MathF.Round(DesignH * S));
        if (ClientSize != size) ClientSize = size;
        RecalcLayout();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (ClientSize.Width <= 0 || ClientSize.Height <= 0) return;
        S = DeviceDpi / 96f;
        RecalcLayout();
        if (_useRegion) UpdateRegion();
    }

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        ApplyWindowSize();
        Invalidate();
    }

    private void UpdateRegion()
    {
        if (ClientSize.Width <= 0 || ClientSize.Height <= 0) return;
        using var path = RoundRect(new RectangleF(0, 0, ClientSize.Width, ClientSize.Height), 20 * S);
        var old = Region;
        Region = new Region(path);
        old?.Dispose();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _listening = false;
        _animTimer.Stop();
        _cts?.Cancel();
        _capture.Dispose();
        _client.Dispose();
        if (IsHandleCreated) UnregisterHotKey(Handle, HotkeyId);
        _cover?.Dispose();
        _background?.Dispose();
        base.OnFormClosing(e);
    }

    // ---------- global hotkey ----------

    private static readonly (uint mods, uint vk)[] HotkeyFallbacks =
    [
        (ModControl | ModAlt, 0x4B),             // Ctrl+Alt+K
        (ModControl | ModAlt | ModShift, 0x4C),  // Ctrl+Alt+Shift+L
        (ModControl | ModAlt | ModShift, 0x4B),  // Ctrl+Alt+Shift+K
        (ModAlt | ModShift, 0x4C),               // Alt+Shift+L
        (ModControl | ModAlt, 0x4A),             // Ctrl+Alt+J
    ];

    private bool ApplyHotkey()
    {
        if (!IsHandleCreated) return true;
        UnregisterHotKey(Handle, HotkeyId);
        if (RegisterHotKey(Handle, HotkeyId, (uint)_settings.HotkeyMods | ModNoRepeat, (uint)_settings.HotkeyVk)) return true;

        // the old default Ctrl+Alt+L is often taken by another app (1409 ERROR_HOTKEY_ALREADY_REGISTERED):
        // fall back to a free combination and remember it
        if (_settings.HotkeyMods == (ModControl | ModAlt) && _settings.HotkeyVk == 0x4C)
        {
            foreach (var (mods, vk) in HotkeyFallbacks)
            {
                if (RegisterHotKey(Handle, HotkeyId, mods | ModNoRepeat, vk))
                {
                    _settings.HotkeyMods = (int)mods;
                    _settings.HotkeyVk = (int)vk;
                    _settings.Save();
                    return true;
                }
            }
        }
        return false;
    }

    private static string KeyName(int vk)
    {
        if (vk >= 0x30 && vk <= 0x39) return ((char)vk).ToString();
        if (vk >= 0x41 && vk <= 0x5A) return ((char)vk).ToString();
        if (vk >= 0x70 && vk <= 0x7B) return "F" + (vk - 0x6F);
        return ((Keys)vk).ToString();
    }

    private string HotkeyText(bool capturing)
    {
        if (capturing) return L.S("按下新的按键…");
        var parts = new List<string>();
        int m = _settings.HotkeyMods;
        if ((m & ModControl) != 0) parts.Add("Ctrl");
        if ((m & ModAlt) != 0) parts.Add("Alt");
        if ((m & ModShift) != 0) parts.Add("Shift");
        if ((m & ModWin) != 0) parts.Add("Win");
        parts.Add(KeyName(_settings.HotkeyVk));
        return string.Join(" + ", parts);
    }

    private void BeginHotkeyCapture()
    {
        _capturingHotkey = true;
        UnregisterHotKey(Handle, HotkeyId);
        Activate();
        Invalidate();
    }

    private void SetHotkey(int mods, int vk)
    {
        _capturingHotkey = false;
        _settings.HotkeyMods = mods;
        _settings.HotkeyVk = vk;
        _settings.Save();
        bool ok = ApplyHotkey();
        _status = ok ? L.S("快捷键换成 ") + HotkeyText(false) : L.S("这个组合被别的程序占了，换一个试试");
        Invalidate();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (!_capturingHotkey) return base.ProcessCmdKey(ref msg, keyData);

        Keys key = keyData & Keys.KeyCode;
        if (key == Keys.Escape)
        {
            _capturingHotkey = false;
            ApplyHotkey();
            Invalidate();
            return true;
        }
        if (key == Keys.None || key == Keys.Menu || key == Keys.LMenu || key == Keys.RMenu ||
            key == Keys.ControlKey || key == Keys.LControlKey || key == Keys.RControlKey ||
            key == Keys.ShiftKey || key == Keys.LShiftKey || key == Keys.RShiftKey ||
            key == Keys.LWin || key == Keys.RWin || key == Keys.Apps)
            return true;

        uint mods = 0;
        if ((keyData & Keys.Control) != 0) mods |= ModControl;
        if ((keyData & Keys.Alt) != 0) mods |= ModAlt;
        if ((keyData & Keys.Shift) != 0) mods |= ModShift;
        bool fnKey = key >= Keys.F1 && key <= Keys.F12;
        if (mods == 0 && !fnKey) return true;
        SetHotkey((int)mods, (int)key);
        return true;
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WmHotkey && m.WParam.ToInt32() == HotkeyId && !_capturingHotkey)
        {
            ToggleListening();
            return;
        }
        base.WndProc(ref m);
    }
}
