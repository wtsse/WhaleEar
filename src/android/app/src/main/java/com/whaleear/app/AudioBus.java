package com.whaleear.app;

/** Shared 16 kHz mono float ring buffer that every capture source feeds into. */
final class AudioBus {
    static final int RATE = 16000;
    private static final int CAP = RATE * 20; // last 20 seconds

    private final float[] buf = new float[CAP];
    private int writePos;
    private long total;       // samples written since last reset
    private volatile float level; // smoothed RMS in [0,1]
    private long lastPushAt;

    synchronized void reset() {
        writePos = 0;
        total = 0;
        level = 0;
        lastPushAt = 0;
    }

    /** Adds PCM16 mono samples straight at 16 kHz (may be called from two sources at once). */
    synchronized void push(short[] pcm, int n) {
        float sum = 0;
        for (int i = 0; i < n; i++) {
            float v = pcm[i] / 32768f;
            buf[writePos] = buf[writePos] + v > 1f ? 1f : (buf[writePos] + v < -1f ? -1f : buf[writePos] + v);
            writePos = (writePos + 1) % CAP;
            sum += v * v;
        }
        total += n;
        lastPushAt = System.currentTimeMillis();
        float rms = n > 0 ? (float) Math.sqrt(sum / n) : 0f;
        level = level * 0.85f + rms * 0.15f;
    }

    /** Adds mono samples recorded at another sample rate, downsampled to 16 kHz. */
    synchronized void pushResampled(short[] pcm, int n, int srcRate) {
        if (srcRate == RATE) { push(pcm, n); return; }
        double step = (double) srcRate / RATE;
        float sum = 0;
        int out = 0;
        for (double p = 0; p + 1 < n; p += step) {
            int i = (int) p;
            float frac = (float) (p - i);
            float v = (pcm[i] * (1 - frac) + pcm[i + 1] * frac) / 32768f;
            buf[writePos] = buf[writePos] + v > 1f ? 1f : (buf[writePos] + v < -1f ? -1f : buf[writePos] + v);
            writePos = (writePos + 1) % CAP;
            sum += v * v;
            out++;
        }
        total += out;
        lastPushAt = System.currentTimeMillis();
        float rms = out > 0 ? (float) Math.sqrt(sum / out) : 0f;
        level = level * 0.85f + rms * 0.15f;
    }

    synchronized long total() { return total; }

    synchronized long lastPushAt() { return lastPushAt; }

    float level() { return level; }

    /** The most recent {@code seconds} of audio (less if not enough was captured yet). */
    synchronized float[] snapshot(int seconds) {
        int want = (int) Math.min(total, (long) seconds * RATE);
        if (want <= 0) return new float[0];
        float[] out = new float[want];
        int start = ((writePos - want) % CAP + CAP) % CAP;
        int first = Math.min(want, CAP - start);
        System.arraycopy(buf, start, out, 0, first);
        if (first < want) System.arraycopy(buf, 0, out, first, want - first);
        return out;
    }
}
