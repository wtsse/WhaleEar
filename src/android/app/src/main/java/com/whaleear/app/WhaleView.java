package com.whaleear.app;

import android.content.Context;
import android.graphics.Bitmap;
import android.graphics.Canvas;
import android.graphics.LinearGradient;
import android.graphics.Paint;
import android.graphics.Path;
import android.graphics.RectF;
import android.graphics.Shader;
import android.graphics.Typeface;
import android.os.SystemClock;
import android.view.MotionEvent;
import android.view.View;

/** Everything is drawn by hand on one canvas, mirroring the Windows build's three cards. */
public class WhaleView extends View {
    public interface Listener {
        void onStartStop();
        void onPickSource(int source);
        void onPickTheme(boolean dark);
        void onPickBackground();
        void onClearBackground();
        void onTileInfo();
        void onOpenShazam();
        void onCopyTitle();
        void onPickLanguage();
    }

    private Listener listener;

    // ---- geometry (design units: a 412-wide phone) ----
    private float S = 1f;
    private float topShift = 0f;
    private static final float CONTENT_H = 680f;

    private final RectF rcCard1 = new RectF(), rcCard2 = new RectF(), rcCard3 = new RectF();
    private final RectF rcSrcGroup = new RectF();
    private final RectF[] rcSrc = {new RectF(), new RectF(), new RectF()};
    private final RectF rcStart = new RectF();
    private final RectF rcThemeGroup = new RectF();
    private final RectF[] rcTheme = {new RectF(), new RectF()};
    private final RectF rcBg = new RectF(), rcClear = new RectF(), rcTile = new RectF(), rcLang = new RectF();
    private final RectF rcCover = new RectF(), rcShazam = new RectF(), rcCopy = new RectF();

    private final Paint p = new Paint(Paint.ANTI_ALIAS_FLAG);
    private final Paint tp = new Paint(Paint.ANTI_ALIAS_FLAG);
    private final Path path = new Path();

    // ---- state ----
    boolean dark;
    Bitmap background;
    int source = Engine.SOURCE_BOTH;
    boolean listening;
    boolean busy;
    String status = "";
    boolean statusError;
    String title = "", artist = "";
    String shazamUrl = null;
    boolean hasMatch;
    Bitmap cover;
    boolean coverLoading;

    private float downX, downY;
    private boolean down;

    public WhaleView(Context c) {
        super(c);
        tp.setSubpixelText(true);
        setSoundEffectsEnabled(true);
    }

    public void setListener(Listener l) { listener = l; }

    // ---------------------------------------------------------------- layout
    private float dx(float v) { return v * S; }
    private float dy(float v) { return (v + topShift) * S; }

    private RectF D(float l, float t, float r, float b) {
        return new RectF(l * S, (t + topShift) * S, r * S, (b + topShift) * S);
    }

    private void recalc() {
        float w = getWidth(), h = getHeight();
        if (w <= 0 || h <= 0) return;
        S = w / 412f;
        float designH = h / S;
        topShift = Math.max(0f, Math.min(80f, (designH - CONTENT_H) * 0.35f));

        rcCard1.set(D(16, 74, 396, 264));
        rcCard2.set(D(16, 276, 396, 416));
        rcCard3.set(D(16, 428, 396, 664));

        rcSrcGroup.set(D(36, 116, 376, 152));
        float gx = rcSrcGroup.left + dx(3);
        float gw = rcSrcGroup.width() - dx(6);
        float iw = gw / 3f;
        for (int i = 0; i < 3; i++) {
            rcSrc[i].set(gx + i * iw + (i > 0 ? dx(1.5f) : 0), rcSrcGroup.top + dx(3),
                    gx + (i + 1) * iw - (i < 2 ? dx(1.5f) : 0), rcSrcGroup.bottom - dx(3));
        }

        rcStart.set(D(94, 164, 318, 218));

        rcThemeGroup.set(D(84, 470, 172, 502));
        float tw = (rcThemeGroup.width() - dx(4)) / 2f;
        rcTheme[0].set(rcThemeGroup.left + dx(2), rcThemeGroup.top + dx(3), rcThemeGroup.left + dx(2) + tw, rcThemeGroup.bottom - dx(3));
        rcTheme[1].set(rcThemeGroup.left + dx(2) + tw, rcThemeGroup.top + dx(3), rcThemeGroup.right - dx(2), rcThemeGroup.bottom - dx(3));
        rcBg.set(D(184, 468, 296, 504));
        rcClear.set(D(302, 468, 368, 504));
        rcTile.set(D(104, 524, 258, 560));
        rcLang.set(D(104, 570, 256, 606));

        rcCover.set(D(36, 316, 112, 392));
    }

