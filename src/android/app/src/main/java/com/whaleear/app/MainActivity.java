package com.whaleear.app;

import android.Manifest;
import android.app.Activity;
import android.content.ClipData;
import android.content.ClipboardManager;
import android.content.ComponentName;
import android.content.Context;
import android.content.Intent;
import android.content.SharedPreferences;
import android.content.pm.PackageManager;
import android.graphics.Bitmap;
import android.graphics.BitmapFactory;
import android.media.projection.MediaProjectionManager;
import android.net.Uri;
import android.os.Build;
import android.os.Bundle;
import android.os.Handler;
import android.os.Looper;
import android.provider.Settings;
import android.view.View;
import android.view.Window;
import android.widget.Toast;

import java.io.IOException;
import java.io.InputStream;

public class MainActivity extends Activity implements WhaleView.Listener {
    public static final String ACTION_LISTEN = "com.whaleear.app.ACTION_LISTEN";

    private static final int REQ_MIC = 11;
    private static final int REQ_PROJ = 12;
    private static final int REQ_BG = 13;

    private WhaleView view;
    private SharedPreferences prefs;
    private final Handler ui = new Handler(Looper.getMainLooper());

    private final MicSource mic = new MicSource();
    private volatile boolean looping;
    private boolean listening;
    private boolean projPending;
    private boolean sysExpected;
    private boolean wantListening;
    private String bgUri;

    private final Runnable ticker = new Runnable() {
        @Override
        public void run() {
            if (!listening) return;
            if ((view.source == Engine.SOURCE_SYSTEM || view.source == Engine.SOURCE_BOTH)) {
                if (sysExpected && !projPending && !Engine.systemRunning) {
                    sysExpected = false;
                    if (Engine.systemError != null) {
                        fail(Engine.systemError);
                        return;
                    }
                    if (view.source == Engine.SOURCE_SYSTEM) {
                        fail(Strings.t("系统声音停了"));
                        return;
                    }
                    view.status = Strings.t("系统声音停了，只听麦克风了");
                    view.invalidate();
                }
            }
            view.invalidate();
            ui.postDelayed(this, 40);
        }
    };

    @Override
    protected void onCreate(Bundle b) {
        super.onCreate(b);
        prefs = getSharedPreferences("whaleear", Context.MODE_PRIVATE);
        String savedLang = prefs.getString("lang", null);
        Strings.setLang(savedLang != null ? savedLang : Strings.detect(java.util.Locale.getDefault()));
        view = new WhaleView(this);
        view.setListener(this);
        setContentView(view);

        view.dark = prefs.getBoolean("dark", false);
        view.source = prefs.getInt("source", Engine.SOURCE_BOTH);
        view.status = Strings.t("点我开始听，或按一下通知栏的「鲸耳」");
        bgUri = prefs.getString("bg", null);
        if (bgUri != null) loadBackground(Uri.parse(bgUri));
        applyTheme();

        if (b == null && ACTION_LISTEN.equals(getIntent().getAction())) {
            ui.postDelayed(this::tryBegin, 350);
        }
    }

    @Override
    protected void onNewIntent(Intent intent) {
        super.onNewIntent(intent);
        setIntent(intent);
        if (ACTION_LISTEN.equals(intent.getAction())) {
            ui.postDelayed(this::tryBegin, 250);
        }
    }

    @Override
    protected void onDestroy() {
        stopAll(true);
        ui.removeCallbacksAndMessages(null);
        super.onDestroy();
    }

    private void applyTheme() {
        Window w = getWindow();
        w.setStatusBarColor(view.dark ? 0xFF16181F : 0xFFF4F6FC);
        w.setNavigationBarColor(view.dark ? 0xFF212430 : 0xFFE2E8F8);
        View decor = w.getDecorView();
        int flags = decor.getSystemUiVisibility();
        if (view.dark) flags &= ~View.SYSTEM_UI_FLAG_LIGHT_STATUS_BAR;
        else flags |= View.SYSTEM_UI_FLAG_LIGHT_STATUS_BAR;
        decor.setSystemUiVisibility(flags);
    }

    // ------------------------------------------------------------ view callbacks

    @Override
    public void onStartStop() {
        if (listening || wantListening) {
            stopAll(false);
            view.status = Strings.t("点我开始听，或按一下通知栏的「鲸耳」");
            view.statusError = false;
            view.invalidate();
        } else {
            tryBegin();
        }
    }

