package com.whaleear.app;

import org.json.JSONArray;
import org.json.JSONObject;

import java.io.BufferedInputStream;
import java.io.ByteArrayOutputStream;
import java.io.IOException;
import java.io.InputStream;
import java.io.OutputStream;
import java.net.HttpURLConnection;
import java.net.URL;
import java.nio.charset.StandardCharsets;
import java.util.Random;
import java.util.UUID;

final class SongMatch {
    final String title;
    final String artist;
    final String coverUrl;
    final String shazamUrl;
    final String trackKey;

    SongMatch(String title, String artist, String coverUrl, String shazamUrl, String trackKey) {
        this.title = title == null ? "" : title;
        this.artist = artist == null ? "" : artist;
        this.coverUrl = coverUrl;
        this.shazamUrl = shazamUrl;
        this.trackKey = trackKey;
    }

    String line() {
        return artist == null || artist.isEmpty() ? title : title + " — " + artist;
    }
}

final class RateLimitedException extends Exception {
    RateLimitedException() { super(Strings.t("请求太频繁，被 Shazam 暂时限流了，过一会儿再试")); }
}

final class ShazamClient {
    private static final Random RND = new Random();
    String lastRawResponse;
    int lastStatusCode;

    private static String randomUserAgent() {
        return UserAgents.VALUES[RND.nextInt(UserAgents.VALUES.length)];
    }

    /** Returns null when Shazam has no match for the signature. Blocking — call off the main thread. */
    SongMatch recognize(ShazamSignature signature) throws IOException, RateLimitedException {
        String uri = signature.encodeToUri();
        long now = System.currentTimeMillis();
        int sampleMs = (int) ((long) signature.numberSamples * 1000L / signature.sampleRateHz);

        String json;
        try {
            JSONObject sig = new JSONObject();
            sig.put("samplems", sampleMs);
            sig.put("timestamp", now);
            sig.put("uri", uri);
            JSONObject geo = new JSONObject();
            geo.put("altitude", 300);
            geo.put("latitude", 45);
            geo.put("longitude", 2);
            JSONObject body = new JSONObject();
            body.put("geolocation", geo);
            body.put("signature", sig);
            body.put("timestamp", now);
            body.put("timezone", "Europe/Paris");
            json = body.toString();
        } catch (Exception e) {
            throw new IOException(e);
        }

        String uuid1 = UUID.randomUUID().toString().toUpperCase();
        String uuid2 = UUID.randomUUID().toString();
        String url = "https://amp.shazam.com/discovery/v5/en/US/android/-/tag/" + uuid1 + "/" + uuid2
                + "?sync=true&webv3=true&sampling=true&connected=&shazamapiversion=v3&sharehub=true&video=v3";

        HttpURLConnection c = (HttpURLConnection) new URL(url).openConnection();
        try {
            c.setRequestMethod("POST");
            c.setConnectTimeout(10000);
            c.setReadTimeout(20000);
            c.setDoOutput(true);
            c.setRequestProperty("User-Agent", randomUserAgent());
            c.setRequestProperty("Content-Language", "en_US");
            c.setRequestProperty("Content-Type", "application/json; charset=UTF-8");
            byte[] payload = json.getBytes(StandardCharsets.UTF_8);
            c.setFixedLengthStreamingMode(payload.length);
            try (OutputStream os = c.getOutputStream()) {
                os.write(payload);
            }
            int code = c.getResponseCode();
            lastStatusCode = code;
            if (code == 429) throw new RateLimitedException();
            if (code < 200 || code >= 300) throw new IOException(Strings.t("Shazam 返回 HTTP ") + code);
            String text = readAll(c.getInputStream());
            lastRawResponse = text.length() > 4000 ? text.substring(0, 4000) : text;
            return parseResponse(text);
        } finally {
            c.disconnect();
        }
    }

    private static String readAll(InputStream in) throws IOException {
        BufferedInputStream bis = new BufferedInputStream(in);
        ByteArrayOutputStream bo = new ByteArrayOutputStream();
        byte[] buf = new byte[8192];
        int r;
        while ((r = bis.read(buf)) > 0) bo.write(buf, 0, r);
        return bo.toString("UTF-8");
    }

    static SongMatch parseResponse(String json) {
        if (json == null || json.trim().isEmpty()) return null;
        try {
            JSONObject root = new JSONObject(json);
            JSONArray matches = root.optJSONArray("matches");
            if (matches == null || matches.length() == 0) return null;
            JSONObject m = matches.optJSONObject(0);
            if (m == null) return null;

            String title = str(m, "title");
            String artist = str(m, "subtitle");
            String cover = null, shazamUrl = null, key = null;

            JSONObject images = m.optJSONObject("images");
            if (images != null) cover = firstNonNull(str(images, "coverart"), str(images, "coverarthq"), str(images, "background"));
            shazamUrl = str(m, "url");
            if (m.has("id") && !m.isNull("id")) key = String.valueOf(m.get("id"));

            JSONObject track = root.optJSONObject("track");
            if (track != null) {
                if (title == null) title = str(track, "title");
                if (artist == null) artist = str(track, "subtitle");
                if (cover == null) {
                    JSONObject ti = track.optJSONObject("images");
                    if (ti != null) cover = firstNonNull(str(ti, "coverart"), str(ti, "coverarthq"), str(ti, "background"));
                }
                if (shazamUrl == null) {
                    JSONObject share = track.optJSONObject("share");
                    if (share != null) shazamUrl = str(share, "href");
                }
                if (key == null) key = str(track, "key");
            }

            JSONObject tracks = root.optJSONObject("tracks");
            if (title == null && key != null && tracks != null) {
                JSONObject tt = tracks.optJSONObject(key);
                if (tt != null) {
                    title = str(tt, "title");
                    if (artist == null) artist = str(tt, "subtitle");
                    if (cover == null) {
                        JSONObject ti2 = tt.optJSONObject("images");
                        if (ti2 != null) cover = str(ti2, "coverart");
                    }
                    if (shazamUrl == null) shazamUrl = str(tt, "url");
                }
            }

            if (title == null || title.isEmpty()) return null;
            return new SongMatch(title, artist == null ? "" : artist, cover, shazamUrl, key);
        } catch (Exception e) {
            return null;
        }
    }

    private static String firstNonNull(String... v) {
        for (String s : v) if (s != null) return s;
        return null;
    }

    private static String str(JSONObject o, String name) {
        if (o == null || !o.has(name) || o.isNull(name)) return null;
        Object v = o.opt(name);
        return v instanceof String ? (String) v : null;
    }

    /** Downloads the album art (small, 400x400 request). Returns null on failure. */
    byte[] downloadCover(String url) {
        if (url == null || url.isEmpty()) return null;
        HttpURLConnection c = null;
        try {
            c = (HttpURLConnection) new URL(url).openConnection();
            c.setConnectTimeout(10000);
            c.setReadTimeout(15000);
            c.setRequestProperty("User-Agent", randomUserAgent());
            if (c.getResponseCode() != 200) return null;
            return readBytes(c.getInputStream());
        } catch (Exception e) {
            return null;
        } finally {
            if (c != null) c.disconnect();
        }
    }

    static byte[] readBytes(InputStream in) throws IOException {
        BufferedInputStream bis = new BufferedInputStream(in);
        ByteArrayOutputStream bo = new ByteArrayOutputStream();
        byte[] buf = new byte[8192];
        int r;
        while ((r = bis.read(buf)) > 0) bo.write(buf, 0, r);
        return bo.toByteArray();
    }
}
