using System.Buffers.Binary;
using NAudio.Wave;

namespace WhaleEar.Core;

public enum ListenSource
{
    System = 0,
    Microphone = 1,
    Both = 2
}

/// <summary>Captures the PC's playing audio (WASAPI loopback) and/or the microphone into ring buffers.</summary>
public sealed class LiveCapture : IDisposable
{
    private WasapiRecorder? _sysRec;
    private WaveIn? _micRec;
    private RingBuffer? _sysRing;
    private RingBuffer? _micRing;
    private int _sysRate;
    private int _micRate;
    private RingBuffer? _levelRing;
    private int _levelRate;

    public ListenSource Source { get; private set; }
    public bool IsRunning => _sysRec != null || _micRec != null;
    public string? LastError { get; private set; }
    public event Action<string>? Faulted;

    public void Start(ListenSource source)
    {
        Stop();
        Source = source;
        LastError = null;
        _levelRing = null;
        if (source is ListenSource.System or ListenSource.Both) StartSystem();
        if (source is ListenSource.Microphone or ListenSource.Both) StartMic();
    }

    public void Stop()
    {
        try { _sysRec?.StopRecording(); } catch { }
        try { _micRec?.StopRecording(); } catch { }
        try { _sysRec?.Dispose(); } catch { }
        try { _micRec?.Dispose(); } catch { }
        _sysRec = null;
        _micRec = null;
        _sysRing = null;
        _micRing = null;
    }

    private void StartSystem()
    {
        try
        {
            var rec = new WasapiRecorderBuilder().WithLoopbackCapture().WithSharedMode().Build();
            var fmt = rec.WaveFormat;
            _sysRate = fmt.SampleRate;
            _sysRing = new RingBuffer(_sysRate * 14);
            _levelRate = _sysRate;
            _levelRing = new RingBuffer(_sysRate);
            rec.DataAvailable += (buffer, flags, devicePosition, qpcPosition) =>
            {
                try
                {
                    var mono = ToMono(buffer, fmt);
                    _sysRing?.Write(mono);
                    _levelRing?.Write(mono);
                }
                catch { }
            };
            rec.RecordingStopped += (_, e) =>
            {
                if (e.Exception != null)
                {
                    LastError = L.S("电脑声音录制中断：") + e.Exception.Message;
                    Faulted?.Invoke(LastError);
                }
            };
            rec.StartRecording();
            _sysRec = rec;
        }
        catch (Exception ex)
        {
            LastError = L.S("无法录制电脑声音：") + ex.Message;
            Faulted?.Invoke(LastError);
        }
    }

    private void StartMic()
    {
        try
        {
            var mic = new WaveIn
            {
                WaveFormat = new WaveFormat(16000, 16, 1),
                BufferMilliseconds = 100,
                NumberOfBuffers = 3
            };
            _micRate = 16000;
            _micRing = new RingBuffer(_micRate * 14);
            if (_levelRing == null) { _levelRate = _micRate; _levelRing = new RingBuffer(_micRate); }
            mic.DataAvailable += (_, e) =>
            {
                try
                {
                    int n = e.BytesRecorded / 2;
                    var mono = new float[n];
                    for (int i = 0; i < n; i++)
                        mono[i] = BinaryPrimitives.ReadInt16LittleEndian(e.Buffer.AsSpan(i * 2, 2)) / 32768f;
                    _micRing?.Write(mono);
                    _levelRing?.Write(mono);
                }
                catch { }
            };
            mic.RecordingStopped += (_, e) =>
            {
                if (e.Exception != null)
                {
                    LastError = L.S("麦克风录制中断：") + e.Exception.Message;
                    Faulted?.Invoke(LastError);
                }
            };
            mic.StartRecording();
            _micRec = mic;
        }
        catch (Exception ex)
        {
            LastError = L.S("无法使用麦克风：") + ex.Message;
            Faulted?.Invoke(LastError);
        }
    }

    private static float[] ToMono(ReadOnlySpan<byte> data, WaveFormat fmt)
    {
        int ch = Math.Max(1, fmt.Channels);
        int bits = fmt.BitsPerSample;
        bool isFloat = fmt.Encoding == WaveFormatEncoding.IeeeFloat ||
                       (fmt.Encoding == WaveFormatEncoding.Extensible && bits == 32);
        int bytesPerSample = bits / 8;
        if (bytesPerSample <= 0) bytesPerSample = 4;
        int frames = data.Length / (bytesPerSample * ch);
        var mono = new float[frames];

        if (isFloat && bits == 32)
        {
            for (int f = 0; f < frames; f++)
            {
                float s = 0;
                for (int c = 0; c < ch; c++) s += BinaryPrimitives.ReadSingleLittleEndian(data.Slice((f * ch + c) * 4, 4));
                mono[f] = s / ch;
            }
        }
        else if (bits == 16)
        {
            for (int f = 0; f < frames; f++)
            {
                float s = 0;
                for (int c = 0; c < ch; c++) s += BinaryPrimitives.ReadInt16LittleEndian(data.Slice((f * ch + c) * 2, 2));
                mono[f] = s / ch / 32768f;
            }
        }
        else if (bits == 24)
        {
            for (int f = 0; f < frames; f++)
            {
                float s = 0;
                for (int c = 0; c < ch; c++)
                {
                    int off = (f * ch + c) * 3;
                    int v = data[off] | (data[off + 1] << 8) | ((sbyte)data[off + 2] << 16);
                    s += v;
                }
                mono[f] = s / ch / 8388608f;
            }
        }
        else if (bits == 32)
        {
            for (int f = 0; f < frames; f++)
            {
                double s = 0;
                for (int c = 0; c < ch; c++)
                    s += BinaryPrimitives.ReadInt32LittleEndian(data.Slice((f * ch + c) * 4, 4));
                mono[f] = (float)(s / ch / 2147483648.0);
            }
        }
        return mono;
    }

    /// <summary>Latest <paramref name="seconds"/> seconds mixed down to mono 16 kHz.</summary>
    public float[] Snapshot16k(int seconds)
    {
        int want = seconds * ShazamSigner.SampleRate;
        var acc = new float[want];
        int used = 0;

        if (_sysRing != null && _sysRate > 0)
        {
            var raw = _sysRing.Snapshot(_sysRate * seconds);
            var rs = Resampler.Resample(raw, _sysRate, ShazamSigner.SampleRate);
            for (int i = 0; i < want && i < rs.Length; i++) acc[i] += rs[i];
            used++;
        }
        if (_micRing != null && _micRate > 0)
        {
            var raw = _micRing.Snapshot(_micRate * seconds);
            var rs = _micRate == ShazamSigner.SampleRate ? raw : Resampler.Resample(raw, _micRate, ShazamSigner.SampleRate);
            for (int i = 0; i < want && i < rs.Length; i++) acc[i] += rs[i];
            used++;
        }
        if (used > 1) for (int i = 0; i < want; i++) acc[i] /= used;
        return acc;
    }

    /// <summary>RMS level 0..1 of the most recent ~100 ms.</summary>
    public float GetLevel()
    {
        var ring = _levelRing;
        if (ring == null || _levelRate <= 0) return 0;
        var buf = ring.Snapshot(_levelRate / 10);
        double sum = 0;
        foreach (float s in buf) sum += s * s;
        return (float)Math.Sqrt(sum / buf.Length);
    }

    public void Dispose() => Stop();
}
