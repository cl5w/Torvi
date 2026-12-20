package app.torvi;

import android.animation.ArgbEvaluator;
import android.animation.ValueAnimator;
import android.content.Context;
import android.graphics.Canvas;
import android.graphics.Paint;
import android.graphics.RadialGradient;
import android.graphics.RectF;
import android.graphics.Shader;
import android.view.HapticFeedbackConstants;
import android.view.MotionEvent;
import android.view.View;
import android.view.animation.DecelerateInterpolator;
import android.view.animation.LinearInterpolator;

public class RingButton extends View {
    private final Paint ring = new Paint(Paint.ANTI_ALIAS_FLAG);
    private final Paint glow = new Paint(Paint.ANTI_ALIAS_FLAG);
    private final Paint wave = new Paint(Paint.ANTI_ALIAS_FLAG);
    private final RectF a = new RectF(), b = new RectF();
    private final ArgbEvaluator argb = new ArgbEvaluator();
    private int offColor = 0xFF4A4A4A, onColor = 0xFF4CC2FF;
    private float level, spin, pulse = -1f;
    private boolean on, busy, pulsing;
    private ValueAnimator levelAnim, spinAnim, pulseAnim;
    private float glowFor = -1;

    public RingButton(Context c) {
        super(c);
        ring.setStyle(Paint.Style.STROKE);
        ring.setStrokeCap(Paint.Cap.BUTT);
        wave.setStyle(Paint.Style.STROKE);
        setClickable(true);
        setHapticFeedbackEnabled(true);
    }

    public void setColors(int off, int onc) {
        offColor = off;
        onColor = onc;
        glowFor = -1;
        invalidate();
    }

    public void setOn(boolean value, boolean animate) {
        if (value == on) return;
        on = value;
        if (levelAnim != null) levelAnim.cancel();
        float target = value ? 1f : 0f;
        if (!animate) {
            level = target;
            invalidate();
            return;
        }
        levelAnim = ValueAnimator.ofFloat(level, target);
        levelAnim.setDuration(420);
        levelAnim.setInterpolator(new DecelerateInterpolator());
        levelAnim.addUpdateListener(an -> {
            level = (float) an.getAnimatedValue();
            invalidate();
        });
        levelAnim.start();
    }

    public void setPulsing(boolean value) {
        if (value == pulsing) return;
        pulsing = value;
        if (pulseAnim != null) pulseAnim.cancel();
        pulseAnim = null;
        pulse = -1f;
        if (value) {
            pulseAnim = ValueAnimator.ofFloat(0f, 2800f);
            pulseAnim.setDuration(2800);
            pulseAnim.setStartDelay(600);
            pulseAnim.setRepeatCount(ValueAnimator.INFINITE);
            pulseAnim.setInterpolator(new LinearInterpolator());
            pulseAnim.addUpdateListener(an -> {
                float ms = (float) an.getAnimatedValue();
                float t = ms < 1700f ? ms / 1700f : -1f;
                pulse = t < 0f ? -1f : 1f - (1f - t) * (1f - t);
                invalidate();
            });
            pulseAnim.start();
        }
        invalidate();
    }

    @Override
    protected void onDetachedFromWindow() {
        super.onDetachedFromWindow();
        if (pulseAnim != null) pulseAnim.cancel();
    }

    public void setBusy(boolean value) {
        if (value == busy) return;
        busy = value;
        if (spinAnim != null) spinAnim.cancel();
        float from = spin % 360f;
        if (value) {
            spinAnim = ValueAnimator.ofFloat(from, from + 360f);
            spinAnim.setDuration(900);
            spinAnim.setRepeatCount(ValueAnimator.INFINITE);
            spinAnim.setInterpolator(new LinearInterpolator());
        } else {
            spinAnim = ValueAnimator.ofFloat(from, 360f);
            spinAnim.setDuration((long) (500 * (360f - from) / 360f) + 1);
            spinAnim.setInterpolator(new DecelerateInterpolator());
        }
        spinAnim.addUpdateListener(an -> {
            spin = (float) an.getAnimatedValue();
            invalidate();
        });
        spinAnim.start();
    }

    @Override
    public boolean performClick() {
        performHapticFeedback(HapticFeedbackConstants.VIRTUAL_KEY);
        return super.performClick();
    }

    @Override
    public boolean onTouchEvent(MotionEvent e) {
        int act = e.getActionMasked();
        float s = getWidth() / 2f, d = (float) Math.hypot(e.getX() - s, e.getY() - getHeight() / 2f);
        if (act == MotionEvent.ACTION_DOWN && d > s * 0.42f) return false;
        if (act == MotionEvent.ACTION_DOWN) animate().scaleX(0.94f).scaleY(0.94f).setDuration(90).start();
        if (act == MotionEvent.ACTION_UP || act == MotionEvent.ACTION_CANCEL) animate().scaleX(1f).scaleY(1f).setDuration(160).start();
        return super.onTouchEvent(e);
    }

    @Override
    protected void onMeasure(int w, int h) {
        int s = Math.min(MeasureSpec.getSize(w), MeasureSpec.getSize(h));
        if (MeasureSpec.getMode(h) == MeasureSpec.UNSPECIFIED) s = MeasureSpec.getSize(w);
        setMeasuredDimension(s, s);
    }

    @Override
    protected void onDraw(Canvas c) {
        float s = Math.min(getWidth(), getHeight());
        float cx = getWidth() / 2f, cy = getHeight() / 2f;
        float r = s * 0.19f;

        if (level > 0f) {
            if (glowFor != s) {
                int base = onColor & 0x00FFFFFF;
                glow.setShader(new RadialGradient(cx, cy, s * 0.5f, new int[]{0x14000000 | base, 0x55000000 | base, 0x18000000 | base, base}, new float[]{0f, 0.38f, 0.62f, 1f}, Shader.TileMode.CLAMP));
                glowFor = s;
            }
            glow.setAlpha((int) (255 * level));
            c.drawCircle(cx, cy, s * 0.5f, glow);
        }

        if (pulse >= 0f && level < 1f) {
            wave.setColor(offColor);
            wave.setStrokeWidth(r * 0.06f);
            wave.setAlpha((int) (170 * (1f - pulse) * (1f - level)));
            c.drawCircle(cx, cy, r * 1.2f + pulse * s * 0.13f, wave);
        }

        ring.setColor((Integer) argb.evaluate(level, offColor, onColor));
        ring.setStrokeWidth(r * 0.40f);
        float k = 1f - 0.8f * level;
        float dx = r * 0.095f * k, dy = r * 0.19f * k;
        c.save();
        c.rotate(spin, cx, cy);
        a.set(cx - dx - r, cy - dy - r, cx - dx + r, cy - dy + r);
        b.set(cx + dx - r, cy + dy - r, cx + dx + r, cy + dy + r);
        c.drawArc(a, 125f, 180f, false, ring);
        c.drawArc(b, -55f, 180f, false, ring);
        c.restore();
    }
}
