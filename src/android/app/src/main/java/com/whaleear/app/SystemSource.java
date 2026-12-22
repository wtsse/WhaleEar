package com.whaleear.app;

import android.annotation.SuppressLint;
import android.media.AudioAttributes;
import android.media.AudioFormat;
import android.media.AudioPlaybackCaptureConfiguration;
import android.media.AudioRecord;
import android.media.projection.MediaProjection;

/** System/playback audio capture (Android 10+) feeding {@link AudioBus}. */
final class SystemSource {
    private static final int RATE = 16000;

    private Thread thread;
    private volatile boolean running;
    private AudioRecord rec;
    private volatile String lastError;

    @SuppressLint("MissingPermission")
    synchronized String start(AudioBus bus, MediaProjection mp) {
        if (running) return null;
        lastError = null;
        AudioRecord r;
        try {
            AudioPlaybackCaptureConfiguration cfg = new AudioPlaybackCaptureConfiguration.Builder(mp)
                    .addMatchingUsage(AudioAttributes.USAGE_MEDIA)
                    .addMatchingUsage(AudioAttributes.USAGE_GAME)
                    .addMatchingUsage(AudioAttributes.USAGE_UNKNOWN)
                    .addMatchingUsage(AudioAttributes.USAGE_ALARM)
                    .build();
            int min = AudioRecord.getMinBufferSize(RATE, AudioFormat.CHANNEL_IN_MONO, AudioFormat.ENCODING_PCM_16BIT);
            if (min <= 0) min = RATE;
            r = new AudioRecord.Builder()
                    .setAudioFormat(new AudioFormat.Builder()
                            .setEncoding(AudioFormat.ENCODING_PCM_16BIT)
                            .setSampleRate(RATE)
                            .setChannelMask(AudioFormat.CHANNEL_IN_MONO)
                            .build())
                    .setBufferSizeInBytes(Math.max(min, RATE))
                    .setAudioPlaybackCaptureConfig(cfg)
                    .build();
            if (r.getState() != AudioRecord.STATE_INITIALIZED) {
                r.release();
                lastError = Strings.t("系统声音录不了（这台设备不支持应用内音频捕捉）");
                return lastError;
            }
        } catch (Exception e) {
            lastError = Strings.t("系统声音录不了：") + e.getClass().getSimpleName();
            return lastError;
        }
        rec = r;
        running = true;
        final AudioRecord rec = r;
        try {
            rec.startRecording();
        } catch (Exception e) {
            running = false;
            lastError = Strings.t("系统声音启动失败");
            return lastError;
        }
        thread = new Thread(() -> {
            short[] buf = new short[2048];
            try {
                while (running) {
                    int n = rec.read(buf, 0, buf.length);
                    if (n > 0) bus.push(buf, n);
                    else if (n < 0) break;
                }
            } catch (Exception ignored) {
            }
        }, "whalear-system");
        thread.start();
        return null;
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
