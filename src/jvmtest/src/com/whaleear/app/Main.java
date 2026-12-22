package com.whaleear.app;

import java.nio.file.Files;
import java.nio.file.Paths;

/** Desktop cross-check for the Android engine: reads s16le 16k mono, signs it, asks Shazam. */
public class Main {
    public static void main(String[] a) throws Exception {
        byte[] raw = Files.readAllBytes(Paths.get(a[0]));
        int n = raw.length / 2;
        float[] pcm = new float[n];
        for (int i = 0; i < n; i++) {
            short s = (short) ((raw[2 * i] & 0xFF) | (raw[2 * i + 1] << 8));
            pcm[i] = s / 32768f;
        }
        long t0 = System.currentTimeMillis();
        ShazamSignature sig = ShazamSigner.compute(pcm, n);
        long t1 = System.currentTimeMillis();
        System.out.println("peaks=" + sig.peakCount() + " bands=" + sig.bandPeaks[0].size() + "," + sig.bandPeaks[1].size()
                + "," + sig.bandPeaks[2].size() + "," + sig.bandPeaks[3].size() + " signMs=" + (t1 - t0));
        long tb = System.currentTimeMillis();
        byte[] bin = sig.encodeToBinary();
        System.out.println("sigBytes=" + bin.length + " encodeMs=" + (System.currentTimeMillis() - tb));
        Files.write(Paths.get(a[0] + ".java.b64"), sig.encodeToUri().getBytes());

        ShazamClient c = new ShazamClient();
        long t2 = System.currentTimeMillis();
        SongMatch m = c.recognize(sig);
        long t3 = System.currentTimeMillis();
        if (m == null) {
            System.out.println("no match, http=" + c.lastStatusCode + " raw=" + c.lastRawResponse);
        } else {
            System.out.println("MATCH: " + m.title + " — " + m.artist + "  (" + (t3 - t2) + " ms)");
            System.out.println("cover=" + m.coverUrl);
            System.out.println("url=" + m.shazamUrl);
            if (m.coverUrl != null) {
                byte[] cover = c.downloadCover(m.coverUrl);
                System.out.println("coverBytes=" + (cover == null ? -1 : cover.length));
            }
        }
    }
}
