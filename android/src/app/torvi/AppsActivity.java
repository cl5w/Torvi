package app.torvi;

import android.app.Activity;
import android.content.Intent;
import android.content.pm.PackageManager;
import android.content.pm.ResolveInfo;
import android.content.res.ColorStateList;
import android.graphics.drawable.Drawable;
import android.graphics.drawable.GradientDrawable;
import android.os.Bundle;
import android.text.Editable;
import android.text.TextWatcher;
import android.view.Gravity;
import android.view.View;
import android.view.ViewGroup;
import android.widget.BaseAdapter;
import android.widget.CheckBox;
import android.widget.EditText;
import android.widget.ImageView;
import android.widget.LinearLayout;
import android.widget.ListView;
import android.widget.Switch;
import android.widget.TextView;

import java.text.Collator;
import java.util.ArrayList;
import java.util.Collections;
import java.util.HashSet;
import java.util.List;
import java.util.Locale;
import java.util.Set;

public class AppsActivity extends Activity {
    private static final class Item {
        String pkg, name;
        Drawable icon;
    }

    private Ui ui;
    private final List<Item> all = new ArrayList<>();
    private final List<Item> shown = new ArrayList<>();
    private Set<String> picked;
    private boolean allApps, startAll;
    private Set<String> startPicked;
    private String query = "";
    private Adapter adapter;
    private ListView list;

    @Override
    protected void onCreate(Bundle state) {
        super.onCreate(state);
        ui = new Ui(this);
        allApps = startAll = Apps.all(this);
        picked = Apps.selected(this);
        startPicked = new HashSet<>(picked);

        LinearLayout root = new LinearLayout(this);
        root.setOrientation(LinearLayout.VERTICAL);
        root.setBackgroundColor(ui.bg);
        ui.edgeToEdge(root, ui.dp(16), ui.dp(8), 0);

        LinearLayout head = new LinearLayout(this);
        head.setGravity(Gravity.CENTER_VERTICAL);
        TextView back = ui.label("‹", 30, ui.text, false);
        back.setPadding(ui.dp(6), 0, ui.dp(14), ui.dp(4));
        back.setOnClickListener(v -> finish());
        head.addView(back);
        head.addView(ui.label(getString(R.string.apps), 19, ui.text, true));
        root.addView(head, new LinearLayout.LayoutParams(LinearLayout.LayoutParams.MATCH_PARENT, ui.dp(52)));

        LinearLayout allRow = new LinearLayout(this);
        allRow.setGravity(Gravity.CENTER_VERTICAL);
        allRow.setPadding(ui.dp(18), 0, ui.dp(12), 0);
        allRow.setBackground(rounded(ui.card, 14));
        allRow.addView(ui.label(getString(R.string.all_apps_long), 15, ui.text, false),
                new LinearLayout.LayoutParams(0, LinearLayout.LayoutParams.WRAP_CONTENT, 1f));
        Switch sw = new Switch(this);
        int[][] st = {{android.R.attr.state_checked}, {}};
        if (android.os.Build.VERSION.SDK_INT >= 23) {
            sw.setThumbTintList(new ColorStateList(st, new int[]{ui.accentFg, ui.dark ? 0xFFCFCFCF : 0xFFFFFFFF}));
            sw.setTrackTintList(new ColorStateList(st, new int[]{ui.accent, ui.dark ? 0xFF4A4A4A : 0xFFBDBDBD}));
        }
        sw.setChecked(allApps);
        sw.setOnCheckedChangeListener((v, on) -> {
            allApps = on;
            list.setAlpha(on ? 0.4f : 1f);
            adapter.notifyDataSetChanged();
        });
        allRow.addView(sw);
        LinearLayout.LayoutParams alp = new LinearLayout.LayoutParams(LinearLayout.LayoutParams.MATCH_PARENT, ui.dp(56));
        alp.topMargin = ui.dp(4);
        root.addView(allRow, alp);

        EditText search = new EditText(this);
        search.setHint(R.string.search);
        search.setSingleLine(true);
        search.setTextSize(15);
        search.setTextColor(ui.text);
        search.setHintTextColor(ui.sub);
        search.setPadding(ui.dp(18), 0, ui.dp(18), 0);
        search.setBackground(rounded(ui.card, 14));
        search.addTextChangedListener(new TextWatcher() {
            public void beforeTextChanged(CharSequence s, int a, int b, int c) {
            }

            public void onTextChanged(CharSequence s, int a, int b, int c) {
            }

            public void afterTextChanged(Editable s) {
                query = s.toString().trim().toLowerCase(Locale.getDefault());
                filter();
            }
        });
        LinearLayout.LayoutParams slp = new LinearLayout.LayoutParams(LinearLayout.LayoutParams.MATCH_PARENT, ui.dp(48));
        slp.topMargin = ui.dp(12);
        slp.bottomMargin = ui.dp(6);
        root.addView(search, slp);

        list = new ListView(this);
        list.setDivider(null);
        list.setSelector(android.R.color.transparent);
        list.setClipToPadding(false);
        list.setAlpha(allApps ? 0.4f : 1f);
        adapter = new Adapter();
        list.setAdapter(adapter);
        list.setOnItemClickListener((p, v, pos, id) -> {
            if (allApps) return;
            String pkg = shown.get(pos).pkg;
            if (!picked.remove(pkg)) picked.add(pkg);
            adapter.notifyDataSetChanged();
        });
        root.addView(list, new LinearLayout.LayoutParams(LinearLayout.LayoutParams.MATCH_PARENT, 0, 1f));

        setContentView(root);
        root.requestApplyInsets();
        load();
    }

