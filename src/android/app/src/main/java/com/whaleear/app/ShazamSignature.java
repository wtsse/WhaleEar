package com.whaleear.app;

import android.util.Base64;

import java.io.ByteArrayOutputStream;
import java.util.ArrayList;
import java.util.List;

final class FrequencyPeak {
    int passNumber;
    int magnitude;        // unsigned 16
    int correctedFreqBin; // unsigned 16
}

final class ShazamSignature {
    static final String DATA_URI_PREFIX = "data:audio/vnd.shazam.sig;base64,";

    final int sampleRateHz;
    final int numberSamples;
    @SuppressWarnings("unchecked")
    final List<FrequencyPeak>[] bandPeaks = new List[]{new ArrayList<>(), new ArrayList<>(), new ArrayList<>(), new ArrayList<>()};

    ShazamSignature(int sampleRateHz, int numberSamples) {
        this.sampleRateHz = sampleRateHz;
        this.numberSamples = numberSamples;
    }

    int peakCount() {
        int n = 0;
        for (List<FrequencyPeak> b : bandPeaks) n += b.size();
        return n;
    }

    private static int crc32(byte[] data, int off, int len) {
        int crc = 0xFFFFFFFF;
        for (int i = off; i < off + len; i++) {
            crc ^= data[i] & 0xFF;
            for (int k = 0; k < 8; k++)
                crc = (crc & 1) != 0 ? (crc >>> 1) ^ 0xEDB88320 : crc >>> 1;
        }
        return crc ^ 0xFFFFFFFF;
    }

    private static void putU32(byte[] a, int off, int v) {
        a[off] = (byte) v;
        a[off + 1] = (byte) (v >>> 8);
        a[off + 2] = (byte) (v >>> 16);
        a[off + 3] = (byte) (v >>> 24);
    }

    private static void putU32(ByteArrayOutputStream o, int v) {
        o.write(v & 0xFF);
        o.write((v >>> 8) & 0xFF);
        o.write((v >>> 16) & 0xFF);
        o.write((v >>> 24) & 0xFF);
    }

    private static void putU16(ByteArrayOutputStream o, int v) {
        o.write(v & 0xFF);
        o.write((v >>> 8) & 0xFF);
    }

    byte[] encodeToBinary() {
        int sampleRateId;
        switch (sampleRateHz) {
            case 8000: sampleRateId = 1; break;
            case 11025: sampleRateId = 2; break;
            case 16000: sampleRateId = 3; break;
            case 32000: sampleRateId = 4; break;
            case 44100: sampleRateId = 5; break;
            case 48000: sampleRateId = 6; break;
            default: throw new IllegalStateException("unsupported sample rate");
        }

        ByteArrayOutputStream w = new ByteArrayOutputStream(4096);
        putU32(w, 0xcafe2580);       // magic
        putU32(w, 0);                // crc32 placeholder
        putU32(w, 0);                // size minus header placeholder
        putU32(w, 0x94119c00);
        putU32(w, 0); putU32(w, 0); putU32(w, 0);
        putU32(w, sampleRateId << 27);
        putU32(w, 0); putU32(w, 0);
        putU32(w, numberSamples + (int) (sampleRateHz * 0.24f));
        putU32(w, (15 << 19) + 0x40000);
        putU32(w, 0x40000000);
        putU32(w, 0);                // size placeholder

        for (int band = 0; band < 4; band++) {
            List<FrequencyPeak> peaks = bandPeaks[band];
            if (peaks.isEmpty()) continue;
            ByteArrayOutputStream pm = new ByteArrayOutputStream(peaks.size() * 5);
            int lastPass = 0;
            for (FrequencyPeak p : peaks) {
                int delta = p.passNumber - lastPass;
                if (delta >= 255) {
                    pm.write(0xff);
                    putU32(pm, p.passNumber);
                    delta = 0;
                }
                pm.write(delta & 0xFF);
                putU16(pm, p.magnitude);
                putU16(pm, p.correctedFreqBin);
                lastPass = p.passNumber;
            }
            byte[] buf = pm.toByteArray();
            putU32(w, 0x60030040 + band);
            putU32(w, buf.length);
            w.write(buf, 0, buf.length);
            int pad = (4 - buf.length % 4) % 4;
            for (int i = 0; i < pad; i++) w.write(0);
        }

        byte[] data = w.toByteArray();
        int sizeMinusHeader = data.length - 48;
        putU32(data, 8, sizeMinusHeader);
        putU32(data, 52, sizeMinusHeader);
        int crc = crc32(data, 8, data.length - 8);
        putU32(data, 4, crc);
        return data;
    }

    String encodeToUri() {
        return DATA_URI_PREFIX + Base64.encodeToString(encodeToBinary(), Base64.NO_WRAP);
    }
}
