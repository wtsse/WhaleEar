package com.whaleear.app;

/** Port of SongRec's SignatureGenerator (Shazam-style spectrogram peaks, 16 kHz mono input). */
final class ShazamSigner {
    static final int SAMPLE_RATE = 16000;
    private static final int HOP = 128;
    private static final int BINS = 1025;
    private static final int ROWS = 256;

    private static final int[] TIME_FORMERS = {1, 3, 6};
    private static final int[] FREQ_NEIGHBORS = {-10, -7, -4, -3, 1, 2, 5, 8};
    private static final int[] TIME_NEIGHBORS = {-53, -45, 165, 172, 179, 186, 193, 200, 214, 221, 228, 235, 242, 249};

    private final short[] ring = new short[2048];
    private int ringIndex;
    private final float[] windowed = new float[2048];
    private final float[] fftRe = new float[2048];
    private final float[] fftIm = new float[2048];
    private final float[] hanning = new float[2048];
    private final Fft2048 fft = new Fft2048();

    private final float[] fftOutputs = new float[ROWS * BINS];
    private int fftIndex;
    private final float[] spreadOutputs = new float[ROWS * BINS];
    private int spreadIndex;
    private int numSpread;
    private ShazamSignature signature;

    ShazamSigner() {
        for (int i = 0; i < 2048; i++)
            hanning[i] = (float) (0.5 * (1.0 - Math.cos(2.0 * Math.PI * (i + 1) / 2048.0)));
    }

    /** Computes a signature from float mono 16 kHz samples in [-1, 1]. */
    static ShazamSignature compute(float[] mono16k, int n) {
        ShazamSigner signer = new ShazamSigner();
        ShazamSignature sig = new ShazamSignature(SAMPLE_RATE, n);
        signer.signature = sig;

        short[] chunk = new short[HOP];
        int pos = 0;
        while (pos + HOP <= n) {
            for (int i = 0; i < HOP; i++) {
                float v = mono16k[pos + i] * 32767f;
                chunk[i] = v >= 32767f ? (short) 32767 : v <= -32768f ? (short) -32768 : (short) v;
            }
            pos += HOP;

            signer.doFft(chunk);
            signer.doPeakSpreading();
            signer.numSpread++;
            if (signer.numSpread >= 46) signer.doPeakRecognition();
        }
        return sig;
    }

    private void doFft(short[] samples) {
        for (int i = 0; i < HOP; i++) ring[ringIndex + i] = samples[i];
        ringIndex = (ringIndex + HOP) & 2047;

        for (int i = 0; i < 2048; i++) {
            windowed[i] = ring[(i + ringIndex) & 2047] * hanning[i];
            fftRe[i] = windowed[i];
            fftIm[i] = 0f;
        }

        fft.transform(fftRe, fftIm);

        int row = fftIndex * BINS;
        for (int i = 0; i < BINS; i++) {
            float mag = (fftRe[i] * fftRe[i] + fftIm[i] * fftIm[i]) / 131072f;
            fftOutputs[row + i] = Math.max(mag, 0.0000000001f);
        }
        fftIndex = (fftIndex + 1) & 255;
    }

    private void doPeakSpreading() {
        int src = ((fftIndex - 1) & 255) * BINS;
        int dst = spreadIndex * BINS;

        System.arraycopy(fftOutputs, src, spreadOutputs, dst, BINS);

        for (int pos = 0; pos <= 1022; pos++) {
            float v = spreadOutputs[dst + pos];
            float a = spreadOutputs[dst + pos + 1];
            float b = spreadOutputs[dst + pos + 2];
            if (a > v) v = a;
            if (b > v) v = b;
            spreadOutputs[dst + pos] = v;
        }

        for (int former : TIME_FORMERS) {
            int fdst = ((spreadIndex - former) & 255) * BINS;
            for (int pos = 0; pos < BINS; pos++) {
                float v = spreadOutputs[dst + pos];
                if (v > spreadOutputs[fdst + pos]) spreadOutputs[fdst + pos] = v;
            }
        }

        spreadIndex = (spreadIndex + 1) & 255;
    }

    private void doPeakRecognition() {
        ShazamSignature sig = signature;
        int fft46 = ((fftIndex - 46) & 255) * BINS;
        int spread49 = ((spreadIndex - 49) & 255) * BINS;

        for (int bin = 10; bin <= 1014; bin++) {
            float mag = fftOutputs[fft46 + bin];
            if (mag < 1f / 64f) continue;
            if (mag < spreadOutputs[spread49 + bin - 1]) continue;

            float maxNeighbor = 0f;
            for (int off : FREQ_NEIGHBORS) {
                float v = spreadOutputs[spread49 + bin + off];
                if (v > maxNeighbor) maxNeighbor = v;
            }
            if (mag <= maxNeighbor) continue;

            float maxOther = maxNeighbor;
            for (int off : TIME_NEIGHBORS) {
                int row = ((spreadIndex + off) & 255) * BINS;
                float v = spreadOutputs[row + bin - 1];
                if (v > maxOther) maxOther = v;
            }
            if (mag <= maxOther) continue;

            int fftPassNumber = numSpread - 46;

            final float floor = 1f / 64f;
            float peakMag = Math.max((float) Math.log(mag), floor) * 1477.3f + 6144f;
            float before = Math.max((float) Math.log(fftOutputs[fft46 + bin - 1]), floor) * 1477.3f + 6144f;
            float after = Math.max((float) Math.log(fftOutputs[fft46 + bin + 1]), floor) * 1477.3f + 6144f;

            float variation1 = peakMag * 2f - before - after;
            if (variation1 <= 0f) continue;
            float variation2 = (after - before) * 32f / variation1;

            int corrected = bin * 64 + (int) variation2;
            if (corrected < 0 || corrected > 65535) continue;

            float freqHz = corrected * (16000f / 2f / 1024f / 64f);
            int band;
            int f = (int) freqHz;
            if (f >= 250 && f <= 519) band = 0;
            else if (f >= 520 && f <= 1449) band = 1;
            else if (f >= 1450 && f <= 3499) band = 2;
            else if (f >= 3500 && f <= 5500) band = 3;
            else continue;

            if (peakMag < 0) continue;
            FrequencyPeak p = new FrequencyPeak();
            p.passNumber = fftPassNumber;
            p.magnitude = (int) Math.min(peakMag, 65535f);
            p.correctedFreqBin = corrected;
            sig.bandPeaks[band].add(p);
        }
    }
}
