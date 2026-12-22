using System.Buffers.Binary;
using System.Text;

namespace WhaleEar.Core;

public struct FrequencyPeak
{
    public uint PassNumber;
    public ushort Magnitude;
    public ushort CorrectedFrequencyBin;
}

public sealed class ShazamSignature
{
    public const string DataUriPrefix = "data:audio/vnd.shazam.sig;base64,";

    public int SampleRateHz { get; }
    public uint NumberSamples { get; }
    public List<FrequencyPeak>[] BandPeaks { get; } = [new(), new(), new(), new()];

    public ShazamSignature(int sampleRateHz)
    {
        SampleRateHz = sampleRateHz;
        NumberSamples = 0;
    }

    public ShazamSignature(int sampleRateHz, uint numberSamples)
    {
        SampleRateHz = sampleRateHz;
        NumberSamples = numberSamples;
    }

    public IEnumerable<FrequencyPeak> AllPeaks()
    {
        foreach (var band in BandPeaks) foreach (var p in band) yield return p;
    }

    public int PeakCount
    {
        get { int n = 0; foreach (var b in BandPeaks) n += b.Count; return n; }
    }

    private static uint Crc32(ReadOnlySpan<byte> data)
    {
        uint crc = 0xFFFFFFFFu;
        foreach (byte b in data)
        {
            crc ^= b;
            for (int k = 0; k < 8; k++)
                crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320u : crc >> 1;
        }
        return crc ^ 0xFFFFFFFFu;
    }

    public byte[] EncodeToBinary()
    {
        int sampleRateId = SampleRateHz switch
        {
            8000 => 1, 11025 => 2, 16000 => 3, 32000 => 4, 44100 => 5, 48000 => 6,
            _ => throw new InvalidOperationException("unsupported sample rate")
        };

        var ms = new MemoryStream(4096);
        using (var w = new BinaryWriter(ms, Encoding.UTF8, leaveOpen: true))
        {
            w.Write(0xcafe2580u);
            w.Write(0u); // crc32 placeholder
            w.Write(0u); // size minus header placeholder
            w.Write(0x94119c00u);
            w.Write(0u); w.Write(0u); w.Write(0u);
            w.Write((uint)sampleRateId << 27);
            w.Write(0u); w.Write(0u);
            w.Write(NumberSamples + (uint)(SampleRateHz * 0.24f));
            w.Write((15u << 19) + 0x40000u);

            w.Write(0x40000000u);
            w.Write(0u); // size placeholder

            for (int band = 0; band < 4; band++)
            {
                var peaks = BandPeaks[band];
                if (peaks.Count == 0) continue;

                using var pm = new MemoryStream(peaks.Count * 5);
                using (var pw = new BinaryWriter(pm, Encoding.UTF8, leaveOpen: true))
                {
                    uint lastPass = 0;
                    foreach (var p in peaks)
                    {
                        uint delta = p.PassNumber - lastPass;
                        if (delta >= 255)
                        {
                            pw.Write((byte)0xff);
                            pw.Write(p.PassNumber);
                            delta = 0;
                        }
                        pw.Write((byte)delta);
                        pw.Write(p.Magnitude);
                        pw.Write(p.CorrectedFrequencyBin);
                        lastPass = p.PassNumber;
                    }
                }
                byte[] buf = pm.ToArray();
                w.Write(0x60030040u + (uint)band);
                w.Write((uint)buf.Length);
                w.Write(buf);
                int pad = (4 - buf.Length % 4) % 4;
                for (int i = 0; i < pad; i++) w.Write((byte)0);
            }
        }

        byte[] data = ms.ToArray();
        uint sizeMinusHeader = (uint)(data.Length - 48);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(8), sizeMinusHeader);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(52), sizeMinusHeader);
        uint crc = Crc32(data.AsSpan(8));
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(4), crc);
        return data;
    }

    public string EncodeToUri() => DataUriPrefix + Convert.ToBase64String(EncodeToBinary());
}
