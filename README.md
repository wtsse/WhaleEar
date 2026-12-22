# 鲸耳 WhaleEar

一个轻量的听歌识曲小工具：Windows 和安卓两个独立 App，点开就能用，界面只有三张卡。

- **Windows**：.NET 9 WinForms，单文件 exe（自包含，约 46 MB），可听**麦克风**、**电脑里正在放的声音**（WASAPI 回环）或两边都听；全局快捷键（默认 `Ctrl + Alt + K`，可在设置里改）。
- **安卓**：纯 Java（不依赖 AndroidX），minSdk 26（安卓 8.0），系统声音走 `AudioPlaybackCapture`（安卓 10+，需要一次录屏授权）；通知栏磁贴、长按图标的「听一听」快捷方式。

识别逻辑是一份自写的 Shazam 风格音频指纹：把 16 kHz 单声道音频做成频谱峰签名（12 秒约 800 个峰，签名约 4 KB），请求 Shazam 的 tag 接口拿歌名、歌手、封面。

| Windows 浅色 | Windows 深色 · 认出来了 | Windows 听歌中 |
| --- | --- | --- |
| ![](docs/win-light.png) | ![](docs/win-dark.png) | ![](docs/win-listening.png) |

（安卓版界面是同一个模子的手绘版，目前还没拍真机截图。）

## 怎么用

### Windows
1. 双击 `WhaleEar.exe`。
2. 第一张卡选来源：电脑声音 / 麦克风 / 两边都听。
3. 点「开始听」，或按全局快捷键（默认 `Ctrl + Alt + K`，设置里点一下 pill 就能改；默认组合被占用时会自动换一个可用的）。
4. 放歌，一般几秒到十几秒就会出结果：封面、歌名、歌手；可「在 Shazam 打开」或「复制歌名」。
5. 设置：白 / 黑灰主题，换背景图（本地图片，会复制到 `%APPDATA%\WhaleEar\`），清除背景。

命令行自检（开发用）：
- `WhaleEar.exe --shot out.png [light|dark] [idle|listening] [none|song] [背景图]` 渲染一张界面截图
- `WhaleEar.exe --live out.txt 26` 自动开始听 26 秒，把状态写进文件

### 安卓
1. 安装 APK，打开「鲸耳」。
2. 选来源 → 点「开始听」→ 弹窗给权限（麦克风 / 录屏授权）。
3. 放歌，听到后自动停；通知栏会显示「鲸耳在听系统声音」，可随时点「停止」。
4. 设置里可切白 / 黑灰、换背景图、点「添加通知栏磁贴」。

> ⚠️ 安卓版目前只在桌面 JVM 上交叉验证过识别引擎（同一段 12 秒音频，与 Windows 版得到同样的 807 个峰，并成功认出测试曲），**界面与录音尚未在真机上跑过**，欢迎反馈。

## 自己编译

### Windows
需要 .NET 9 SDK（Windows）。
```powershell
cd src/win
dotnet build WhaleEar/WhaleEar.csproj
dotnet publish WhaleEar/WhaleEar.csproj -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true -o ../../dist/win
```
调试工具（控制台）：`WhaleEar.Test <音频文件> [起始秒]`、`--sys <秒>`、`--mic <秒>`、`--vol [值|mute|unmute]`、`--dump16k <音频> <out.raw> [起始秒] [秒数]`。

### 安卓
需要 JDK 17、Android SDK（platform 35、build-tools 34/35）和 Gradle 8.11.1。
```powershell
cd src/android
$env:JAVA_HOME = '...jdk17'
$env:ANDROID_HOME = '...android-sdk'
gradle :app:assembleRelease    # 输出 app/build/outputs/apk/release/app-release.apk
```
`app/build.gradle.kts` 里的 `signingConfigs.self` 用的是本机 debug 证书，发布前请换成自己的签名，或把 `release.signingConfig` 删掉后自行签名。

### 引擎交叉验证（可选）
`src/jvmtest` 把安卓的引擎源码放到桌面 JVM 上跑。先在 Windows 上导出 12 秒音频：`WhaleEar.Test --dump16k blank_space.m4a pcm.raw 3 12`（s16le / 16 kHz / 单声道），然后：

```powershell
cd src/jvmtest
.\run.ps1 -Raw path\to\pcm.raw -Javac ...\javac.exe -Java ...\java.exe
```

脚本会从 `src/android` 自动拷引擎源、下载 `org.json`（json-20240303.jar）、带上 `android.util.Base64` 的小替身编译运行。实测与 C# 版同样 807 个峰 [51,134,288,334]，并认出测试曲（签名二进制有约 5% 字节因单精度/双精度 `log` 不同而略有差异，不影响识别）。

## 项目结构
```
src/
  win/
    WhaleEar.Core/   FFT、签名器、指纹编码、Shazam 客户端、录音（NAudio WASAPI 回环 / WaveIn）
    WhaleEar/        WinForms 界面（手绘三张卡）
    WhaleEar.Test/   控制台自检工具
  android/
    app/src/main/java/com/whaleear/app/
      ShazamSigner / ShazamSignature / ShazamClient / Fft2048 / UserAgents   引擎
      AudioBus / MicSource / SystemSource / CaptureService                  录音
      MainActivity / WhaleView / WhaleTile / Engine                          界面与流程
  jvmtest/           引擎的桌面 JVM 交叉验证
docs/                截图
```

## 隐私与声明
- **只在你点「开始听」的时候才录音**；不点不会在后台听。Windows 版结束即停；安卓版通知栏常驻「停止」。
- 不收集遥测、没有账号、没有自建服务器；音频只在内存里留最近 12 秒，取完指纹就丢。
- 指纹会发给 **Shazam 的接口**（Apple 旗下）用于识别——识别服务是它的，曲库和它的隐私政策归它管。本项目与 Apple / Shazam 没有关系，用的是其 App 的非公开接口，随时可能失效。
- 录音内容不会上传到别处；Windows 版设置和背景图只存在 `%APPDATA%\WhaleEar\`，安卓版只存在应用私有存储。
- 算法与请求头参考了开源项目 [SongRec](https://github.com/marin-m/SongRec)（GPL-3.0）。因此本项目同样以 **GPL-3.0** 发布，见 `LICENSE`。
- Windows 版使用了 [NAudio](https://github.com/naudio/NAudio)（MIT）。

## English
WhaleEar ("鲸耳") is a small, open-source music-identification tool for Windows and Android. Record from the microphone, from the system's playback (WASAPI loopback on Windows, AudioPlaybackCapture on Android 10+), or both; WhaleEar builds a Shazam-style audio fingerprint of the last 12 seconds and gets back the title, artist and cover art. Three-card hand-drawn UI, light and dark themes, custom background image, global hotkey on Windows, quick-settings tile on Android. No telemetry, no accounts, no server; audio is held in memory and discarded after fingerprinting. Fingerprints are sent to Shazam's unofficial API (not affiliated with Apple/Shazam). The fingerprinting algorithm and user-agent list follow SongRec (GPL-3.0), so this project is licensed under GPL-3.0. Build instructions are above.