    @Override
    public void onPickSource(int source) {
        boolean was = listening || wantListening;
        if (was) stopAll(false);
        view.source = source;
        prefs.edit().putInt("source", source).apply();
        view.invalidate();
        if (was) tryBegin();
    }

    @Override
    public void onPickTheme(boolean dark) {
        view.dark = dark;
        prefs.edit().putBoolean("dark", dark).apply();
        applyTheme();
        view.invalidate();
    }

    @Override
    public void onPickLanguage() {
        new android.app.AlertDialog.Builder(this)
                .setTitle(Strings.t("界面语言"))
                .setSingleChoiceItems(Strings.LABELS, Strings.index(), (d, which) -> {
                    setLanguage(Strings.CODES[which]);
                    d.dismiss();
                })
                .setNegativeButton(Strings.t("取消"), null)
                .show();
    }

    private void setLanguage(String code) {
        Strings.setLang(code);
        prefs.edit().putString("lang", Strings.getLang()).apply();
        if (!listening) {
            view.status = Strings.t("点我开始听，或按一下通知栏的「鲸耳」");
            view.statusError = false;
        }
        view.invalidate();
    }

    @Override
    public void onPickBackground() {
        Intent i = new Intent(Intent.ACTION_OPEN_DOCUMENT);
        i.addCategory(Intent.CATEGORY_OPENABLE);
        i.setType("image/*");
        try {
            startActivityForResult(i, REQ_BG);
        } catch (Exception e) {
            toast(Strings.t("找不到图片选择器"));
        }
    }

    private void loadBackground(Uri uri) {
        try (InputStream in = getContentResolver().openInputStream(uri)) {
            if (in == null) return;
            BitmapFactory.Options o = new BitmapFactory.Options();
            o.inJustDecodeBounds = true;
            BitmapFactory.decodeStream(in, null, o);
            int max = 1600;
            int sample = 1;
            while (o.outWidth / sample > max || o.outHeight / sample > max) sample *= 2;
            try (InputStream in2 = getContentResolver().openInputStream(uri)) {
                BitmapFactory.Options o2 = new BitmapFactory.Options();
                o2.inSampleSize = sample;
                Bitmap bm = BitmapFactory.decodeStream(in2, null, o2);
                if (bm != null) {
                    view.background = bm;
                    bgUri = uri.toString();
                }
            }
        } catch (Exception e) {
            toast(Strings.t("这张图读不出来"));
        }
    }

    @Override
    public void onClearBackground() {
        if (view.background != null) {
            view.background.recycle();
            view.background = null;
        }
        bgUri = null;
        prefs.edit().remove("bg").apply();
        view.invalidate();
    }

    @Override
    public void onTileInfo() {
        if (Build.VERSION.SDK_INT >= 33) {
            try {
                android.app.StatusBarManager sbm = getSystemService(android.app.StatusBarManager.class);
                if (sbm != null) {
                    ComponentName cn = new ComponentName(this, WhaleTile.class);
                    sbm.requestAddTileService(cn, Strings.t("鲸耳"), android.graphics.drawable.Icon.createWithResource(this, R.drawable.ic_notify),
                            getMainExecutor(), null);
                    toast(Strings.t("点「添加」把「鲸耳」磁贴拖到通知栏"));
                    return;
                }
            } catch (Throwable ignored) {
            }
        }
        toast(Strings.t("下拉通知栏 → 点编辑 → 把「鲸耳」磁贴拖上去"));
    }

    @Override
    public void onOpenShazam() {
        if (!view.hasMatch) return;
        if (view.shazamUrl != null && !view.shazamUrl.isEmpty()) {
            try {
                startActivity(new Intent(Intent.ACTION_VIEW, Uri.parse(view.shazamUrl)));
            } catch (Exception e) {
                toast(Strings.t("打不开 Shazam 页面"));
            }
        } else {
            try {
                startActivity(new Intent(Intent.ACTION_VIEW, Uri.parse("https://www.shazam.com/search/" + Uri.encode(view.title))));
            } catch (Exception e) {
                toast(Strings.t("打不开 Shazam 页面"));
            }
        }
    }

    @Override
    public void onCopyTitle() {
        if (!view.hasMatch) return;
        ClipboardManager cm = (ClipboardManager) getSystemService(Context.CLIPBOARD_SERVICE);
        String s = view.artist.isEmpty() ? view.title : view.title + " — " + view.artist;
        if (cm != null) cm.setPrimaryClip(ClipData.newPlainText(Strings.t("歌名"), s));
        toast(Strings.t("已复制：") + s);
    }

