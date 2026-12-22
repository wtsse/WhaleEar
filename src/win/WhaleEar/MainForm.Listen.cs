using System.Diagnostics;
using WhaleEar.Core;

namespace WhaleEar;

internal sealed partial class MainForm
{
    private void ToggleListening()
    {
        if (_listening) StopListening(); else StartListening();
    }

    private void StartListening()
    {
        if (_listening) return;
        _capture.Start((ListenSource)_settings.Source);
        if (_capture.LastError != null)
        {
            _listening = false;
            _status = _capture.LastError;
            Invalidate();
            return;
        }
        _listening = true;
        _phase = 0f;
        _status = L.S("正在听… 把歌放出来吧");
        _cts = new CancellationTokenSource();
        _animTimer.Start();
        _ = ListenLoopAsync(_cts.Token);
        Invalidate();
    }

    private void StopListening()
    {
        if (!_listening) return;
        _listening = false;
        _animTimer.Stop();
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = null;
        _capture.Stop();
        _status = L.S("停下了 · 点我开始");
        Invalidate();
    }

    private async Task ListenLoopAsync(CancellationToken ct)
    {
        try
        {
            await Task.Delay(3000, ct).ConfigureAwait(false);
            while (!ct.IsCancellationRequested)
            {
                float[] pcm = _capture.Snapshot16k(12);
                ShazamSignature sig = await Task.Run(() => ShazamSigner.Compute(pcm), ct).ConfigureAwait(false);
                if (ct.IsCancellationRequested) break;

                if (sig.PeakCount < 30)
                {
                    SetStatus(L.S("这边没什么声音，声音开大点或换个声源试试"));
                }
                else
                {
                    try
                    {
                        SongMatch? match = await _client.RecognizeAsync(sig, ct).ConfigureAwait(false);
                        if (match != null) OnMatch(match);
                        else if (_current == null) SetStatus(L.S("还没认出来，接着听…"));
                    }
                    catch (OperationCanceledException) { throw; }
                    catch (RateLimitedException ex)
                    {
                        SetStatus(ex.Message);
                        await Task.Delay(4000, ct).ConfigureAwait(false);
                    }
                    catch (HttpRequestException ex) { SetStatus(L.S("网络不太顺：") + ex.Message); }
                    catch (Exception ex) { SetStatus(L.S("识别时出了点问题：") + ex.Message); }
                }
                await Task.Delay(2500, ct).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) { }
        catch (ObjectDisposedException) { }
        catch (Exception ex) { SetStatus(L.S("听的过程出了点问题：") + ex.Message); }
    }

    private void SetStatus(string text)
    {
        if (IsDisposed) return;
        if (InvokeRequired)
        {
            try { BeginInvoke(() => SetStatus(text)); } catch { }
            return;
        }
        _status = text;
        Invalidate();
    }

    private void OnMatch(SongMatch match)
    {
        if (IsDisposed) return;
        if (InvokeRequired)
        {
            try { BeginInvoke(() => OnMatch(match)); } catch { }
            return;
        }
        bool same = _current != null && _current.Title == match.Title && _current.Artist == match.Artist;
        _current = match;
        _status = L.S("认出来了：") + match;
        if (!same)
        {
            _cover?.Dispose();
            _cover = null;
            _ = LoadCoverAsync(match);
        }
        Invalidate();
    }

    private async Task LoadCoverAsync(SongMatch match)
    {
        if (string.IsNullOrEmpty(match.CoverUrl)) return;
        byte[]? bytes = await _client.DownloadCoverAsync(match.CoverUrl).ConfigureAwait(false);
        if (bytes == null || bytes.Length == 0) return;
        Image? img;
        try
        {
            using var ms = new MemoryStream(bytes);
            using var tmp = Image.FromStream(ms);
            img = new Bitmap(tmp);
        }
        catch { return; }
        if (IsDisposed) { img.Dispose(); return; }
        try
        {
            BeginInvoke(() =>
            {
                if (_current == match) { _cover?.Dispose(); _cover = img; Invalidate(); }
                else img.Dispose();
            });
        }
        catch { img.Dispose(); }
    }

    private void OnAnimTick(object? sender, EventArgs e)
    {
        if (!_listening) { _animTimer.Stop(); return; }
        _phase += 0.16f;
        if (_phase > MathF.PI * 400f) _phase -= MathF.PI * 400f;
        Invalidate();
    }

    private void OnCaptureFault(string message)
    {
        if (IsDisposed) return;
        if (InvokeRequired)
        {
            try { BeginInvoke(() => OnCaptureFault(message)); } catch { }
            return;
        }
        if (_listening) StopListening();
        _status = message;
        Invalidate();
    }

    // ---------- settings actions ----------

    private void SetSource(int src)
    {
        if (_settings.Source == src && !_listening) return;
        bool was = _listening;
        if (was) StopListening();
        _settings.Source = src;
        _settings.Save();
        if (was) StartListening();
        Invalidate();
    }

    private void SetTheme(string theme)
    {
        if (_settings.Theme == theme) return;
        _settings.Theme = theme;
        _settings.Save();
        Invalidate();
    }

    private void PickBackground()
    {
        using var dlg = new OpenFileDialog
        {
            Title = L.S("选一张本地图片当背景"),
            Filter = L.S("图片") + " (*.jpg;*.jpeg;*.png;*.bmp;*.gif)|*.jpg;*.jpeg;*.png;*.bmp;*.gif|" + L.S("所有文件") + "|*.*",
            CheckFileExists = true
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            Directory.CreateDirectory(AppSettings.Dir);
            string ext = Path.GetExtension(dlg.FileName);
            foreach (var old in Directory.GetFiles(AppSettings.Dir, "background.*")) { try { File.Delete(old); } catch { } }
            string dest = Path.Combine(AppSettings.Dir, "background" + ext);
            File.Copy(dlg.FileName, dest, true);
            using var fs = File.OpenRead(dest);
            using var tmp = Image.FromStream(fs);
            _background = new Bitmap(tmp);
            _settings.BackgroundImage = dest;
            _settings.Save();
            _status = L.S("背景换好了");
        }
        catch (Exception ex)
        {
            _status = L.S("这张图打不开：") + ex.Message;
        }
        Invalidate();
    }

    private void ClearBackground()
    {
        _background?.Dispose();
        _background = null;
        try
        {
            if (Directory.Exists(AppSettings.Dir))
                foreach (var old in Directory.GetFiles(AppSettings.Dir, "background.*")) { try { File.Delete(old); } catch { } }
        }
        catch { }
        _settings.BackgroundImage = null;
        _settings.Save();
        _status = L.S("背景清掉了");
        Invalidate();
    }

    private void LoadBackground()
    {
        string? path = _settings.BackgroundImage;
        if (string.IsNullOrEmpty(path) || !File.Exists(path)) return;
        try
        {
            using var fs = File.OpenRead(path);
            using var tmp = Image.FromStream(fs);
            _background = new Bitmap(tmp);
        }
        catch { _background = null; }
    }

    private void OpenShazam()
    {
        string url = string.IsNullOrEmpty(_current?.ShazamUrl) ? "https://www.shazam.com" : _current!.ShazamUrl!;
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
        catch { _status = L.S("没能打开浏览器"); Invalidate(); }
    }

    private void CopySong()
    {
        if (_current == null) return;
        try
        {
            string text = _current.Artist.Length > 0 ? $"{_current.Title} - {_current.Artist}" : _current.Title;
            Clipboard.SetText(text);
            _status = L.S("歌名已复制");
        }
        catch { }
        Invalidate();
    }
}
