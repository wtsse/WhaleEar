namespace WhaleEar.Core;

/// <summary>Fixed-size 2048-point radix-2 complex FFT (in-place, bit-reversed DIT).</summary>
internal sealed class Fft2048
{
    public const int Size = 2048;
    private const int Bits = 11;

    private readonly int[] _rev = new int[Size];
    private readonly float[] _cos = new float[Size / 2];
    private readonly float[] _sin = new float[Size / 2];

    public Fft2048()
    {
        for (int i = 0; i < Size; i++)
        {
            int r = 0;
            for (int b = 0; b < Bits; b++)
                if ((i & (1 << b)) != 0) r |= 1 << (Bits - 1 - b);
            _rev[i] = r;
        }
        for (int i = 0; i < Size / 2; i++)
        {
            double a = -2.0 * Math.PI * i / Size;
            _cos[i] = (float)Math.Cos(a);
            _sin[i] = (float)Math.Sin(a);
        }
    }

    public void Transform(float[] re, float[] im)
    {
        const int n = Size;
        for (int i = 0; i < n; i++)
        {
            int j = _rev[i];
            if (j > i)
            {
                (re[i], re[j]) = (re[j], re[i]);
                (im[i], im[j]) = (im[j], im[i]);
            }
        }

        for (int len = 2; len <= n; len <<= 1)
        {
            int half = len >> 1;
            int step = n / len;
            for (int i = 0; i < n; i += len)
            {
                int k2 = 0;
                for (int k = 0; k < half; k++, k2 += step)
                {
                    float wr = _cos[k2], wi = _sin[k2];
                    int a = i + k, b = a + half;
                    float tr = re[b] * wr - im[b] * wi;
                    float ti = re[b] * wi + im[b] * wr;
                    re[b] = re[a] - tr;
                    im[b] = im[a] - ti;
                    re[a] += tr;
                    im[a] += ti;
                }
            }
        }
    }
}
