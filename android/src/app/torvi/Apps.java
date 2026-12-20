package app.torvi;

import android.content.Context;
import android.content.SharedPreferences;

import java.util.HashSet;
import java.util.Set;

final class Apps {
    private static final String PREFS = "torvi";

    private Apps() {
    }

    private static SharedPreferences prefs(Context c) {
        return c.getSharedPreferences(PREFS, Context.MODE_PRIVATE);
    }

    static boolean all(Context c) {
        return prefs(c).getBoolean("all", true);
    }

    static Set<String> selected(Context c) {
        return new HashSet<>(prefs(c).getStringSet("apps", new HashSet<>()));
    }

    static void save(Context c, boolean all, Set<String> apps) {
        prefs(c).edit().putBoolean("all", all).putStringSet("apps", new HashSet<>(apps)).apply();
    }

    static boolean filtering(Context c) {
        return !all(c) && !selected(c).isEmpty();
    }
}
