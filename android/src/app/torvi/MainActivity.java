package app.torvi;

import android.app.Activity;
import android.content.Intent;
import android.content.res.ColorStateList;
import android.content.res.Configuration;
import android.content.pm.PackageManager;
import android.graphics.drawable.ColorDrawable;
import android.graphics.drawable.RippleDrawable;
import android.net.VpnService;
import android.os.Bundle;
import android.os.Handler;
import android.os.Looper;
import android.view.Gravity;
import android.view.View;
import android.widget.ImageView;
import android.widget.LinearLayout;
import android.widget.TextView;
import android.widget.Toast;

import java.util.Locale;
import java.util.Set;

public class MainActivity extends Activity {
    private static final int REQ_VPN = 1;

    private final Handler handler = new Handler(Looper.getMainLooper());
    private Ui ui;
    private RingButton ring;
    private TextView status, statsLine, appsValue;
    private LinearLayout appIcons;
    private String iconsFor;
    private boolean waiting, shown;

    @Override
    protected void onCreate(Bundle state) {
        super.onCreate(state);
        build();
    }

    @Override
    public void onConfigurationChanged(Configuration c) {
        super.onConfigurationChanged(c);
        build();
    }

    private void build() {
        ui = new Ui(this);
        shown = false;

        LinearLayout root = new LinearLayout(this);
        root.setOrientation(LinearLayout.VERTICAL);
        root.setGravity(Gravity.CENTER_HORIZONTAL);
        root.setBackgroundColor(ui.bg);
        ui.edgeToEdge(root, ui.dp(20), ui.dp(16), ui.dp(8));

        root.addView(new View(this), new LinearLayout.LayoutParams(1, 0, 1f));

        int size = Math.min(ui.dp(320), (int) (getResources().getDisplayMetrics().widthPixels * 0.82f));
        ring = new RingButton(this);
        ring.setColors(ui.dark ? 0xFF4A4A4A : 0xFFC2C2C2, ui.accent);
        ring.setContentDescription(getString(R.string.protection));
        ring.setOnClickListener(v -> {
            if (TorviVpn.running || waiting) disable();
            else enable();
        });
        root.addView(ring, new LinearLayout.LayoutParams(size, size));

        status = ui.label("", 26, ui.text, true);
        status.setGravity(Gravity.CENTER);
        LinearLayout.LayoutParams slp = new LinearLayout.LayoutParams(LinearLayout.LayoutParams.MATCH_PARENT, LinearLayout.LayoutParams.WRAP_CONTENT);
        slp.topMargin = -ui.dp(10);
        root.addView(status, slp);

        statsLine = ui.label("", 14, ui.sub, false);
        statsLine.setGravity(Gravity.CENTER);
        LinearLayout.LayoutParams tlp = new LinearLayout.LayoutParams(LinearLayout.LayoutParams.MATCH_PARENT, LinearLayout.LayoutParams.WRAP_CONTENT);
        tlp.topMargin = ui.dp(6);
        root.addView(statsLine, tlp);

        root.addView(new View(this), new LinearLayout.LayoutParams(1, 0, 1.3f));
        root.addView(appsButton(), new LinearLayout.LayoutParams(LinearLayout.LayoutParams.MATCH_PARENT, LinearLayout.LayoutParams.WRAP_CONTENT));

        setContentView(root);
        root.requestApplyInsets();
        refresh();
    }

    private View appsButton() {
        LinearLayout box = new LinearLayout(this);
        box.setOrientation(LinearLayout.VERTICAL);
        View line = new View(this);
        line.setBackgroundColor(ui.border);
        box.addView(line, new LinearLayout.LayoutParams(LinearLayout.LayoutParams.MATCH_PARENT, Math.max(1, ui.dp(0.7f))));

        LinearLayout b = new LinearLayout(this);
        b.setOrientation(LinearLayout.HORIZONTAL);
        b.setGravity(Gravity.CENTER_VERTICAL);
        b.setPadding(ui.dp(4), 0, ui.dp(2), 0);
        b.setBackground(new RippleDrawable(ColorStateList.valueOf(ui.dark ? 0x1AFFFFFF : 0x10000000), null, new ColorDrawable(0xFFFFFFFF)));
        b.setClickable(true);
        b.setOnClickListener(v -> startActivity(new Intent(this, AppsActivity.class)));

        LinearLayout texts = new LinearLayout(this);
        texts.setOrientation(LinearLayout.VERTICAL);
        texts.addView(ui.label(getString(R.string.apps), 16, ui.text, true));
        appsValue = ui.label("", 13, ui.sub, false);
        appsValue.setPadding(0, ui.dp(2), 0, 0);
        texts.addView(appsValue);
        b.addView(texts, new LinearLayout.LayoutParams(0, LinearLayout.LayoutParams.WRAP_CONTENT, 1f));

        appIcons = new LinearLayout(this);
        appIcons.setGravity(Gravity.CENTER_VERTICAL);
        b.addView(appIcons);
        TextView chevron = ui.label("›", 22, ui.sub, false);
        chevron.setPadding(ui.dp(12), 0, 0, ui.dp(3));
        b.addView(chevron);
        box.addView(b, new LinearLayout.LayoutParams(LinearLayout.LayoutParams.MATCH_PARENT, ui.dp(68)));
        iconsFor = null;
        return box;
    }

