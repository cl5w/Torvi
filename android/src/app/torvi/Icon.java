package app.torvi;

import android.content.Context;
import android.content.res.ColorStateList;
import android.graphics.Canvas;
import android.graphics.Paint;
import android.graphics.Path;
import android.graphics.drawable.RippleDrawable;
import android.view.View;

final class Icon extends View {
    static final int GEAR = 0, BACK = 1;
    private final int kind;
    private final Paint p = new Paint(Paint.ANTI_ALIAS_FLAG);
    private final Path path = new Path();
    private float builtFor = -1;

    Icon(Context c, int kind, int color, boolean dark) {
        super(c);
        this.kind = kind;
        p.setStyle(Paint.Style.STROKE);
        p.setStrokeCap(Paint.Cap.ROUND);
        p.setStrokeJoin(Paint.Join.ROUND);
        p.setColor(color);
        setClickable(true);
        setBackground(new RippleDrawable(ColorStateList.valueOf(dark ? 0x22FFFFFF : 0x14000000), null, null));
    }

    private static float x(float cx, float r, double deg) { return cx + (float) (r * Math.cos(Math.toRadians(deg))); }
    private static float y(float cy, float r, double deg) { return cy + (float) (r * Math.sin(Math.toRadians(deg))); }

    private void build(float s, float cx, float cy) {
        path.reset();
        if (kind == GEAR) {
            float outer = s * 0.40f, inner = s * 0.30f;
            for (int i = 0; i < 8; i++) {
                double a = i * 45.0 - 90.0;
                if (i == 0) path.moveTo(x(cx, inner, a - 14), y(cy, inner, a - 14));
                else path.lineTo(x(cx, inner, a - 14), y(cy, inner, a - 14));
                path.lineTo(x(cx, outer, a - 8), y(cy, outer, a - 8));
                path.lineTo(x(cx, outer, a + 8), y(cy, outer, a + 8));
                path.lineTo(x(cx, inner, a + 14), y(cy, inner, a + 14));
            }
            path.close();
            path.addCircle(cx, cy, s * 0.13f, Path.Direction.CW);
        } else {
            path.moveTo(cx + s * 0.30f, cy);
            path.lineTo(cx - s * 0.30f, cy);
            path.moveTo(cx - s * 0.08f, cy - s * 0.22f);
            path.lineTo(cx - s * 0.30f, cy);
            path.lineTo(cx - s * 0.08f, cy + s * 0.22f);
        }
    }

    @Override
    protected void onDraw(Canvas c) {
        float s = Ui.dp(getContext(), 22);
        float cx = getWidth() / 2f, cy = getHeight() / 2f;
        if (builtFor != s + cx * 1000 + cy) {
            build(s, cx, cy);
            builtFor = s + cx * 1000 + cy;
        }
        p.setStrokeWidth(s * 0.075f);
        c.drawPath(path, p);
    }
}