    // ---------------------------------------------------------------- colors
    private int windowTop() { return dark ? 0xFF16181F : 0xFFF6F8FD; }
    private int windowBottom() { return dark ? 0xFF212430 : 0xFFE2E8F8; }
    private int cardBack() { return dark ? 0xFF262A37 : 0xFFFFFFFF; }
    private int cardStroke() { return dark ? 0x1AFFFFFF : 0xFFE4E9F5; }
    private int textMain() { return dark ? 0xFFECEFF7 : 0xFF1C2232; }
    private int textSub() { return dark ? 0xFF949CB0 : 0xFF768096; }
    private int accent() { return dark ? 0xFF7E90FF : 0xFF5A6BFF; }
    private int segBack() { return dark ? 0xFF1A1E2A : 0xFFEEF1F8; }
    private int pillBack() { return dark ? 0xFF2F3446 : 0xFFF1F4FB; }
    private int danger() { return dark ? 0xFFFF7A8E : 0xFFF0546E; }
    private int onAccent() { return 0xFFFFFFFF; }

    // ---------------------------------------------------------------- draw
    @Override
    protected void onSizeChanged(int w, int h, int oldw, int oldh) {
        super.onSizeChanged(w, h, oldw, oldh);
        recalc();
    }

    @Override
    protected void onDraw(Canvas c) {
        recalc();
        drawBackground(c);
        drawHeader(c);
        drawCard1(c);
        drawCard2(c);
        drawCard3(c);
    }

    private void drawBackground(Canvas c) {
        float w = getWidth(), h = getHeight();
        if (background != null && !background.isRecycled()) {
            float bw = background.getWidth(), bh = background.getHeight();
            float sc = Math.max(w / bw, h / bh);
            float dw = bw * sc, dh = bh * sc;
            float left = (w - dw) / 2f, top = (h - dh) / 2f;
            p.setShader(null);
            p.setColor(0xFFFFFFFF);
            c.drawBitmap(background, null, new RectF(left, top, left + dw, top + dh), p);
            p.setColor(dark ? 0x99000000 : 0x55000000);
            c.drawRect(0, 0, w, h, p);
        } else {
            LinearGradient g = new LinearGradient(0, 0, 0, h, windowTop(), windowBottom(), Shader.TileMode.CLAMP);
            p.setShader(g);
            c.drawRect(0, 0, w, h, p);
            p.setShader(null);
        }
    }

    private void drawHeader(Canvas c) {
        text(c, Strings.t("鲸耳"), 24, 44, 26, textMain(), true);
        text(c, Strings.t("WhaleEar · 听歌识曲"), 24, 64, 12, textSub(), false);
        // small music-note badge on the right
        float bx = dx(388), by = dy(30), br = dx(17);
        p.setColor(accent());
        c.drawRoundRect(new RectF(bx - br, by - br, bx + br, by + br), br * 0.62f, br * 0.62f, p);
        textCenter(c, "♪", 388, 39, 22, onAccent(), true);
    }

    private void card(Canvas c, RectF r) {
        float rad = dx(18);
        p.setColor(cardBack());
        c.drawRoundRect(r, rad, rad, p);
        p.setStyle(Paint.Style.STROKE);
        p.setStrokeWidth(Math.max(1f, dx(1)));
        p.setColor(cardStroke());
        c.drawRoundRect(r, rad, rad, p);
        p.setStyle(Paint.Style.FILL);
    }

