package com.whaleear.app;

/** Process-wide shared state between the UI and the capture service. */
final class Engine {
    private Engine() {}

    static final AudioBus BUS = new AudioBus();
    static final ShazamClient CLIENT = new ShazamClient();

    /** True while {@link CaptureService} is alive with a working MediaProjection. */
    static volatile boolean systemRunning;
    /** Human-readable reason the last system-audio attempt failed, if any. */
    static volatile String systemError;

    static final int SOURCE_SYSTEM = 0;
    static final int SOURCE_MIC = 1;
    static final int SOURCE_BOTH = 2;
}
