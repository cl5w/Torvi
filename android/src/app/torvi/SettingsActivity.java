package app.torvi;

import android.app.Activity;
import android.content.Intent;
import android.content.pm.PackageManager;
import android.content.res.ColorStateList;
import android.graphics.drawable.GradientDrawable;
import android.graphics.drawable.RippleDrawable;
import android.net.Uri;
import android.os.Bundle;
import android.view.Gravity;
import android.view.View;
import android.widget.ImageView;
import android.widget.LinearLayout;
import android.widget.ScrollView;
import android.widget.TextView;

import java.util.Set;
import java.util.TreeSet;

public class SettingsActivity extends Activity {
    static final String RELEASES = "https://github.com/cl5w/Torvi/releases/latest";

    private Ui ui;
    private TextView appsSub;
    private LinearLayout appIcons;

    @Override
    protected void onCreate(Bundle state) {
        super.onCreate(state);
        ui = new Ui(this);

        LinearLayout root = new LinearLayout(this);
        root.setOrientation(LinearLayout.VERTICAL);
        root.setBackgroundColor(ui.bg);
        ui.edgeToEdge(root, ui.dp(12), ui.dp(8), ui.dp(8));

        LinearLayout head = new LinearLayout(this);
        head.setGravity(Gravity.CENTER_VERTICAL);
        Icon back = new Icon(this, Icon.BACK, ui.text, ui.dark);
        back.setContentDescription(getString(android.R.string.cancel));
        back.setOnClickListener(v -> finish());
        head.addView(back, new LinearLayout.LayoutParams(ui.dp(48), ui.dp(48)));
        TextView title = ui.label(getString(R.string.settings), 19, ui.text, true);
        title.setPadding(ui.dp(6), 0, 0, 0);
        head.addView(title);
        root.addView(head, new LinearLayout.LayoutParams(LinearLayout.LayoutParams.MATCH_PARENT, ui.dp(56)));

        LinearLayout list = new LinearLayout(this);
        list.setOrientation(LinearLayout.VERTICAL);
        list.setPadding(ui.dp(4), ui.dp(8), ui.dp(4), 0);

        appIcons = new LinearLayout(this);
        appIcons.setGravity(Gravity.CENTER_VERTICAL);
        appsSub = ui.label("", 13, ui.sub, false);
        list.addView(card(getString(R.string.apps), appsSub, appIcons, v -> startActivity(new Intent(this, AppsActivity.class))));

        String version = "";
        try { version = getPackageManager().getPackageInfo(getPackageName(), 0).versionName; } catch (PackageManager.NameNotFoundException ignored) { }
        TextView aboutSub = ui.label(getString(R.string.about_sub, version), 13, ui.sub, false);
        list.addView(card(getString(R.string.about_title), aboutSub, null, v -> {
            try { startActivity(new Intent(Intent.ACTION_VIEW, Uri.parse(RELEASES))); } catch (Exception ignored) { }
        }));

        ScrollView sv = new ScrollView(this);
        sv.addView(list);
        root.addView(sv, new LinearLayout.LayoutParams(LinearLayout.LayoutParams.MATCH_PARENT, 0, 1f));
        setContentView(root);
        root.requestApplyInsets();
    }

    private View card(String title, TextView sub, View right, View.OnClickListener click) {
        LinearLayout row = new LinearLayout(this);
        row.setGravity(Gravity.CENTER_VERTICAL);
        row.setPadding(ui.dp(16), ui.dp(14), ui.dp(12), ui.dp(14));
        GradientDrawable shape = new GradientDrawable();
        shape.setColor(ui.card);
        shape.setCornerRadius(ui.dp(10));
        shape.setStroke(Math.max(1, ui.dp(0.7f)), ui.dark ? 0xFF2E2E2E : 0xFFE6E6E6);
        GradientDrawable mask = new GradientDrawable();
        mask.setColor(0xFFFFFFFF);
        mask.setCornerRadius(ui.dp(10));
        row.setBackground(new RippleDrawable(ColorStateList.valueOf(ui.dark ? 0x1AFFFFFF : 0x10000000), shape, mask));
        row.setOnClickListener(click);

        LinearLayout texts = new LinearLayout(this);
        texts.setOrientation(LinearLayout.VERTICAL);
        texts.addView(ui.label(title, 16, ui.text, false));
        sub.setPadding(0, ui.dp(2), 0, 0);
        texts.addView(sub);
        row.addView(texts, new LinearLayout.LayoutParams(0, LinearLayout.LayoutParams.WRAP_CONTENT, 1f));
        if (right != null) row.addView(right);
        TextView chevron = ui.label("›", 22, ui.sub, false);
        chevron.setPadding(ui.dp(10), 0, ui.dp(2), ui.dp(3));
        row.addView(chevron);

        LinearLayout.LayoutParams lp = new LinearLayout.LayoutParams(LinearLayout.LayoutParams.MATCH_PARENT, LinearLayout.LayoutParams.WRAP_CONTENT);
        lp.bottomMargin = ui.dp(6);
        row.setLayoutParams(lp);
        return row;
    }

    @Override
    protected void onResume() {
        super.onResume();
        Set<String> sel = Apps.selected(this);
        boolean filt = Apps.filtering(this);
        int n = sel.size();
        appsSub.setText(filt ? getResources().getQuantityString(R.plurals.n_selected, n, n) : getString(R.string.all_desc));
        appIcons.removeAllViews();
        if (!filt) return;
        PackageManager pm = getPackageManager();
        int i = 0;
        for (String p : new TreeSet<>(sel)) {
            if (i == 3) break;
            try {
                ImageView iv = new ImageView(this);
                iv.setImageDrawable(pm.getApplicationIcon(p));
                LinearLayout.LayoutParams lp = new LinearLayout.LayoutParams(ui.dp(26), ui.dp(26));
                if (i > 0) lp.leftMargin = -ui.dp(7);
                appIcons.addView(iv, lp);
                i++;
            } catch (PackageManager.NameNotFoundException ignored) {
            }
        }
    }
}