    private void drawCard1(Canvas c) {
        card(c, rcCard1);
        text(c, Strings.t("听一听"), 36, 102, 15, textMain(), true);

        // segmented: 系统声音 / 麦克风 / 两边都听
        float r1 = dx(14);
        p.setColor(segBack());
        c.drawRoundRect(rcSrcGroup, r1, r1, p);
        String[] labels = {Strings.t("系统声音"), Strings.t("麦克风"), Strings.t("两边都听")};
        for (int i = 0; i < 3; i++) {
            boolean sel = source == i;
            if (sel) {
                p.setColor(accent());
                c.drawRoundRect(rcSrc[i], dx(11), dx(11), p);
            }
            int col = sel ? onAccent() : textSub();
            float baseY = rcSrc[i].top / S - topShift + (rcSrc[i].height() / S) * 0.5f + 4.6f;
            textCenter(c, labels[i], (rcSrc[i].left + rcSrc[i].right) / 2f / S, baseY, 13, col, sel);
        }

        // start / stop button
        float br = rcStart.height() / 2f;
        int btnCol = listening ? danger() : accent();
        if (listening) drawPulse(c, rcStart, btnCol);
        p.setColor(btnCol);
        c.drawRoundRect(rcStart, br, br, p);

        float cy = (rcStart.top + rcStart.bottom) / 2f;
        float cx = (rcStart.left + rcStart.right) / 2f;
        p.setColor(onAccent());
        if (listening) {
            float sq = rcStart.height() * 0.34f;
            c.drawRoundRect(new RectF(cx - dx(52) - sq / 2f, cy - sq / 2f, cx - dx(52) + sq / 2f, cy + sq / 2f), dx(3), dx(3), p);
        } else {
            float t = rcStart.height() * 0.34f;
            path.reset();
            float tx = cx - dx(52);
            path.moveTo(tx - t * 0.42f, cy - t * 0.58f);
            path.lineTo(tx + t * 0.58f, cy);
            path.lineTo(tx - t * 0.42f, cy + t * 0.58f);
            path.close();
            c.drawPath(path, p);
        }
        textCenter(c, listening ? Strings.t("停止") : (busy ? Strings.t("在听…") : Strings.t("开始听")), 206, 191 + 5.8f, 16.5f, onAccent(), true);

        // status line
        String st = status == null ? "" : status;
        if (!st.isEmpty()) {
            int col = statusError ? danger() : textSub();
            float size = fitText(st, dx(330), 12.5f, false);
            textCenter(c, st, 206, 244, size, col, false);
        }
    }

    private void drawPulse(Canvas c, RectF r, int color) {
        long now = SystemClock.uptimeMillis();
        p.setStyle(Paint.Style.STROKE);
        for (int i = 0; i < 2; i++) {
            float ph = ((now % 1500) / 1500f + i * 0.5f) % 1f;
            float grow = dx(4) + dx(40) * ph;
            int alpha = (int) (110 * (1f - ph));
            p.setStrokeWidth(dx(2.2f));
            p.setColor((color & 0x00FFFFFF) | (alpha << 24));
            float rad = (r.height() / 2f) + grow;
            c.drawRoundRect(new RectF(r.left - grow, r.top - grow, r.right + grow, r.bottom + grow), rad, rad, p);
        }
        p.setStyle(Paint.Style.FILL);
        p.setColor(color);
    }