    private GradientDrawable rounded(int color, float radius) {
        GradientDrawable d = new GradientDrawable();
        d.setColor(color);
        d.setCornerRadius(ui.dp(radius));
        return d;
    }

    private void load() {
        new Thread(() -> {
            PackageManager pm = getPackageManager();
            Intent i = new Intent(Intent.ACTION_MAIN).addCategory(Intent.CATEGORY_LAUNCHER);
            List<ResolveInfo> res = pm.queryIntentActivities(i, 0);
            Set<String> seen = new HashSet<>();
            List<Item> items = new ArrayList<>();
            for (ResolveInfo r : res) {
                String pkg = r.activityInfo.packageName;
                if (pkg.equals(getPackageName()) || !seen.add(pkg)) continue;
                Item it = new Item();
                it.pkg = pkg;
                it.name = r.loadLabel(pm).toString();
                it.icon = r.loadIcon(pm);
                items.add(it);
            }
            Collator col = Collator.getInstance();
            Collections.sort(items, (a, b) -> {
                boolean pa = picked.contains(a.pkg), pb = picked.contains(b.pkg);
                if (pa != pb) return pa ? -1 : 1;
                return col.compare(a.name, b.name);
            });
            runOnUiThread(() -> {
                all.clear();
                all.addAll(items);
                filter();
            });
        }).start();
    }

    private void filter() {
        shown.clear();
        for (Item it : all) {
            if (query.isEmpty() || it.name.toLowerCase(Locale.getDefault()).contains(query)) shown.add(it);
        }
        adapter.notifyDataSetChanged();
    }

    @Override
    protected void onPause() {
        super.onPause();
        boolean changed = allApps != startAll || (!allApps && !picked.equals(startPicked));
        Apps.save(this, allApps, picked);
        if (changed && TorviVpn.running) {
            startService(new Intent(this, TorviVpn.class).setAction(TorviVpn.RESTART));
        }
        startAll = allApps;
        startPicked = new HashSet<>(picked);
    }

    private final class Adapter extends BaseAdapter {
        public int getCount() {
            return shown.size();
        }

        public Object getItem(int p) {
            return shown.get(p);
        }

        public long getItemId(int p) {
            return p;
        }

        public View getView(int p, View v, ViewGroup parent) {
            Holder h;
            if (v == null) {
                LinearLayout row = new LinearLayout(AppsActivity.this);
                row.setGravity(Gravity.CENTER_VERTICAL);
                row.setPadding(ui.dp(4), 0, 0, 0);
                h = new Holder();
                h.icon = new ImageView(AppsActivity.this);
                row.addView(h.icon, new LinearLayout.LayoutParams(ui.dp(36), ui.dp(36)));
                h.name = ui.label("", 15, ui.text, false);
                h.name.setPadding(ui.dp(14), 0, ui.dp(8), 0);
                h.name.setSingleLine(true);
                row.addView(h.name, new LinearLayout.LayoutParams(0, LinearLayout.LayoutParams.WRAP_CONTENT, 1f));
                h.check = new CheckBox(AppsActivity.this);
                h.check.setClickable(false);
                h.check.setFocusable(false);
                h.check.setButtonTintList(new ColorStateList(new int[][]{{android.R.attr.state_checked}, {}}, new int[]{ui.accent, ui.sub}));
                row.addView(h.check);
                row.setLayoutParams(new ListView.LayoutParams(ListView.LayoutParams.MATCH_PARENT, ui.dp(60)));
                row.setTag(h);
                v = row;
            } else {
                h = (Holder) v.getTag();
            }
            Item it = shown.get(p);
            h.icon.setImageDrawable(it.icon);
            h.name.setText(it.name);
            h.check.setChecked(allApps || picked.contains(it.pkg));
            return v;
        }
    }

    private static final class Holder {
        ImageView icon;
        TextView name;
        CheckBox check;
    }
}
