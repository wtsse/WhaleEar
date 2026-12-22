using NAudio.Wave;

namespace WhaleEar.Core;

/// <summary>High-quality-ish windowed-sinc resampler (mono float).</summary>
public static class Resampler
{
    public static float[] Resample(float[] input, int inRate, int outRate)
    {
        if (inRate == outRate) return (float[])input.Clone();
        if (input.Length == 0) return [];
        int outLen = (int)((long)input.Length * outRate / inRate);
        var output = new float[outLen];
        double ratio = (double)inRate / outRate;
        double cutoff = Math.Min(1.0, (double)outRate / inRate);
        double halfWidth = 3.0 / cutoff;

        for (int i = 0; i < outLen; i++)
        {
            double pos = i * ratio;
            int lo = (int)Math.Ceiling(pos - halfWidth);
            int hi = (int)Math.Floor(pos + halfWidth);
            double sum = 0, wsum = 0;
            for (int k = lo; k <= hi; k++)
            {
                if (k < 0 || k >= input.Length) continue;
                double d = pos - k;
                double x = d * cutoff;
                double sinc = Math.Abs(x) < 1e-9 ? 1.0 : Math.Sin(Math.PI * x) / (Math.PI * x);
                double w = sinc * (0.5 * (1.0 + Math.Cos(Math.PI * d / halfWidth)));
                sum += w * input[k];
                wsum += w;
            }
            output[i] = wsum > 1e-9 ? (float)(sum / wsum) : 0f;
        }
        return output;
    }
}

/// <summary>Fixed-capacity circular buffer of float samples.</summary>
public sealed class RingBuffer
{
    private readonly float[] _buf;
    private readonly object _lock = new();
    private long _written;

    public int Capacity => _buf.Length;

    public RingBuffer(int capacity)
    {
        _buf = new float[Math.Max(1, capacity)];
    }

    public void Write(ReadOnlySpan<float> samples)
    {
        lock (_lock)
        {
            foreach (float s in samples)
            {
                _buf[_written % _buf.Length] = s;
                _written++;
            }
        }
    }

    public long TotalWritten { get { lock (_lock) return _written; } }

    /// <summary>Returns the latest <paramref name="count"/> samples in chronological order (zero-padded at the front if not enough yet).</summary>
    public float[] Snapshot(int count)
    {
        lock (_lock)
        {
            var result = new float[count];
            long available = Math.Min(_written, count);
            long start = _written - available;
            long skip = count - available;
            for (long i = 0; i < available; i++)
            {
                long idx = (start + i) % _buf.Length;
                result[skip + i] = _buf[idx];
            }
            return result;
        }
    }
}

public static class AudioFile
{
    /// <summary>Decodes any Media Foundation-supported file (mp3/m4a/wav/flac/…) to mono 16 kHz float.</summary>
    public static float[] DecodeToMono16k(string path, int maxSeconds = 120)
    {
        using var reader = new MediaFoundationReader(path);
        return DecodeReader(reader, maxSeconds);
    }

    public static float[] DecodeReader(WaveStream stream, int maxSeconds)
    {
        var sp = stream.ToSampleProvider();
        int ch = sp.WaveFormat.Channels;
        int rate = sp.WaveFormat.SampleRate;
        var mono = new List<float>(rate * Math.Min(maxSeconds, 30));
        var buf = new float[rate * ch];
        int read;
        while ((read = sp.Read(buf.AsSpan())) > 0)
        {
            int frames = read / ch;
            for (int f = 0; f < frames; f++)
            {
                float s = 0f;
                for (int c = 0; c < ch; c++) s += buf[f * ch + c];
                mono.Add(s / ch);
            }
            if (mono.Count > maxSeconds * rate) break;
        }
        return Resampler.Resample(mono.ToArray(), rate, ShazamSigner.SampleRate);
    }

    /// <summary>Takes up to 12 s of mono 16 kHz samples from the middle of a longer buffer.</summary>
    public static float[] Middle12Seconds(float[] mono16k)
    {
        const int window = 12 * ShazamSigner.SampleRate;
        if (mono16k.Length <= window)
        {
            var padded = new float[window];
            Array.Copy(mono16k, padded, mono16k.Length);
            return padded;
        }
        int middle = mono16k.Length / 2;
        var slice = new float[window];
        Array.Copy(mono16k, middle - 6 * ShazamSigner.SampleRate, slice, 0, window);
        return slice;
    }
}
