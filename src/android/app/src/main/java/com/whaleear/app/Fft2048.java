package com.whaleear.app;

/** Fixed-size 2048-point radix-2 complex FFT (in-place, bit-reversed DIT). */
final class Fft2048 {
    static final int SIZE = 2048;
    private static final int BITS = 11;

    private final int[] rev = new int[SIZE];
    private final float[] cos = new float[SIZE / 2];
    private final float[] sin = new float[SIZE / 2];

    Fft2048() {
        for (int i = 0; i < SIZE; i++) {
            int r = 0;
            for (int b = 0; b < BITS; b++)
                if ((i & (1 << b)) != 0) r |= 1 << (BITS - 1 - b);
            rev[i] = r;
        }
        for (int i = 0; i < SIZE / 2; i++) {
            double a = -2.0 * Math.PI * i / SIZE;
            cos[i] = (float) Math.cos(a);
            sin[i] = (float) Math.sin(a);
        }
    }

    void transform(float[] re, float[] im) {
        final int n = SIZE;
        for (int i = 0; i < n; i++) {
            int j = rev[i];
            if (j > i) {
                float t = re[i]; re[i] = re[j]; re[j] = t;
                t = im[i]; im[i] = im[j]; im[j] = t;
            }
        }
        for (int len = 2; len <= n; len <<= 1) {
            int half = len >> 1;
            int step = n / len;
            for (int i = 0; i < n; i += len) {
                int k2 = 0;
                for (int k = 0; k < half; k++, k2 += step) {
                    float wr = cos[k2], wi = sin[k2];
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