    private void showIcons(boolean filtering, Set<String> pkgs) {
        String key = filtering ? new java.util.TreeSet<>(pkgs).toString() : "";
        if (key.equals(iconsFor)) return;
        iconsFor = key;
        appIcons.removeAllViews();
        if (!filtering) return;
        PackageManager pm = getPackageManager();
        int n = 0;
        for (String p : new java.util.TreeSet<>(pkgs)) {
            if (n == 3) break;
            try {
                ImageView iv = new ImageView(this);
                iv.setImageDrawable(pm.getApplicationIcon(p));
                LinearLayout.LayoutParams lp = new LinearLayout.LayoutParams(ui.dp(26), ui.dp(26));
                if (n > 0) lp.leftMargin = -ui.dp(7);
                appIcons.addView(iv, lp);
                n++;
            } catch (PackageManager.NameNotFoundException ignored) {
            }
        }
    }
    private void enable() {
        Intent i = VpnService.prepare(this);
        if (i != null) startActivityForResult(i, REQ_VPN);
        else onActivityResult(REQ_VPN, RESULT_OK, null);
    }

    private void disable() {
        startService(new Intent(this, TorviVpn.class).setAction(TorviVpn.STOP));
        waiting = false;
        handler.postDelayed(this::refresh, 300);
    }

    @Override
    protected void onActivityResult(int req, int res, Intent data) {
        if (req != REQ_VPN) return;
        if (res == RESULT_OK) {
            waiting = true;
            startService(new Intent(this, TorviVpn.class));
        } else {
            Toast.makeText(this, R.string.denied, Toast.LENGTH_LONG).show();
        }
        refresh();
    }

    private final Runnable tick = new Runnable() {
        @Override
        public void run() {
            refresh();
            handler.postDelayed(this, 1000);
        }
    };

    @Override
    protected void onResume() {
        super.onResume();
        handler.post(tick);
    }

    @Override
    protected void onPause() {
        super.onPause();
        handler.removeCallbacks(tick);
    }

    private void refresh() {
        boolean on = TorviVpn.running;
        if (on) waiting = false;
        if (waiting && TorviVpn.error != null) {
            waiting = false;
            Toast.makeText(this, getString(R.string.failed), Toast.LENGTH_LONG).show();
        }
        ring.setOn(on, shown);
        ring.setBusy(waiting);
        shown = true;
        status.setText(on ? getString(R.string.state_on) : getString(R.string.state_off));
        if (on) statsLine.setText(getString(R.string.stats_line, TorviVpn.active, bytes(TorviVpn.bytes)));
        else statsLine.setText(waiting ? getString(R.string.connecting) : getString(R.string.tap_hint));
        Set<String> sel = Apps.selected(this);
        boolean filt = Apps.filtering(this);
        int n = sel.size();
        appsValue.setText(filt ? getResources().getQuantityString(R.plurals.n_selected, n, n) : getString(R.string.all_desc));
        showIcons(filt, sel);
    }

    static String bytes(long b) {
        String[] u = {"B", "KB", "MB", "GB", "TB"};
        double v = b;
        int i = 0;
        while (v >= 1024 && i < u.length - 1) {
            v /= 1024;
            i++;
        }
        return i == 0 ? String.format(Locale.getDefault(), "%.0f %s", v, u[i]) : String.format(Locale.getDefault(), "%.1f %s", v, u[i]);
    }
}