    private void drawCard2(Canvas c) {
        card(c, rcCard2);
        text(c, Strings.t("刚才听到的"), 36, 302, 15, textMain(), true);

        // cover (or placeholder)
        float cr = dx(13);
        if (cover != null && !cover.isRecycled()) {
            c.save();
            Path clip = new Path();
            clip.addRoundRect(rcCover, cr, cr, Path.Direction.CW);
            c.clipPath(clip);
            float cw = cover.getWidth(), ch = cover.getHeight();
            float sc = Math.max(rcCover.width() / cw, rcCover.height() / ch);
            float dw = cw * sc, dh = ch * sc;
            float left = rcCover.left + (rcCover.width() - dw) / 2f;
            float top = rcCover.top + (rcCover.height() - dh) / 2f;
            p.setColor(0xFFFFFFFF);
            c.drawBitmap(cover, null, new RectF(left, top, left + dw, top + dh), p);
            c.restore();
        } else {
            p.setColor(segBack());
            c.drawRoundRect(rcCover, cr, cr, p);
            textCenter(c, coverLoading ? "…" : "♪", 74, 365, 30, textSub(), false);
        }

        if (hasMatch) {
            float size = fitText(title, rcCard2.right - dx(128) - dx(16), 17, true);
            text(c, title, 128, 340, size, textMain(), true);
            if (!artist.isEmpty()) {
                float as = fitText(artist, rcCard2.right - dx(128) - dx(16), 13, false);
                text(c, artist, 128, 362, as, textSub(), false);
            }
            // links
            String l1 = Strings.t("在 Shazam 打开");
            String l2 = Strings.t("复制歌名");
            text(c, l1, 128, 392, 12, accent(), true);
            float w1 = measure(l1, 12, true) / S;
            text(c, l2, 128 + w1 + 16, 392, 12, accent(), true);
            rcShazam.set(dx(124), dy(376), dx(128 + w1 + 6), dy(398));
            rcCopy.set(dx(128 + w1 + 12), dy(376), dx(128 + w1 + 16 + measure(l2, 12, true) / S + 6), dy(398));
        } else {
            text(c, Strings.t("还没听到歌"), 128, 348, 17, textSub(), true);
            String sub = Strings.t("点上面「开始听」，认出来的歌会出现在这里。");
            float size = fitText(sub, rcCard2.right - dx(128) - dx(10), 12, false);
            text(c, sub, 128, 370, size, textSub(), false);
            rcShazam.setEmpty();
            rcCopy.setEmpty();
        }
    }

    private void drawCard3(Canvas c) {
        card(c, rcCard3);
        text(c, Strings.t("设置"), 36, 456, 15, textMain(), true);

        // row 1: appearance + background
        text(c, Strings.t("外观"), 36, 491, 12.5f, textSub(), false);
        float r1 = dx(14);
        p.setColor(segBack());
        c.drawRoundRect(rcThemeGroup, r1, r1, p);
        String[] th = {Strings.t("白"), Strings.t("黑灰")};
        for (int i = 0; i < 2; i++) {
            boolean sel = (i == 1) == dark;
            if (sel) {
                p.setColor(accent());
                c.drawRoundRect(rcTheme[i], dx(10), dx(10), p);
            }
            float baseY = rcTheme[i].top / S - topShift + (rcTheme[i].height() / S) * 0.5f + 4.6f;
            textCenter(c, th[i], (rcTheme[i].left + rcTheme[i].right) / 2f / S, baseY, 12.5f, sel ? onAccent() : textSub(), sel);
        }
        smallButton(c, rcBg, Strings.t("换背景图"), false);
        smallButton(c, rcClear, Strings.t("清除"), false);

        // row 2: quick tile
        text(c, Strings.t("快捷键"), 36, 547, 12.5f, textSub(), false);
        smallButton(c, rcTile, Strings.t("添加通知栏磁贴"), true);
        text(c, Strings.t("点一下去开"), 268, 547, 11.5f, textSub(), false);

        // row 3: language
        text(c, Strings.t("语言"), 36, 593, 12.5f, textSub(), false);
        smallButton(c, rcLang, Strings.label() + " ▾", false);

        // footer
        String foot = Strings.t("只在你点「听」的时候录音 · 识别结果来自 Shazam");
        float fs = fitText(foot, dx(330), 11, false);
        textCenter(c, foot, 206, 632, fs, textSub(), false);
    }

