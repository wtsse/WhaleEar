package android.util;

/** Desktop-JVM stand-in for the Android Base64 helper used by the engine classes. */
public class Base64 {
    public static final int NO_WRAP = 2;

    public static String encodeToString(byte[] data, int flags) {
        return java.util.Base64.getEncoder().encodeToString(data);
    }
}
