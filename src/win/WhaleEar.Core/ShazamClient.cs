using System.Net;
using System.Text;
using System.Text.Json;

namespace WhaleEar.Core;

public sealed record SongMatch(string Title, string Artist, string? CoverUrl, string? ShazamUrl, string? TrackKey, string? AppleMusicPreviewUrl = null, string? SpotifyUri = null)
{
    public override string ToString() => string.IsNullOrEmpty(Artist) ? Title : $"{Title} — {Artist}";
}

public sealed class RateLimitedException : Exception
{
    public RateLimitedException() : base(L.S("请求太频繁，被 Shazam 暂时限流了，过一会儿再试")) { }
}

public sealed class ShazamClient : IDisposable
{
    private readonly HttpClient _http;

    public string? LastStatusCode { get; private set; }
    public string? LastRawResponse { get; private set; }

    public ShazamClient()
    {
        var handler = new SocketsHttpHandler
        {
            AutomaticDecompression = DecompressionMethods.All,
            ConnectTimeout = TimeSpan.FromSeconds(10),
            PooledConnectionLifetime = TimeSpan.FromMinutes(5)
        };
        _http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(20) };
    }

    private static string RandomUserAgent()
    {
        var list = UserAgents.Values;
        return list[Random.Shared.Next(list.Length)];
    }

    /// <summary>Returns null when Shazam has no match for the signature.</summary>
    public async Task<SongMatch?> RecognizeAsync(ShazamSignature signature, CancellationToken ct = default)
    {
        string uri = signature.EncodeToUri();
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        int sampleMs = (int)(signature.NumberSamples / (float)signature.SampleRateHz * 1000f);

        var body = new
        {
            geolocation = new { altitude = 300, latitude = 45, longitude = 2 },
            signature = new { samplems = sampleMs, timestamp = now, uri },
            timestamp = now,
            timezone = "Europe/Paris"
        };
        string json = JsonSerializer.Serialize(body);

        string uuid1 = Guid.NewGuid().ToString().ToUpperInvariant();
        string uuid2 = Guid.NewGuid().ToString();
        string url = "https://amp.shazam.com/discovery/v5/en/US/android/-/tag/" + uuid1 + "/" + uuid2 +
                     "?sync=true&webv3=true&sampling=true&connected=&shazamapiversion=v3&sharehub=true&video=v3";

        using var req = new HttpRequestMessage(HttpMethod.Post, url);
        req.Version = HttpVersion.Version11;
        req.VersionPolicy = HttpVersionPolicy.RequestVersionExact;
        req.Headers.TryAddWithoutValidation("User-Agent", RandomUserAgent());
        req.Headers.TryAddWithoutValidation("Content-Language", "en_US");
        req.Content = new ByteArrayContent(Encoding.UTF8.GetBytes(json));
        req.Content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/json");

        using var resp = await _http.SendAsync(req, HttpCompletionOption.ResponseContentRead, ct).ConfigureAwait(false);
        LastStatusCode = ((int)resp.StatusCode).ToString();
        if ((int)resp.StatusCode == 429) throw new RateLimitedException();
        if (!resp.IsSuccessStatusCode)
            throw new HttpRequestException(L.S("Shazam 返回 HTTP ") + (int)resp.StatusCode);

        string text = await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
        LastRawResponse = text.Length > 4000 ? text.Substring(0, 4000) : text;
        return ParseResponse(text);
    }

    /// <summary>
    /// Parses a Shazam v5 "tag" response. Two shapes exist: older ones put title/subtitle directly in
    /// matches[i], newer ones return bare matches (id/offset) plus a top-level "track" object.
    /// </summary>
    public static SongMatch? ParseResponse(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        if (root.ValueKind != JsonValueKind.Object) return null;

        if (!root.TryGetProperty("matches", out var matches) || matches.ValueKind != JsonValueKind.Array || matches.GetArrayLength() == 0)
            return null;

        var m = matches[0];
        string? title = GetString(m, "title");
        string? artist = GetString(m, "subtitle");
        string? cover = null, shazamUrl = null, key = null, preview = null, spotify = null;

        if (m.TryGetProperty("images", out var images) && images.ValueKind == JsonValueKind.Object)
            cover = GetString(images, "coverart") ?? GetString(images, "coverarthq") ?? GetString(images, "background");
        shazamUrl = GetString(m, "url");
        if (m.TryGetProperty("id", out var idEl))
            key = idEl.ValueKind == JsonValueKind.String ? idEl.GetString() : idEl.GetRawText();

        if (root.TryGetProperty("track", out var track) && track.ValueKind == JsonValueKind.Object)
        {
            title ??= GetString(track, "title");
            artist ??= GetString(track, "subtitle");
            if (string.IsNullOrEmpty(cover) && track.TryGetProperty("images", out var ti) && ti.ValueKind == JsonValueKind.Object)
                cover = GetString(ti, "coverart") ?? GetString(ti, "coverarthq") ?? GetString(ti, "background");
            if (track.TryGetProperty("share", out var share) && share.ValueKind == JsonValueKind.Object)
                shazamUrl ??= GetString(share, "href");
            key ??= GetString(track, "key");
            preview = GetTrackPreview(track);
        }

        if (title == null && key != null &&
            root.TryGetProperty("tracks", out var tracks) && tracks.ValueKind == JsonValueKind.Object &&
            tracks.TryGetProperty(key, out var tt) && tt.ValueKind == JsonValueKind.Object)
        {
            title = GetString(tt, "title");
            artist ??= GetString(tt, "subtitle");
            if (string.IsNullOrEmpty(cover) && tt.TryGetProperty("images", out var ti2) && ti2.ValueKind == JsonValueKind.Object)
                cover = GetString(ti2, "coverart");
            if (string.IsNullOrEmpty(shazamUrl))
                shazamUrl = GetString(tt, "url");
            preview = GetTrackPreview(tt);
        }

        if (string.IsNullOrEmpty(title)) return null;
        return new SongMatch(title!, artist ?? "", cover, shazamUrl, key, preview, spotify);
    }

    private static string? GetTrackPreview(JsonElement track)
    {
        // hub.actions[type=="applemusicplay"] + providers/options often contain a direct preview/uri.
        if (!track.TryGetProperty("hub", out var hub) || hub.ValueKind != JsonValueKind.Object) return null;
        if (hub.TryGetProperty("actions", out var actions) && actions.ValueKind == JsonValueKind.Array)
        {
            foreach (var a in actions.EnumerateArray())
            {
                if (a.ValueKind != JsonValueKind.Object) continue;
                string? name = GetString(a, "name");
                if (name == "apple" && a.TryGetProperty("id", out var id))
                    return "https://itunes.apple.com/us/podcast/id" + id.GetString() + ".m4a";
                if (name == "apple" && a.TryGetProperty("uri", out var uri))
                    return GetString(a, "uri");
            }
        }
        return null;
    }

    private static string? GetString(JsonElement el, string name)
    {
        if (el.ValueKind != JsonValueKind.Object) return null;
        if (!el.TryGetProperty(name, out var v)) return null;
        return v.ValueKind == JsonValueKind.String ? v.GetString() : null;
    }

    public async Task<byte[]?> DownloadCoverAsync(string url, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(url)) return null;
        using var req = new HttpRequestMessage(HttpMethod.Get, url);
        req.Version = HttpVersion.Version11;
        req.VersionPolicy = HttpVersionPolicy.RequestVersionExact;
        req.Headers.TryAddWithoutValidation("User-Agent", RandomUserAgent());
        try
        {
            using var resp = await _http.SendAsync(req, ct).ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode) return null;
            return await resp.Content.ReadAsByteArrayAsync(ct).ConfigureAwait(false);
        }
        catch
        {
            return null;
        }
    }

    public void Dispose() => _http.Dispose();
}