    // ------------------------------------------------------------ listening flow

    private void tryBegin() {
        wantListening = true;
        int src = view.source;
        boolean needMic = src == Engine.SOURCE_MIC || src == Engine.SOURCE_BOTH;
        boolean needSys = src == Engine.SOURCE_SYSTEM || src == Engine.SOURCE_BOTH;

        if (needSys && Build.VERSION.SDK_INT < 29) {
            if (src == Engine.SOURCE_SYSTEM) { fail(Strings.t("这台手机的系统低于安卓 10，录不了系统声音，换成麦克风吧")); return; }
            needSys = false;
            view.status = Strings.t("系统低于安卓 10，只听麦克风");
        }

        if (needMic && checkSelfPermission(Manifest.permission.RECORD_AUDIO) != PackageManager.PERMISSION_GRANTED) {
            requestPermissions(new String[]{Manifest.permission.RECORD_AUDIO}, REQ_MIC);
            return;
        }

        Engine.systemError = null;
        Engine.BUS.reset();

        if (needMic) {
            String err = mic.start(Engine.BUS);
            if (err != null) { fail(err); return; }
        }

        if (needSys && !Engine.systemRunning) {
            if (!requestProjection()) return; // waits for onActivityResult
        }

        beginLoop(needSys);
    }

    private boolean requestProjection() {
        if (Build.VERSION.SDK_INT < 29) return false;
        try {
            MediaProjectionManager mpm = (MediaProjectionManager) getSystemService(MEDIA_PROJECTION_SERVICE);
            projPending = true;
            startActivityForResult(mpm.createScreenCaptureIntent(), REQ_PROJ);
            return true;
        } catch (Exception e) {
            projPending = false;
            return false;
        }
    }

    private void beginLoop(boolean needSys) {
        if (looping) return;
        looping = true;
        listening = true;
        sysExpected = needSys;
        view.listening = true;
        view.status = Strings.t("正在听… 把歌放出来吧");
        view.statusError = false;
        view.invalidate();
        ui.removeCallbacks(ticker);
        ui.postDelayed(ticker, 40);
        Thread t = new Thread(this::listenLoop, "whalear-loop");
        t.setDaemon(true);
        t.start();
    }

    private void stopAll(boolean silent) {
        looping = false;
        wantListening = false;
        listening = false;
        projPending = false;
        mic.stop();
        if (sysExpected || Engine.systemRunning) {
            try {
                startService(new Intent(this, CaptureService.class).setAction(CaptureService.ACTION_STOP));
            } catch (Exception ignored) {
            }
            Engine.systemRunning = false;
        }
        sysExpected = false;
        view.listening = false;
        ui.removeCallbacks(ticker);
        view.invalidate();
    }

    private void fail(final String msg) {
        ui.post(() -> {
            stopAll(false);
            view.status = msg == null ? Strings.t("出错了") : msg;
            view.statusError = true;
            view.invalidate();
        });
    }

    private void postStatus(final String msg) {
        ui.post(() -> {
            if (!listening) return;
            view.status = msg;
            view.statusError = false;
            view.invalidate();
        });
    }

    private void listenLoop() {
        final int SR = AudioBus.RATE;
        final int WANT = SR * 12;
        final long startAt = System.currentTimeMillis();
        try {
            while (looping) {
                if (Engine.BUS.total() < WANT) {
                    if (System.currentTimeMillis() - startAt > 20000 && Engine.BUS.total() < SR * 2) {
                        // two sources asked but nothing ever arrived
                        if (!projPending) {
                            fail(Strings.t("没有声音进来，检查一下声音来源"));
                            return;
                        }
                    }
                    Thread.sleep(250);
                    continue;
                }
                float[] snap = Engine.BUS.snapshot(12);
                double sum = 0;
                for (float v : snap) sum += (double) v * v;
                double rms = Math.sqrt(sum / Math.max(1, snap.length));
                if (rms < 0.0012) {
                    postStatus(Strings.t("没听到声音…放首歌给我听"));
                    Thread.sleep(1500);
                    continue;
                }
                ShazamSignature sig = ShazamSigner.compute(snap, snap.length);
                if (sig.peakCount() < 60) {
                    postStatus(Strings.t("声音有点小，继续听着…"));
                    Thread.sleep(1800);
                    continue;
                }
                try {
                    SongMatch m = Engine.CLIENT.recognize(sig);
                    if (!looping) return;
                    if (m != null) {
                        onMatch(m);
                        return;
                    }
                    postStatus(Strings.t("还没认出来，继续听…"));
                    Thread.sleep(2200);
                } catch (RateLimitedException e) {
                    fail(Strings.t("请求太频繁了，等一会儿再试"));
                    return;
                } catch (IOException e) {
                    if (!looping) return;
                    postStatus(Strings.t("网络不太行，重试中…"));
                    Thread.sleep(3000);
                }
            }
        } catch (InterruptedException e) {
            // stopped
        } catch (Throwable t) {
            fail(Strings.t("识别时出错了：") + t.getClass().getSimpleName());
        }
    }

