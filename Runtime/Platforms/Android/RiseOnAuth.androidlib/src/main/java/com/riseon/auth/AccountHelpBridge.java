package com.riseon.auth;

import android.app.Activity;
import android.content.Intent;
import android.content.pm.PackageManager;
import android.content.pm.ResolveInfo;
import android.net.Uri;
import android.os.Bundle;
import java.util.List;

/** Launches the browser-owned Custom Tabs protocol; never constructs a WebView. */
public final class AccountHelpBridge {
    private static final String SERVICE = "android.support.customtabs.action.CustomTabsService";
    private static final String SESSION = "android.support.customtabs.extra.SESSION";
    private AccountHelpBridge() {}
    public interface Callback { void complete(int route, String message); }

    public static void open(Activity activity, String url, Callback callback) {
        if (activity == null) { callback.complete(0, "The Unity Activity is unavailable."); return; }
        activity.runOnUiThread(() -> {
            if (activity.isFinishing() || activity.isDestroyed()) { callback.complete(0, "The Unity Activity is closing."); return; }
            // Only these package-owned official pages are accepted by this JNI entry point.
            if (!"https://support.google.com/googleplay/answer/14754238".equals(url)) {
                callback.complete(0, "Invalid account-help URL."); return;
            }
            int route = launch(activity, Uri.parse(url));
            callback.complete(route, route == 0 ? "No browser could open account help." : null);
        });
    }

    private static int launch(Activity activity, Uri uri) {
            try {
                String provider = provider(activity.getPackageManager());
                if (provider != null) {
                    Intent overlay = view(uri).setPackage(provider);
                    // A null session is part of the supported low-level Custom Tabs protocol.
                    Bundle extras = new Bundle(); extras.putBinder(SESSION, null); overlay.putExtras(extras);
                    try { activity.startActivity(overlay); return 1; }
                    catch (RuntimeException unavailable) { /* Try the system URL handler below. */ }
                }
            } catch (RuntimeException unavailable) { /* Browser discovery may be restricted. */ }
            try { activity.startActivity(view(uri)); return 2; }
            catch (RuntimeException unavailable) { return 0; }
    }

    private static Intent view(Uri uri) { return new Intent(Intent.ACTION_VIEW, uri).addCategory(Intent.CATEGORY_BROWSABLE); }
    private static String provider(PackageManager packages) {
        Intent service = new Intent(SERVICE);
        List<ResolveInfo> providers = packages.queryIntentServices(service, 0);
        ResolveInfo preferred = packages.resolveActivity(view(Uri.parse("https://www.example.com")), PackageManager.MATCH_DEFAULT_ONLY);
        String browser = preferred != null && preferred.activityInfo != null ? preferred.activityInfo.packageName : null;
        String first = null;
        for (ResolveInfo provider : providers) {
            if (provider.serviceInfo == null) continue;
            String name = provider.serviceInfo.packageName;
            // Confirm it also handles web links; a service alone is not a URL handler.
            if (packages.resolveActivity(view(Uri.parse("https://www.example.com")).setPackage(name), 0) == null) continue;
            if (name.equals(browser)) return name;
            if (first == null || name.equals("com.android.chrome")) first = name;
        }
        return first;
    }
}
