package com.whaleear.app;

import java.util.HashMap;
import java.util.Locale;

/** Tiny in-app string table: zh-CN is the key, plus zh-TW / en / ja. Mirror of the Windows build's Loc.cs. */
final class Strings {
    private Strings() {}

    static final String[] CODES = {"zh-CN", "zh-TW", "en", "ja"};
    static final String[] LABELS = {"简体中文", "繁體中文", "English", "日本語"};

    private static final HashMap<String, String[]> T = new HashMap<>();
    private static String lang = "zh-CN";

    private static void add(String zh, String tw, String en, String ja) {
        T.put(zh, new String[]{tw, en, ja});
    }

    static {
        add("鲸耳", "鯨耳", "WhaleEar", "WhaleEar");
        add("WhaleEar · 听歌识曲", "WhaleEar · 聽歌識曲", "WhaleEar · Identify music", "WhaleEar · 曲当て");

        add("听一听", "聽一聽", "Listen", "聴いてみる");
        add("系统声音", "系統聲音", "System audio", "システム音声");
        add("麦克风", "麥克風", "Microphone", "マイク");
        add("两边都听", "兩邊都聽", "Both", "両方");
        add("正在听…", "正在聽…", "Listening…", "聴いています…");
        add("开始听", "開始聽", "Start listening", "聴き始める");
        add("停止", "停止", "Stop", "停止");
        add("在听…", "在聽…", "Listening…", "聴いています…");
        add("在 Shazam 打开", "在 Shazam 開啟", "Open in Shazam", "Shazam で開く");
        add("复制歌名", "複製歌名", "Copy title", "曲名をコピー");

        add("刚才听到的", "剛才聽到的", "Just heard", "さっき聴こえた曲");
        add("还没听到歌", "還沒聽到歌", "No song yet", "まだ曲はありません");
        add("点上面「开始听」，认出来的歌会出现在这里。", "點上面「開始聽」，認出來的歌會出現在這裡。", "Tap “Start listening” above — the song will appear here.", "上の「聴き始める」を押すと、見つかった曲がここに出ます。");

        add("设置", "設定", "Settings", "設定");
        add("外观", "外觀", "Theme", "外観");
        add("白", "白", "Light", "白");
        add("黑灰", "黑灰", "Dark", "ダーク");
        add("换背景图", "換背景圖", "Background", "背景を変える");
        add("清除", "清除", "Clear", "クリア");
        add("快捷键", "快速鍵", "Shortcut", "ホットキー");
        add("点一下去开", "點一下去開", "Tap to open", "タップで開始");
        add("添加通知栏磁贴", "新增通知列磚", "Add quick tile", "通知バータイルを追加");
        add("只在你点「听」的时候录音 · 识别结果来自 Shazam", "只在你點「聽」的時候錄音 · 辨識結果來自 Shazam", "Records only while you listen · Results from Shazam", "「聴く」を押したときだけ録音 · 認識結果は Shazam より");
        add("语言", "語言", "Language", "言語");
        add("界面语言", "介面語言", "Interface language", "表示言語");
        add("取消", "取消", "Cancel", "キャンセル");

        add("点我开始听，或按一下通知栏的「鲸耳」", "點我開始聽，或按一下通知列的「鯨耳」", "Tap to start listening, or tap WhaleEar in the notification bar", "タップで聴き始めます。通知バーの「WhaleEar」からも始められます");
        add("正在听… 把歌放出来吧", "正在聽… 把歌放出來吧", "Listening… play the song", "聴いています… 曲を流してください");
        add("认出来了：", "認出來了：", "Found: ", "見つけました: ");
        add("出错了", "出錯了", "Something went wrong", "エラーが発生しました");

        add("鲸耳在听系统声音", "鯨耳正在聽系統聲音", "WhaleEar is listening to system audio", "WhaleEar がシステム音声を聴いています");
        add("把歌放出来吧，听完点「停止」", "把歌放出來吧，聽完點「停止」", "Play the song, then tap Stop", "曲を流してください。終わったら「停止」を");
        add("系统声音录制", "系統聲音錄製", "System audio capture", "システム音声の録音");
        add("系统声音停了", "系統聲音停了", "System audio stopped", "システム音声が止まりました");
        add("系统声音停了，只听麦克风了", "系統聲音停了，只聽麥克風了", "System audio stopped — listening to the microphone only", "システム音声が止まりました。マイクだけで聴きます");

        add("找不到图片选择器", "找不到圖片選擇器", "No image picker found", "画像ピッカーが見つかりません");
        add("这张图读不出来", "這張圖讀不出來", "Can't read this image", "この画像を読み込めません");
        add("点「添加」把「鲸耳」磁贴拖到通知栏", "點「新增」把「鯨耳」磚拖到通知列", "Tap Add to drop the WhaleEar tile into the notification shade", "「追加」を押して WhaleEar タイルを通知バーに置いてください");
        add("下拉通知栏 → 点编辑 → 把「鲸耳」磁贴拖上去", "下拉通知列 → 點編輯 → 把「鯨耳」磚拖上去", "Pull down the notification shade → Edit → drag the WhaleEar tile up", "通知バーを下げる → 編集 → WhaleEar タイルをドラッグ");
        add("打不开 Shazam 页面", "打不開 Shazam 頁面", "Can't open the Shazam page", "Shazam のページを開けません");
        add("歌名", "歌名", "Song title", "曲名");
        add("已复制：", "已複製：", "Copied: ", "コピーしました: ");

        add("这台手机的系统低于安卓 10，录不了系统声音，换成麦克风吧", "這台手機的系統低於安卓 10，錄不了系統聲音，換成麥克風吧", "This phone is below Android 10, so system audio can't be captured — use the microphone instead", "この端末は Android 10 未満のためシステム音声を録音できません。マイクに切り替えてください");
        add("系统低于安卓 10，只听麦克风", "系統低於安卓 10，只聽麥克風", "Below Android 10 — microphone only", "Android 10 未満のためマイクのみ");
        add("没有声音进来，检查一下声音来源", "沒有聲音進來，檢查一下聲音來源", "No sound is coming in — check the audio source", "音が入ってきません。音源を確認してください");
        add("没听到声音…放首歌给我听", "沒聽到聲音…放首歌給我聽", "No sound heard… play a song for me", "音が聞こえません… 曲を流してください");
        add("声音有点小，继续听着…", "聲音有點小，繼續聽著…", "A bit quiet — still listening…", "音が小さいようです。聴き続けます…");
        add("还没认出来，继续听…", "還沒認出來，繼續聽…", "No match yet, still listening…", "まだ見つかりません。聴き続けます…");
        add("请求太频繁了，等一会儿再试", "請求太頻繁了，等一會兒再試", "Too many requests — try again in a bit", "リクエストが多すぎます。少し待ってからお試しください");
        add("请求太频繁，被 Shazam 暂时限流了，过一会儿再试", "請求太頻繁，被 Shazam 暫時限流了，過一會兒再試", "Too many requests — Shazam is rate-limiting for now, try again in a bit", "リクエストが多すぎます。Shazam に一時的に制限されました。しばらくしてからお試しください");
        add("网络不太行，重试中…", "網路不太行，重試中…", "Network trouble, retrying…", "通信が不安定です。再試行中…");
        add("识别时出错了：", "辨識時出錯了：", "Identification failed: ", "認識中にエラー: ");
        add("系统声音服务起不来", "系統聲音服務起不來", "Couldn't start the system audio service", "システム音声のサービスを開始できません");
        add("没给录屏权限，只听麦克风了", "沒給錄屏權限，只聽麥克風了", "Screen-capture permission denied — microphone only", "画面キャプチャの権限がないためマイクのみ");
        add("没给录屏权限，录不了系统声音", "沒給錄屏權限，錄不了系統聲音", "Screen-capture permission denied — can't capture system audio", "画面キャプチャの権限がないためシステム音声を録音できません");
        add("没给麦克风权限，听不了", "沒給麥克風權限，聽不了", "Microphone permission denied — can't listen", "マイクの権限がないため聴けません");
        add("麦克风打不开", "麥克風打不開", "Can't open the microphone", "マイクを開けません");
        add("麦克风启动失败", "麥克風啟動失敗", "Failed to start the microphone", "マイクを開始できません");
        add("系统声音录不了（这台设备不支持应用内音频捕捉）", "系統聲音錄不了（這台裝置不支援應用內音訊擷取）", "Can't capture system audio (this device doesn't support in-app audio capture)", "システム音声を録音できません（この端末はアプリ内音声キャプチャに対応していません）");
        add("系统声音录不了：", "系統聲音錄不了：", "Can't capture system audio: ", "システム音声を録音できません: ");
        add("系统声音启动失败", "系統聲音啟動失敗", "Failed to start system audio capture", "システム音声を開始できません");
        add("没拿到录屏授权", "沒拿到錄屏授權", "Screen-capture permission was not granted", "画面キャプチャの許可を取得できませんでした");
        add("系统声音授权失败", "系統聲音授權失敗", "System audio authorization failed", "システム音声の認可に失敗しました");
        add("Shazam 返回 HTTP ", "Shazam 回傳 HTTP ", "Shazam returned HTTP ", "Shazam が返した HTTP ");
    }