    private void onMatch(final SongMatch m) {
        ui.post(() -> {
            stopAll(false);
            view.title = m.title;
            view.artist = m.artist;
            view.hasMatch = true;
            view.shazamUrl = m.shazamUrl;
            if (view.cover != null && !view.cover.isRecycled()) view.cover.recycle();
            view.cover = null;
            view.coverLoading = m.coverUrl != null;
            view.status = Strings.t("认出来了：") + m.line();
            view.statusError = false;
            view.invalidate();
        });
        if (m.coverUrl == null || m.coverUrl.isEmpty()) return;
        Thread t = new Thread(() -> {
            byte[] bytes = Engine.CLIENT.downloadCover(m.coverUrl);
            Bitmap bm = null;
            if (bytes != null) {
                try {
                    bm = BitmapFactory.decodeByteArray(bytes, 0, bytes.length);
                } catch (Exception ignored) {
                }
            }
            final Bitmap fb = bm;
            ui.post(() -> {
                view.coverLoading = false;
                if (fb != null && view.hasMatch && view.title.equals(m.title)) {
                    view.cover = fb;
                    view.invalidate();
                }
            });
        }, "whalear-cover");
        t.setDaemon(true);
        t.start();
    }

    // ------------------------------------------------------------ results

    @Override
    protected void onActivityResult(int req, int result, Intent data) {
        super.onActivityResult(req, result, data);
        if (req == REQ_PROJ) {
            projPending = false;
            if (result == RESULT_OK && data != null) {
                try {
                    Intent si = new Intent(this, CaptureService.class)
                            .setAction(CaptureService.ACTION_START)
                            .putExtra(CaptureService.EXTRA_CODE, result)
                            .putExtra(CaptureService.EXTRA_DATA, data);
                    startForegroundService(si);
                    sysExpected = true;
                    Engine.systemRunning = true; // optimistic; the ticker corrects it if the service bails
                } catch (Exception e) {
                    fail(Strings.t("系统声音服务起不来"));
                    return;
                }
                beginLoop(true);
            } else {
                // user refused screen capture
                boolean micOk = mic.isRunning() && (view.source == Engine.SOURCE_MIC || view.source == Engine.SOURCE_BOTH);
                if (micOk) {
                    view.status = Strings.t("没给录屏权限，只听麦克风了");
                    beginLoop(false);
                } else {
                    fail(Strings.t("没给录屏权限，录不了系统声音"));
                }
            }
        } else if (req == REQ_BG) {
            if (result == RESULT_OK && data != null && data.getData() != null) {
                Uri uri = data.getData();
                try {
                    getContentResolver().takePersistableUriPermission(uri, Intent.FLAG_GRANT_READ_URI_PERMISSION);
                } catch (Exception ignored) {
                }
                loadBackground(uri);
                if (view.background != null) {
                    prefs.edit().putString("bg", bgUri).apply();
                    view.invalidate();
                } else {
                    toast(Strings.t("这张图读不出来"));
                }
            }
        }
    }

    @Override
    public void onRequestPermissionsResult(int req, String[] perms, int[] results) {
        super.onRequestPermissionsResult(req, perms, results);
        if (req == REQ_MIC) {
            boolean granted = results.length > 0 && results[0] == PackageManager.PERMISSION_GRANTED;
            if (granted) {
                tryBegin();
            } else {
                fail(Strings.t("没给麦克风权限，听不了"));
            }
        }
    }

    private void toast(String s) {
        Toast.makeText(this, s, Toast.LENGTH_SHORT).show();
    }
}
