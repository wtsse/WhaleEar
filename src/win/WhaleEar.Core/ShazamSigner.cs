namespace WhaleEar.Core;

/// <summary>
/// Port of SongRec's SignatureGenerator (Shazam-style spectrogram peaks, 16 kHz mono input).
/// </summary>
public sealed class ShazamSigner
{
    public const int SampleRate = 16000;
    private const int Hop = 128;
    private const int Bins = 1025;
    private const int Rows = 256;

    private readonly short[] _ring = new short[2048];
    private int _ringIndex;
    private readonly float[] _windowed = new float[2048];
    private readonly float[] _fftRe = new float[2048];
    private readonly float[] _fftIm = new float[2048];
    private readonly float[] _hanning = new float[2048];
    private readonly Fft2048 _fft = new();

    private readonly float[] _fftOutputs = new float[Rows * Bins];
    private int _fftIndex;
    private readonly float[] _spreadOutputs = new float[Rows * Bins];
    private int _spreadIndex;
    private uint _numSpread;
    private ShazamSignature? _signature;

    public ShazamSigner()
    {
        for (int i = 0; i < 2048; i++)
            _hanning[i] = (float)(0.5 * (1.0 - Math.Cos(2.0 * Math.PI * (i + 1) / 2048.0)));
    }

    /// <summary>Computes a signature from float mono 16 kHz samples in [-1, 1].</summary>
    public static ShazamSignature Compute(ReadOnlySpan<float> mono16k)
    {
        var signer = new ShazamSigner();
        int n = mono16k.Length;
        var sig = new ShazamSignature(SampleRate, (uint)n);
        signer._signature = sig;

        var chunk = new short[Hop];
        int pos = 0;
        while (pos + Hop <= n)
        {
            for (int i = 0; i < Hop; i++)
            {
                float v = mono16k[pos + i] * 32767f;
                chunk[i] = v >= 32767f ? (short)32767 : v <= -32768f ? (short)-32768 : (short)v;
            }
            pos += Hop;

            signer.DoFft(chunk);
            signer.DoPeakSpreading();
            signer._numSpread++;
            if (signer._numSpread >= 46) signer.DoPeakRecognition();
        }
        return sig;
    }

    private void DoFft(ReadOnlySpan<short> samples)
    {
        for (int i = 0; i < Hop; i++) _ring[_ringIndex + i] = samples[i];
        _ringIndex = (_ringIndex + Hop) & 2047;

        for (int i = 0; i < 2048; i++)
        {
            _windowed[i] = _ring[(i + _ringIndex) & 2047] * _hanning[i];
            _fftRe[i] = _windowed[i];
            _fftIm[i] = 0f;
        }

        _fft.Transform(_fftRe, _fftIm);

        int row = _fftIndex * Bins;
        for (int i = 0; i < Bins; i++)
        {
            float mag = (_fftRe[i] * _fftRe[i] + _fftIm[i] * _fftIm[i]) / 131072f;
            _fftOutputs[row + i] = MathF.Max(mag, 0.0000000001f);
        }
        _fftIndex = (_fftIndex + 1) & 255;
    }

    private static readonly int[] TimeFormers = [1, 3, 6];

    private void DoPeakSpreading()
    {
        int src = ((_fftIndex - 1) & 255) * Bins;
        int dst = _spreadIndex * Bins;

        for (int i = 0; i < Bins; i++) _spreadOutputs[dst + i] = _fftOutputs[src + i];

        for (int pos = 0; pos <= 1022; pos++)
        {
            float v = _spreadOutputs[dst + pos];
            float a = _spreadOutputs[dst + pos + 1];
            float b = _spreadOutputs[dst + pos + 2];
            if (a > v) v = a;
            if (b > v) v = b;
            _spreadOutputs[dst + pos] = v;
        }

        // Time-domain spreading into rows 1, 3 and 6 hops back.
        foreach (int former in TimeFormers)
        {
            int fdst = ((_spreadIndex - former) & 255) * Bins;
            for (int pos = 0; pos < Bins; pos++)
            {
                float v = _spreadOutputs[dst + pos];
                if (v > _spreadOutputs[fdst + pos]) _spreadOutputs[fdst + pos] = v;
            }
        }

        _spreadIndex = (_spreadIndex + 1) & 255;
    }

    private static readonly int[] FreqNeighbors = [-10, -7, -4, -3, 1, 2, 5, 8];
    private static readonly int[] TimeNeighbors = [-53, -45, 165, 172, 179, 186, 193, 200, 214, 221, 228, 235, 242, 249];

    private void DoPeakRecognition()
    {
        var sig = _signature!;
        int fft46 = ((_fftIndex - 46) & 255) * Bins;
        int spread49 = ((_spreadIndex - 49) & 255) * Bins;

        for (int bin = 10; bin <= 1014; bin++)
        {
            float mag = _fftOutputs[fft46 + bin];
            if (mag < 1f / 64f) continue;
            if (mag < _spreadOutputs[spread49 + bin - 1]) continue;

            float maxNeighbor = 0f;
            foreach (int off in FreqNeighbors)
            {
                float v = _spreadOutputs[spread49 + bin + off];
                if (v > maxNeighbor) maxNeighbor = v;
            }
            if (mag <= maxNeighbor) continue;

            float maxOther = maxNeighbor;
            foreach (int off in TimeNeighbors)
            {
                int row = ((_spreadIndex + off) & 255) * Bins;
                float v = _spreadOutputs[row + bin - 1];
                if (v > maxOther) maxOther = v;
            }
            if (mag <= maxOther) continue;

            uint fftPassNumber = _numSpread - 46;

            const float floor = 1f / 64f;
            float peakMag = MathF.Max(MathF.Log(mag), floor) * 1477.3f + 6144f;
            float before = MathF.Max(MathF.Log(_fftOutputs[fft46 + bin - 1]), floor) * 1477.3f + 6144f;
            float after = MathF.Max(MathF.Log(_fftOutputs[fft46 + bin + 1]), floor) * 1477.3f + 6144f;

            float variation1 = peakMag * 2f - before - after;
            if (variation1 <= 0f) continue;
            float variation2 = (after - before) * 32f / variation1;

            int corrected = bin * 64 + (int)variation2;
            if (corrected < 0 || corrected > 65535) continue;

            float freqHz = corrected * (16000f / 2f / 1024f / 64f);
            int band;
            int f = (int)freqHz;
            if (f >= 250 && f <= 519) band = 0;
            else if (f >= 520 && f <= 1449) band = 1;
            else if (f >= 1450 && f <= 3499) band = 2;
            else if (f >= 3500 && f <= 5500) band = 3;
            else continue;

            if (peakMag < 0) continue;
            sig.BandPeaks[band].Add(new FrequencyPeak
            {
                PassNumber = fftPassNumber,
                Magnitude = (ushort)MathF.Min(peakMag, 65535f),
                CorrectedFrequencyBin = (ushort)corrected
            });
        }
    }
}
