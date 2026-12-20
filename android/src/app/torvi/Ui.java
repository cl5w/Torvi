package app.torvi;

import android.app.Activity;
import android.content.Context;
import android.content.res.Configuration;
import android.graphics.Color;
import android.graphics.Typeface;
import android.os.Build;
import android.util.TypedValue;
import android.view.View;
import android.view.Window;
import android.view.WindowInsets;
import android.view.WindowInsetsController;
import android.widget.TextView;

final class Ui {
    final boolean dark;
    final int bg, card, border, text, sub, accent, accentFg, green;
    private final Activity a;

    Ui(Activity a) {
        this.a = a;
        dark = (a.getResources().getConfiguration().uiMode & Configuration.UI_MODE_NIGHT_MASK) == Configuration.UI_MODE_NIGHT_YES;
        if (dark) {
            bg = 0xFF1C1C1C; card = 0xFF262626; border = 0xFF333333; text = 0xFFFFFFFF; sub = 0xFFA8A8A8;
            accent = 0xFF4CC2FF; accentFg = 0xFF0B0B0B; green = 0xFF6CCB5F;
        } else {
            bg = 0xFFF3F3F3; card = 0xFFFFFFFF; border = 0xFFE3E3E3; text = 0xFF1B1B1B; sub = 0xFF6B6B6B;
            accent = 0xFF005FB8; accentFg = 0xFFFFFFFF; green = 0xFF0F7B0F;
        }
    }

    int dp(float v) {
        return dp(a, v);
    }

    static int dp(Context c, float v) {
        return (int) TypedValue.applyDimension(TypedValue.COMPLEX_UNIT_DIP, v, c.getResources().getDisplayMetrics());
    }

    TextView label(String s, float sp, int color, boolean medium) {
        TextView t = new TextView(a);
        t.setText(s);
        t.setTextSize(TypedValue.COMPLEX_UNIT_SP, sp);
        t.setTextColor(color);
        t.setTypeface(Typeface.create(medium ? "sans-serif-medium" : "sans-serif", Typeface.NORMAL));
        return t;
    }

    void edgeToEdge(View root, int side, int top, int bottom) {
        Window w = a.getWindow();
        w.getDecorView().setBackgroundColor(bg);
        if (Build.VERSION.SDK_INT >= 30) {
            w.setDecorFitsSystemWindows(false);
            WindowInsetsController c = w.getInsetsController();
            if (c != null) {
                int light = WindowInsetsController.APPEARANCE_LIGHT_STATUS_BARS | WindowInsetsController.APPEARANCE_LIGHT_NAVIGATION_BARS;
                c.setSystemBarsAppearance(dark ? 0 : light, light);
            }
        } else {
            int f = View.SYSTEM_UI_FLAG_LAYOUT_STABLE | View.SYSTEM_UI_FLAG_LAYOUT_FULLSCREEN | View.SYSTEM_UI_FLAG_LAYOUT_HIDE_NAVIGATION;
            if (!dark && Build.VERSION.SDK_INT >= 23) f |= View.SYSTEM_UI_FLAG_LIGHT_STATUS_BAR;
            if (!dark && Build.VERSION.SDK_INT >= 26) f |= View.SYSTEM_UI_FLAG_LIGHT_NAVIGATION_BAR;
            w.getDecorView().setSystemUiVisibility(f);
        }
        if (Build.VERSION.SDK_INT < 35) {
            w.setStatusBarColor(dark || Build.VERSION.SDK_INT >= 23 ? Color.TRANSPARENT : 0x40000000);
            w.setNavigationBarColor(dark || Build.VERSION.SDK_INT >= 26 ? Color.TRANSPARENT : 0x40000000);
        }
        root.setOnApplyWindowInsetsListener((v, insets) -> {
            int it, ib, il, ir;
            if (Build.VERSION.SDK_INT >= 30) {
                android.graphics.Insets i = insets.getInsets(WindowInsets.Type.systemBars() | WindowInsets.Type.displayCutout());
                it = i.top; ib = i.bottom; il = i.left; ir = i.right;
            } else {
                it = insets.getSystemWindowInsetTop(); ib = insets.getSystemWindowInsetBottom();
                il = insets.getSystemWindowInsetLeft(); ir = insets.getSystemWindowInsetRight();
            }
            v.setPadding(side + il, top + it, side + ir, bottom + ib);
            return insets;
        });
    }
}
