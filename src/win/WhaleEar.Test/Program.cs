using System.Diagnostics;
using WhaleEar.Core;

Console.OutputEncoding = System.Text.Encoding.UTF8;

if (args[0] == "--vol")
{
    using var en = new NAudio.CoreAudioApi.MMDeviceEnumerator();
    using var dev = en.GetDefaultAudioEndpoint(NAudio.CoreAudioApi.DataFlow.Render, NAudio.CoreAudioApi.Role.Multimedia);
    var vol = dev.AudioEndpointVolume;
    string? arg = args.Length > 1 ? args[1] : null;
    if (arg == "mute") vol.Mute = true;
    else if (arg == "unmute") vol.Mute = false;
    else if (arg != null && float.TryParse(arg, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v))
        vol.MasterVolumeLevelScalar = Math.Clamp(v, 0f, 1f);
    Console.WriteLine($"vol={vol.MasterVolumeLevelScalar:0.###} mute={vol.Mute}");
    return 0;
}

if (args[0] == "--dump16k")
{
    // 给安卓引擎的 JVM 交叉验证用：--dump16k <音频> <out.raw> [起始秒] [秒数]
    float[] pcm = AudioFile.DecodeToMono16k(args[1], 200);
    int start = args.Length > 3 ? (int)(float.Parse(args[3], System.Globalization.CultureInfo.InvariantCulture) * 16000) : 0;
    int secs = args.Length > 4 ? int.Parse(args[4]) : 12;
    var dump = new float[secs * 16000];
    for (int i = 0; i < dump.Length; i++) { int idx = start + i; dump[i] = idx >= 0 && idx < pcm.Length ? pcm[idx] : 0f; }
    var buf = new byte[dump.Length * 2];
    for (int i = 0; i < dump.Length; i++)
    {
        float v = dump[i] * 32767f;
        short s = v >= 32767f ? (short)32767 : v <= -32768f ? (short)-32768 : (short)v;
        buf[i * 2] = (byte)s; buf[i * 2 + 1] = (byte)(s >> 8);
    }
    File.WriteAllBytes(args[2], buf);
    var sig0 = ShazamSigner.Compute(dump);
    File.WriteAllText(args[2] + ".cs.b64", Convert.ToBase64String(sig0.EncodeToBinary()));
    Console.WriteLine($"dump {dump.Length} samples, peaks={sig0.PeakCount}, sigBytes={sig0.EncodeToBinary().Length}");
    return 0;
}
if (args.Length == 0)
{
    Console.WriteLine("用法: WhaleEar.Test <音频文件> [起始秒] | WhaleEar.Test --sys <秒> | WhaleEar.Test --mic <秒>");
    return 1;
}

float[] pcm16k;
if (args[0] == "--sys" || args[0] == "--mic")
{
    int secs = args.Length > 1 ? int.Parse(args[1]) : 8;
    using var cap = new LiveCapture();
    cap.Faulted += m => Console.WriteLine("[录音故障] " + m);
    cap.Start(args[0] == "--sys" ? ListenSource.System : ListenSource.Microphone);
    Console.WriteLine($"正在录 {secs} 秒…");
    await Task.Delay(secs * 1000 + 1500);
    pcm16k = cap.Snapshot16k(secs);
    cap.Stop();
    if (cap.LastError != null) Console.WriteLine("[错误] " + cap.LastError);
}
else
{
    Console.WriteLine("解码 " + args[0]);
    pcm16k = AudioFile.DecodeToMono16k(args[0], 200);
    Console.WriteLine($"得到 {pcm16k.Length} 个 16k 采样 ({pcm16k.Length / 16000.0:F1} 秒)");
}

float[] clip;
if (args.Length > 2 && args[0] != "--sys" && args[0] != "--mic")
{
    int start = (int)(float.Parse(args[2]) * 16000);
    clip = new float[12 * 16000];
    for (int i = 0; i < clip.Length; i++)
    {
        int idx = start + i;
        clip[i] = idx >= 0 && idx < pcm16k.Length ? pcm16k[idx] : 0f;
    }
}
else
{
    clip = AudioFile.Middle12Seconds(pcm16k);
}

var sw = Stopwatch.StartNew();
var sig = ShazamSigner.Compute(clip);
Console.WriteLine($"签名: {sig.PeakCount} 个峰 [{string.Join(", ", sig.BandPeaks.Select(b => b.Count))}]，用时 {sw.ElapsedMilliseconds} ms");
byte[] bin = sig.EncodeToBinary();
Console.WriteLine($"二进制签名 {bin.Length} 字节");

using var client = new ShazamClient();
sw.Restart();
try
{
    var match = await client.RecognizeAsync(sig);
    if (match == null) Console.WriteLine("HTTP " + client.LastStatusCode + " RAW: " + client.LastRawResponse);
    Console.WriteLine(match == null ? $"没认出来（{sw.ElapsedMilliseconds} ms）" : $"认出来了: {match.Title} — {match.Artist}  ({sw.ElapsedMilliseconds} ms)\n  cover: {match.CoverUrl}\n  url: {match.ShazamUrl}");
}
catch (Exception ex)
{
    Console.WriteLine("识别出错: " + ex.GetType().Name + ": " + ex.Message);
}
return 0;