    private void smallButton(Canvas c, RectF r, String label, boolean accentFill) {
        float rad = dx(14);
        if (accentFill) {
            p.setColor(accent());
            c.drawRoundRect(r, rad, rad, p);
            float baseY = r.top / S - topShift + (r.height() / S) * 0.5f + 4.4f;
            textCenter(c, label, (r.left + r.right) / 2f / S, baseY, 12.5f, onAccent(), true);
        } else {
            p.setColor(pillBack());
            c.drawRoundRect(r, rad, rad, p);
            float baseY = r.top / S - topShift + (r.height() / S) * 0.5f + 4.4f;
            textCenter(c, label, (r.left + r.right) / 2f / S, baseY, 12.5f, textMain(), false);
        }
    }

    // ---------------------------------------------------------------- text helpers
    private float measure(String s, float size, boolean bold) {
        tp.setTypeface(bold ? Typeface.DEFAULT_BOLD : Typeface.DEFAULT);
        tp.setTextSize(size * S);
        return tp.measureText(s);
    }

    private void text(Canvas c, String s, float x, float baseY, float size, int color, boolean bold) {
        tp.setTypeface(bold ? Typeface.DEFAULT_BOLD : Typeface.DEFAULT);
        tp.setTextSize(size * S);
        tp.setColor(color);
        c.drawText(s, dx(x), dy(baseY), tp);
    }

    private void textCenter(Canvas c, String s, float cx, float baseY, float size, int color, boolean bold) {
        tp.setTypeface(bold ? Typeface.DEFAULT_BOLD : Typeface.DEFAULT);
        tp.setTextSize(size * S);
        tp.setColor(color);
        c.drawText(s, dx(cx) - tp.measureText(s) / 2f, dy(baseY), tp);
    }

    /** Shrinks the font size until the string fits in maxW pixels. */
    private float fitText(String s, float maxW, float size, boolean bold) {
        tp.setTypeface(bold ? Typeface.DEFAULT_BOLD : Typeface.DEFAULT);
        tp.setTextSize(size * S);
        float w = tp.measureText(s);
        if (w <= maxW || w <= 0) return size;
        return Math.max(8f, size * maxW / w);
    }

    // ---------------------------------------------------------------- touch
    @Override
    public boolean onTouchEvent(MotionEvent e) {
        switch (e.getActionMasked()) {
            case MotionEvent.ACTION_DOWN:
                downX = e.getX();
                downY = e.getY();
                down = true;
                return true;
            case MotionEvent.ACTION_UP:
                if (down) {
                    down = false;
                    if (Math.hypot(e.getX() - downX, e.getY() - downY) <= dx(24)) {
                        tap(e.getX(), e.getY());
                    }
                }
                return true;
            case MotionEvent.ACTION_CANCEL:
                down = false;
                return true;
        }
        return super.onTouchEvent(e);
    }

    private void tap(float x, float y) {
        if (listener == null) return;
        if (rcStart.contains(x, y)) { playSoundEffect(android.view.SoundEffectConstants.CLICK); listener.onStartStop(); return; }
        for (int i = 0; i < 3; i++) {
            if (rcSrc[i].contains(x, y)) { listener.onPickSource(i); return; }
        }
        if (rcTheme[0].contains(x, y)) { listener.onPickTheme(false); return; }
        if (rcTheme[1].contains(x, y)) { listener.onPickTheme(true); return; }
        if (rcBg.contains(x, y)) { listener.onPickBackground(); return; }
        if (rcClear.contains(x, y)) { listener.onClearBackground(); return; }
        if (rcTile.contains(x, y)) { listener.onTileInfo(); return; }
        if (rcLang.contains(x, y)) { playSoundEffect(android.view.SoundEffectConstants.CLICK); listener.onPickLanguage(); return; }
        if (hasMatch) {
            if (rcShazam.contains(x, y)) { listener.onOpenShazam(); return; }
            if (rcCopy.contains(x, y)) { listener.onCopyTitle(); return; }
        }
    }
}