    static String normalize(String code) {
        if (code == null) return "zh-CN";
        switch (code) {
            case "zh-TW":
            case "en":
            case "ja":
                return code;
            default:
                return "zh-CN";
        }
    }

    /** Best guess from the device locale, for the very first launch. */
    static String detect(Locale locale) {
        if (locale == null) return "zh-CN";
        String l = locale.getLanguage();
        if ("ja".equals(l)) return "ja";
        if ("zh".equals(l)) {
            String c = locale.getCountry();
            String s = locale.getScript();
            if ("Hant".equals(s) || "TW".equals(c) || "HK".equals(c) || "MO".equals(c)) return "zh-TW";
            return "zh-CN";
        }
        if ("en".equals(l)) return "en";
        return "zh-CN";
    }

    static String getLang() { return lang; }

    static void setLang(String code) { lang = normalize(code); }

    static int index() {
        for (int i = 0; i < CODES.length; i++) if (CODES[i].equals(lang)) return i;
        return 0;
    }

    static String label(String code) {
        String c = normalize(code);
        for (int i = 0; i < CODES.length; i++) if (CODES[i].equals(c)) return LABELS[i];
        return LABELS[0];
    }

    static String label() { return label(lang); }

    /** Translate a zh-CN key into the current language (falls back to the key). */
    static String t(String zh) {
        if ("zh-CN".equals(lang)) return zh;
        String[] v = T.get(zh);
        if (v == null) return zh;
        switch (lang) {
            case "zh-TW": return v[0];
            case "en": return v[1];
            case "ja": return v[2];
            default: return zh;
        }
    }
}
