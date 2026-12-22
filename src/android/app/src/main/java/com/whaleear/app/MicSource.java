package com.whaleear.app;

import android.annotation.SuppressLint;
import android.media.AudioFormat;
import android.media.AudioRecord;
import android.media.MediaRecorder;

/** Microphone capture thread feeding {@link AudioBus}. */
final class MicSource {
    private static final int REQ = 16000;

    private Thread thread;
    private volatile boolean running;
    private AudioRecord rec;
    private int rate = REQ;
    private volatile String lastError;

    synchronized String start(AudioBus bus) {
        if (running) return null;
        lastError = null;
        AudioRecord r = create(REQ);
        if (r == null) { rate = 48000; r = create(48000); }
        if (r == null) { rate = 44100; r = create(44100); }
        if (r == null) { lastError = Strings.t("麦克风打不开"); return lastError; }
        rec = r;
        running = true;
        final AudioRecord rec = r;
        final int srcRate = rate;
        try { rec.startRecording(); } catch (Exception e) { running = false; lastError = Strings.t("麦克风启动失败"); return lastError; }
        thread = new Thread(() -> {
            short[] buf = new short[2048];
            try {
                while (running) {
                    int n = rec.read(buf, 0, buf.length);
                    if (n > 0) bus.pushResampled(buf, n, srcRate);
                    else if (n < 0) break;
                }
            } catch (Exception ignored) {
            }
        }, "whalear-mic");
        thread.start();
        return null;
    }

    @SuppressLint("MissingPermission")
    private static AudioRecord create(int rate) {
        try {
            int min = AudioRecord.getMinBufferSize(rate, AudioFormat.CHANNEL_IN_MONO, AudioFormat.ENCODING_PCM_16BIT);
            if (min <= 0) min = rate;
            int size = Math.max(min, rate);
            AudioRecord r = new AudioRecord(MediaRecorder.AudioSource.MIC, rate,
                    AudioFormat.CHANNEL_IN_MONO, AudioFormat.ENCODING_PCM_16BIT, size);
            if (r.getState() != AudioRecord.STATE_INITIALIZED) { r.release(); return null; }
            return r;
        } catch (Exception e) {
            return null;
        }
    }

    synchronized void stop() {
        running = false;
        AudioRecord r = rec;
        rec = null;
        if (r != null) {
            try { r.stop(); } catch (Exception ignored) {}
            r.release();
        }
        thread = null;
    }

    boolean isRunning() { return running; }
    String lastError() { return lastError; }
}
