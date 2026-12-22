namespace WhaleEar.Core;

/// <summary>Tiny in-app string table: zh-CN is the key, plus zh-TW / en / ja.</summary>
public static class L
{
    public static readonly (string code, string label)[] Languages =
    [
        ("zh-CN", "简体中文"),
        ("zh-TW", "繁體中文"),
        ("en", "English"),
        ("ja", "日本語"),
    ];

    private static string _lang = "zh-CN";

    public static string Lang
    {
        get => _lang;
        set => _lang = Normalize(value);
    }

    public static string Normalize(string? code) => code switch
    {
        "zh-TW" => "zh-TW",
        "en" => "en",
        "ja" => "ja",
        _ => "zh-CN",
    };

    public static string Label(string? code) => Normalize(code) switch
    {
        "zh-TW" => "繁體中文",
        "en" => "English",
        "ja" => "日本語",
        _ => "简体中文",
    };

    private static readonly Dictionary<string, string[]> T = new();

    private static void Add(string zh, string tw, string en, string ja) => T[zh] = [tw, en, ja];

    static L()
    {
        Add("鲸耳", "鯨耳", "WhaleEar", "WhaleEar");
        Add("WhaleEar · 听歌识曲", "WhaleEar · 聽歌識曲", "WhaleEar · Identify music", "WhaleEar · 曲当て");

        Add("听一听", "聽一聽", "Listen", "聴いてみる");
        Add("电脑声音", "電腦聲音", "PC audio", "PC の音");
        Add("麦克风", "麥克風", "Microphone", "マイク");
        Add("两边都听", "兩邊都聽", "Both", "両方");
        Add("正在听…", "正在聽…", "Listening…", "聴いています…");
        Add("开始听", "開始聽", "Start listening", "聴き始める");
        Add("停止", "停止", "Stop", "停止");
        Add("在听…", "在聽…", "Listening…", "聴いています…");

        Add("刚才听到的", "剛才聽到的", "Just heard", "さっき聴こえた曲");
        Add("还没听到歌", "還沒聽到歌", "No song yet", "まだ曲はありません");
        Add("点上面「开始听」，认出来的歌会出现在这里。", "點上面「開始聽」，認出來的歌會出現在這裡。", "Tap “Start listening” above — the song will appear here.", "上の「聴き始める」を押すと、見つけた曲がここに出ます。");
        Add("在 Shazam 打开", "在 Shazam 開啟", "Open in Shazam", "Shazam で開く");
        Add("复制歌名", "複製歌名", "Copy title", "曲名をコピー");

        Add("设置", "設定", "Settings", "設定");
        Add("外观", "外觀", "Theme", "外観");
        Add("白", "白", "Light", "白");
        Add("黑灰", "黑灰", "Dark", "ダーク");
        Add("换背景图", "換背景圖", "Background", "背景を変える");
        Add("清除", "清除", "Clear", "クリア");
        Add("快捷键", "快速鍵", "Shortcut", "ホットキー");
        Add("点一下就能换", "點一下就能換", "Click to change", "クリックで変更");
        Add("Esc 取消", "Esc 取消", "Esc to cancel", "Esc でキャンセル");
        Add("按下新的按键…", "按下新的按鍵…", "Press new keys…", "新しいキーを押してください…");
        Add("语言", "語言", "Language", "言語");
        Add("只在你点「听」的时候录音 · 识别结果来自 Shazam", "只在你點「聽」的時候錄音 · 辨識結果來自 Shazam", "Records only while you listen · Results from Shazam", "「聴く」を押したときだけ録音 · 認識結果は Shazam より");

        Add("点我开始听，或按一下 ", "點我開始聽，或按一下 ", "Tap Start listening, or press ", "タップで聴き始め、または ");
        Add("正在听… 把歌放出来吧", "正在聽… 把歌放出來吧", "Listening… play the song", "聴いています… 曲を流してください");
        Add("停下了 · 点我开始", "停下了 · 點我開始", "Stopped · tap to start", "停止しました · タップで開始");
        Add("这边没什么声音，声音开大点或换个声源试试", "這邊沒什麼聲音，聲音開大點或換個聲源試試", "Not much sound here — turn it up or try another source", "音が小さいようです。音量を上げるか音源を変えてみてください");
        Add("还没认出来，接着听…", "還沒認出來，接著聽…", "No match yet, still listening…", "まだ見つかりません。聴き続けます…");
        Add("认出来了：", "認出來了：", "Found: ", "見つけました: ");
        Add("网络不太顺：", "網路不太順：", "Network hiccup: ", "ネットワークが不安定: ");
        Add("网络不太行，重试中…", "網路不太行，重試中…", "Network trouble, retrying…", "通信が不安定です。再試行中…");
        Add("识别时出了点问题：", "辨識時出了點問題：", "Something went wrong while identifying: ", "認識中に問題が発生: ");
        Add("听的过程出了点问题：", "聽的過程出了點問題：", "Something went wrong while listening: ", "聴取中に問題が発生: ");
        Add("请求太频繁，被 Shazam 暂时限流了，过一会儿再试", "請求太頻繁，被 Shazam 暫時限流了，過一會兒再試", "Too many requests — Shazam is rate-limiting for now, try again in a bit", "リクエストが多すぎます。Shazam に一時的に制限されました。しばらくしてからお試しください");
        Add("请求太频繁了，等一会儿再试", "請求太頻繁了，等一會兒再試", "Too many requests — try again in a bit", "リクエストが多すぎます。少し待ってからお試しください");
        Add("Shazam 返回 HTTP ", "Shazam 回傳 HTTP ", "Shazam returned HTTP ", "Shazam が返した HTTP ");

        Add("点我开始听，或按一下通知栏的「鲸耳」", "點我開始聽，或按一下通知列的「鯨耳」", "Tap to start listening, or tap WhaleEar in the notification bar", "タップで聴き始めます。通知バーの「WhaleEar」からも始められます");
        Add("点我开始听，或按一下设置里的快捷键", "點我開始聽，或按一下設定裡的快速鍵", "Tap Start listening, or press the shortcut in Settings", "タップで聴き始め、または設定のショートカットを押してください");
        Add("快捷键被别的程序占了，点「设置」里的快捷键换一个", "快速鍵被別的程式佔了，點「設定」裡的快速鍵換一個", "The shortcut is taken by another app — click the shortcut in Settings to pick another", "ショートカットが他のアプリに使われています。設定のショートカットを押して変更してください");
        Add("快捷键换成 ", "快速鍵換成 ", "Shortcut set to ", "ショートカットを変更: ");
        Add("这个组合被别的程序占了，换一个试试", "這個組合被別的程式佔了，換一個試試", "That combo is taken by another app — try another", "この組み合わせは他のアプリが使っています。別のを試してください");
        Add("选一张本地图片当背景", "選一張本機圖片當背景", "Choose a local image as background", "背景にする画像を選ぶ");
        Add("图片", "圖片", "Images", "画像");
        Add("所有文件", "所有檔案", "All files", "すべてのファイル");
        Add("背景换好了", "背景換好了", "Background updated", "背景を変更しました");
        Add("这张图打不开：", "這張圖打不開：", "Can't open this image: ", "この画像を開けません: ");
        Add("背景清掉了", "背景清掉了", "Background cleared", "背景をクリアしました");
        Add("没能打开浏览器", "沒能開啟瀏覽器", "Couldn't open the browser", "ブラウザーを開けませんでした");
        Add("歌名已复制", "歌名已複製", "Title copied", "曲名をコピーしました");

        Add("电脑声音录制中断：", "電腦聲音錄製中斷：", "PC audio capture stopped: ", "PC 音声の録音が途切れました: ");
        Add("无法录制电脑声音：", "無法錄製電腦聲音：", "Can't record PC audio: ", "PC 音声を録音できません: ");
        Add("麦克风录制中断：", "麥克風錄製中斷：", "Microphone capture stopped: ", "マイクの録音が途切れました: ");
        Add("无法使用麦克风：", "無法使用麥克風：", "Can't use the microphone: ", "マイクを使えません: ");

        // ---- Android-only strings ----
        Add("系统声音", "系統聲音", "System audio", "システム音声");
        Add("界面语言", "介面語言", "Interface language", "表示言語");
        Add("取消", "取消", "Cancel", "キャンセル");
        Add("鲸耳在听系统声音", "鯨耳正在聽系統聲音", "WhaleEar is listening to system audio", "WhaleEar がシステム音声を聴いています");
        Add("把歌放出来吧，听完点「停止」", "把歌放出來吧，聽完點「停止」", "Play the song, then tap Stop", "曲を流してください。終わったら「停止」を");
        Add("系统声音录制", "系統聲音錄製", "System audio capture", "システム音声の録音");
        Add("系统声音停了", "系統聲音停了", "System audio stopped", "システム音声が止まりました");
        Add("系统声音停了，只听麦克风了", "系統聲音停了，只聽麥克風了", "System audio stopped — listening to the microphone only", "システム音声が止まりました。マイクだけで聴きます");
        Add("找不到图片选择器", "找不到圖片選擇器", "No image picker found", "画像ピッカーが見つかりません");
        Add("这张图读不出来", "這張圖讀不出來", "Can't read this image", "この画像を読み込めません");
        Add("点「添加」把「鲸耳」磁贴拖到通知栏", "點「新增」把「鯨耳」磚拖到通知列", "Tap Add to drop the WhaleEar tile into the notification shade", "「追加」を押して WhaleEar タイルを通知バーに置いてください");
        Add("下拉通知栏 → 点编辑 → 把「鲸耳」磁贴拖上去", "下拉通知列 → 點編輯 → 把「鯨耳」磚拖上去", "Pull down the notification shade → Edit → drag the WhaleEar tile up", "通知バーを下げる → 編集 → WhaleEar タイルをドラッグ");
        Add("打不开 Shazam 页面", "打不開 Shazam 頁面", "Can't open the Shazam page", "Shazam のページを開けません");
        Add("歌名", "歌名", "Song title", "曲名");
        Add("已复制：", "已複製：", "Copied: ", "コピーしました: ");
        Add("这台手机的系统低于安卓 10，录不了系统声音，换成麦克风吧", "這台手機的系統低於安卓 10，錄不了系統聲音，換成麥克風吧", "This phone is below Android 10, so system audio can't be captured — use the microphone instead", "この端末は Android 10 未満のためシステム音声を録音できません。マイクに切り替えてください");
        Add("系统低于安卓 10，只听麦克风", "系統低於安卓 10，只聽麥克風", "Below Android 10 — microphone only", "Android 10 未満のためマイクのみ");
        Add("出错了", "出錯了", "Something went wrong", "エラーが発生しました");
        Add("没有声音进来，检查一下声音来源", "沒有聲音進來，檢查一下聲音來源", "No sound is coming in — check the audio source", "音が入ってきません。音源を確認してください");
        Add("没听到声音…放首歌给我听", "沒聽到聲音…放首歌給我聽", "No sound heard… play a song for me", "音が聞こえません… 曲を流してください");
        Add("声音有点小，继续听着…", "聲音有點小，繼續聽著…", "A bit quiet — still listening…", "音が小さいようです。聴き続けます…");
        Add("还没认出来，继续听…", "還沒認出來，繼續聽…", "No match yet, still listening…", "まだ見つかりません。聴き続けます…");
        Add("识别时出错了：", "辨識時出錯了：", "Identification failed: ", "認識中にエラー: ");
        Add("系统声音服务起不来", "系統聲音服務起不來", "Couldn't start the system audio service", "システム音声のサービスを開始できません");
        Add("没给录屏权限，只听麦克风了", "沒給錄屏權限，只聽麥克風了", "Screen-capture permission denied — microphone only", "画面キャプチャの権限がないためマイクのみ");
        Add("没给录屏权限，录不了系统声音", "沒給錄屏權限，錄不了系統聲音", "Screen-capture permission denied — can't capture system audio", "画面キャプチャの権限がないためシステム音声を録音できません");
        Add("没给麦克风权限，听不了", "沒給麥克風權限，聽不了", "Microphone permission denied — can't listen", "マイクの権限がないため聴けません");
        Add("麦克风打不开", "麥克風打不開", "Can't open the microphone", "マイクを開けません");
        Add("麦克风启动失败", "麥克風啟動失敗", "Failed to start the microphone", "マイクを開始できません");
        Add("系统声音录不了（这台设备不支持应用内音频捕捉）", "系統聲音錄不了（這台裝置不支援應用內音訊擷取）", "Can't capture system audio (this device doesn't support in-app audio capture)", "システム音声を録音できません（この端末はアプリ内音声キャプチャに対応していません）");
        Add("系统声音录不了：", "系統聲音錄不了：", "Can't capture system audio: ", "システム音声を録音できません: ");
        Add("系统声音启动失败", "系統聲音啟動失敗", "Failed to start system audio capture", "システム音声を開始できません");
        Add("没拿到录屏授权", "沒拿到錄屏授權", "Screen-capture permission was not granted", "画面キャプチャの許可を取得できませんでした");
        Add("系统声音授权失败", "系統聲音授權失敗", "System audio authorization failed", "システム音声の認可に失敗しました");
        Add("添加通知栏磁贴", "新增通知列磚", "Add quick tile", "通知バータイルを追加");
        Add("点一下去开", "點一下去開", "Tap to open", "タップで開始");
    }

    /// <summary>Translate a zh-CN key into the current language (falls back to the key).</summary>
    public static string S(string zh)
    {
        if (_lang == "zh-CN") return zh;
        if (!T.TryGetValue(zh, out var v)) return zh;
        return _lang switch
        {
            "zh-TW" => v[0],
            "en" => v[1],
            "ja" => v[2],
            _ => zh,
        };
    }
}
