# 鲸耳 WhaleEar

[简体中文](#简体中文) · [繁體中文](#繁體中文) · [English](#english) · [日本語](#日本語)

一个轻量的听歌识曲小工具：Windows 和安卓两个独立 App，点开就能用，界面只有三张卡。

- **Windows**：.NET 9 WinForms，单文件 exe（自包含，约 46 MB），可听**麦克风**、**电脑里正在放的声音**（WASAPI 回环）或两边都听；全局快捷键（默认 `Ctrl + Alt + K`，可在设置里改）。
- **安卓**：纯 Java（不依赖 AndroidX），minSdk 26（安卓 8.0），系统声音走 `AudioPlaybackCapture`（安卓 10+，需要一次录屏授权）；通知栏磁贴、长按图标的「听一听」快捷方式。
- **四门语言**：简体中文 / 繁體中文 / English / 日本語，在「设置 → 语言」里随时切。

识别逻辑是一份自写的 Shazam 风格音频指纹：把 16 kHz 单声道音频做成频谱峰签名（12 秒约 800 个峰，签名约 4 KB），请求 Shazam 的 tag 接口拿歌名、歌手、封面。

> 🤖 **AI 生成声明**：本项目的代码（Windows 版 .NET / 安卓版 Java）、构建脚本和这份 README 全部由 AI 编写，人类提出需求并做真机测试。有任何 bug 请开 Issue。

| Windows 浅色 | Windows 深色 · 认出来了 | Windows 听歌中 |
| --- | --- | --- |
| ![](docs/win-light.png) | ![](docs/win-dark.png) | ![](docs/win-listening.png) |

| English | 日本語 | 繁體中文 | 语言菜单 |
| --- | --- | --- | --- |
| ![](docs/lang-en.png) | ![](docs/lang-ja.png) | ![](docs/lang-zh-TW.png) | ![](docs/lang-menu.png) |

（安卓版界面是同一个模子的手绘版，目前还没拍真机截图。）

## 简体中文

### 怎么用

**Windows**
1. 双击 `WhaleEar.exe`。
2. 第一张卡选来源：电脑声音 / 麦克风 / 两边都听。
3. 点「开始听」，或按全局快捷键（默认 `Ctrl + Alt + K`，设置里点一下就能改；默认组合被占用时会自动换一个可用的）。
4. 放歌，一般几秒到十几秒就会出结果：封面、歌名、歌手；可「在 Shazam 打开」或「复制歌名」。
5. 设置：白 / 黑灰主题，换背景图（本地图片，会复制到 `%APPDATA%\WhaleEar\`），清除背景，改快捷键，切语言。

命令行自检（开发用）：
- `WhaleEar.exe --shot out.png [light|dark] [idle|listening|menu] [none|song] [背景图|none] [zh-CN|zh-TW|en|ja]` 渲染一张界面截图
- `WhaleEar.exe --live out.txt 26` 自动开始听 26 秒，把状态写进文件

**安卓**
1. 安装 APK，打开「鲸耳」。
2. 选来源 → 点「开始听」→ 弹窗给权限（麦克风 / 录屏授权）。
3. 放歌，听到后自动停；通知栏会显示「鲸耳在听系统声音」，可随时点「停止」。
4. 设置里可切白 / 黑灰、换背景图、添加通知栏磁贴、切语言。

### 自己编译

**Windows**：需要 .NET 9 SDK。
```powershell
cd src/win
dotnet build WhaleEar/WhaleEar.csproj
dotnet publish WhaleEar/WhaleEar.csproj -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true -o ../../dist/win
```
调试工具（控制台）：`WhaleEar.Test <音频文件> [起始秒]`、`--sys <秒>`、`--mic <秒>`、`--vol [值|mute|unmute]`、`--dump16k <音频> <out.raw> [起始秒] [秒数]`。

**安卓**：需要 JDK 17、Android SDK（platform 35、build-tools 34/35）和 Gradle 8.11.1。
```powershell
cd src/android
$env:JAVA_HOME = '...jdk17'
$env:ANDROID_HOME = '...android-sdk'
gradle :app:assembleRelease    # 输出 app/build/outputs/apk/release/app-release.apk
```
`app/build.gradle.kts` 里的 `signingConfigs.self` 用的是本机 debug 证书，发布前请换成自己的签名，或把 `release.signingConfig` 删掉后自行签名。

**引擎交叉验证（可选）**：`src/jvmtest` 把安卓的引擎源码放到桌面 JVM 上跑。先在 Windows 上导出 12 秒音频：`WhaleEar.Test --dump16k blank_space.m4a pcm.raw 3 12`（s16le / 16 kHz / 单声道），然后：
```powershell
cd src/jvmtest
.\run.ps1 -Raw path\to\pcm.raw -Javac ...\javac.exe -Java ...\java.exe
```
脚本会从 `src/android` 自动拷引擎源、下载 `org.json`（json-20240303.jar）、带上 `android.util.Base64` 的小替身编译运行。实测与 C# 版同样 807 个峰 [51,134,288,334]，并认出测试曲。

### 项目结构
```
src/
  win/
    WhaleEar.Core/   FFT、签名器、指纹编码、Shazam 客户端、录音（NAudio WASAPI 回环 / WaveIn）、Loc.cs 多语言
    WhaleEar/        WinForms 界面（手绘三张卡）
    WhaleEar.Test/   控制台自检工具
  android/
    app/src/main/java/com/whaleear/app/
      ShazamSigner / ShazamSignature / ShazamClient / Fft2048 / UserAgents   引擎
      AudioBus / MicSource / SystemSource / CaptureService                  录音
      MainActivity / WhaleView / WhaleTile / Engine                          界面与流程
      Strings.java                                                           多语言
  jvmtest/           引擎的桌面 JVM 交叉验证
docs/                截图
```

### 隐私与声明
- **只在你点「开始听」的时候才录音**；不点不会在后台听。Windows 版结束即停；安卓版通知栏常驻「停止」。
- 不收集遥测、没有账号、没有自建服务器；音频只在内存里留最近 12 秒，取完指纹就丢。
- 指纹会发给 **Shazam 的接口**（Apple 旗下）用于识别——识别服务是它的，曲库和它的隐私政策归它管。本项目与 Apple / Shazam 没有关系，用的是其 App 的非公开接口，随时可能失效。
- 录音内容不会上传到别处；Windows 版设置和背景图只存在 `%APPDATA%\WhaleEar\`，安卓版只存在应用私有存储。
- 算法与请求头参考了开源项目 [SongRec](https://github.com/marin-m/SongRec)（GPL-3.0）。因此本项目同样以 **GPL-3.0** 发布，见 `LICENSE`。
- Windows 版使用了 [NAudio](https://github.com/naudio/NAudio)（MIT）。

## 繁體中文

輕量的聽歌識曲小工具：Windows 和 Android 兩個獨立 App，打開就能用，介面只有三張卡片。

- **Windows**：.NET 9 WinForms，單一檔案 exe（自包含，約 46 MB），可聽**麥克風**、**電腦正在播放的聲音**（WASAPI 回環）或兩邊都聽；全域快速鍵（預設 `Ctrl + Alt + K`，可在設定裡改）。
- **Android**：純 Java，minSdk 26（Android 8.0），系統聲音走 `AudioPlaybackCapture`（Android 10+，需要一次錄屏授權）；通知列磚塊、長按圖示的「聽一聽」捷徑。
- **四種語言**：简体中文 / 繁體中文 / English / 日本語，在「設定 → 語言」隨時切換。

> 🤖 **AI 生成聲明**：本專案的程式碼（Windows 版 .NET / Android 版 Java）、建置腳本與這份 README 全由 AI 撰寫，人類提出需求並做實機測試。

## English

**WhaleEar** is a small, open-source music-identification tool for Windows and Android. It listens to the microphone, to what the system is playing (WASAPI loopback on Windows, AudioPlaybackCapture on Android 10+), or to both; it builds a Shazam-style audio fingerprint of the last 12 seconds and shows the title, artist and cover art. Three-card hand-drawn UI, light and dark themes, custom background image, global hotkey on Windows, quick-settings tile and launcher shortcut on Android.

- **Languages**: 简体中文 / 繁體中文 / English / 日本語 — switch any time under *Settings → Language*. The menu is available on both Windows and Android.
- **Windows**: .NET 9 WinForms, single self-contained `WhaleEar.exe` (~46 MB). Global hotkey (`Ctrl + Alt + K` by default, change it in Settings; if the combo is taken, another free one is picked automatically).
- **Android**: plain Java (no AndroidX), minSdk 26 (Android 8.0); system audio goes through `AudioPlaybackCapture` (Android 10+, one screen-capture grant needed).

How to use: pick the audio source in the first card, press **Start listening** (or the hotkey), play the song — the result appears in the second card. Settings lets you switch Light/Dark, pick a background image, clear it, change the hotkey (Windows), add the quick tile (Android) and change the language.

No telemetry, no accounts, no server; audio stays in memory for the last 12 seconds and is discarded once fingerprinted. Fingerprints are sent to **Shazam's unofficial API** (not affiliated with Apple / Shazam; it can stop working at any time). The fingerprinting algorithm and user-agent list follow [SongRec](https://github.com/marin-m/SongRec) (GPL-3.0), so this project is licensed under **GPL-3.0** (see `LICENSE`). NAudio (MIT) is used on Windows. Build instructions are in the Chinese section above (`dotnet publish` for Windows, `gradle :app:assembleRelease` for Android).

> 🤖 **AI-written notice**: All code in this project (the .NET Windows app and the Java Android app), the build scripts and this README were written by AI; the human provided the requirements and tested it on a real phone. Please open an Issue if something breaks.

## 日本語

**WhaleEar（クジラの耳）** は、Windows と Android 向けの軽量な曲当て（楽曲識別）ツールです。マイク、PC／スマホで再生中の音（Windows は WASAPI ループバック、Android 10 以降は AudioPlaybackCapture）、または両方から音を拾い、直近 12 秒の音から Shazam 風の音響フィンガープリントを作って、曲名・アーティスト・ジャケットを表示します。描き下ろしの 3 カード UI、ライト／ダークテーマ、背景画像の変更、Windows のグローバルホットキー、Android の通知バータイルとランチャーショートカットに対応。

- **言語**：简体中文 / 繁體中文 / English / 日本語 ——「設定 → 言語」からいつでも切り替えられます（Windows・Android 両対応）。言語メニューは第二階層のドロップダウン／リストです。
- **Windows**：.NET 9 WinForms、単一の自己完結型 `WhaleEar.exe`（約 46 MB）。ホットキーは既定で `Ctrl + Alt + K`（設定で変更可。既に使われていれば空いている組み合わせを自動で選びます）。
- **Android**：Java のみ（AndroidX 不使用）、minSdk 26（Android 8.0）。システム音声は `AudioPlaybackCapture`（Android 10 以降、画面キャプチャの許可が 1 回必要）。

使い方：1 枚目のカードで音源を選び、「聴き始める」を押して（またはホットキー）、曲を流すと 2 枚目のカードに結果が出ます。設定ではテーマ（白／ダーク）、背景画像の変更・クリア、ホットキー（Windows）、通知バータイル（Android）、言語の切り替えができます。

テレメトリーなし、アカウントなし、自前のサーバーなし。音声はメモリ内に直近 12 秒だけ保持し、フィンガープリントを作ったら破棄します。フィンガープリントは **Shazam の非公開 API** に送信されます（Apple／Shazam とは無関係で、予告なく使えなくなる可能性があります）。アルゴリズムと User-Agent リストは [SongRec](https://github.com/marin-m/SongRec)（GPL-3.0）を参考にしているため、本プロジェクトも **GPL-3.0** で公開しています（`LICENSE` 参照）。Windows 版は NAudio（MIT）を使用。ビルド手順は上の中国語セクションを参照してください。

> 🤖 **AI 生成について**：本プロジェクトのコード（Windows 版 .NET／Android 版 Java）、ビルドスクリプト、この README はすべて AI が作成しました。人間は要件の提示と実機でのテストを行いました。不具合があれば Issue でお知らせください。
