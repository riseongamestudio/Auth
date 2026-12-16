import android.app.Activity;
import android.content.Intent;
import com.riseon.auth.AccountHelpBridge;

public final class AccountHelpBridgeChecks {
    private static final String URL = "https://support.google.com/googleplay/answer/14754238";
    private static int checks;
    private static void check(boolean value) { if (!value) throw new AssertionError("check " + checks); ++checks; }
    private static final class Result implements AccountHelpBridge.Callback {
        int calls, route = -1;
        public void complete(int route, String message) { ++calls; this.route = route; }
    }
    private static Result open(Activity activity) {
        Result result = new Result(); AccountHelpBridge.open(activity, URL, result);
        if (activity != null) { check(result.calls == 0); activity.drain(); }
        check(result.calls == 1); return result;
    }
    public static void main(String[] args) {
        check(open(null).route == 0);
        Activity closing = new Activity(); closing.destroyed = true; check(open(closing).route == 0 && closing.started.isEmpty());
        Activity lateClosing = new Activity(); Result late = new Result(); AccountHelpBridge.open(lateClosing, URL, late); lateClosing.finishing = true; lateClosing.drain(); check(late.route == 0 && lateClosing.started.isEmpty());
        Activity invalid = new Activity(); Result bad = new Result(); AccountHelpBridge.open(invalid, "https://evil.example", bad); invalid.drain(); check(bad.route == 0 && invalid.started.isEmpty());
        Activity preferred = new Activity(); preferred.packages.preferred = "org.browser"; preferred.packages.add("com.android.chrome"); preferred.packages.add("org.browser");
        check(open(preferred).route == 1); Intent overlay = preferred.started.get(0);
        check(overlay.pkg.equals("org.browser") && overlay.extras.values.containsKey("android.support.customtabs.extra.SESSION"));
        check(overlay.action.equals(Intent.ACTION_VIEW) && overlay.category.equals(Intent.CATEGORY_BROWSABLE) && overlay.uri.value.equals(URL));
        Activity chrome = new Activity(); chrome.packages.add("other"); chrome.packages.add("com.android.chrome"); check(open(chrome).route == 1 && chrome.started.get(0).pkg.equals("com.android.chrome"));
        Activity serviceOnly = new Activity(); serviceOnly.packages.add("not.browser"); serviceOnly.packages.nonBrowsers.add("not.browser"); check(open(serviceOnly).route == 2 && serviceOnly.started.get(0).extras == null);
        Activity noTabs = new Activity(); check(open(noTabs).route == 2 && noTabs.started.get(0).pkg == null);
        Activity restricted = new Activity(); restricted.packages.restricted = true; check(open(restricted).route == 2);
        Activity fallback = new Activity(); fallback.packages.add("org.browser"); fallback.rejectOverlay = true;
        check(open(fallback).route == 2 && fallback.started.size() == 2 && fallback.started.get(1).extras == null && fallback.started.get(1).pkg == null);
        Activity none = new Activity(); none.packages.add("org.browser"); none.rejectOverlay = true; none.rejectView = true; check(open(none).route == 0 && none.started.size() == 2);
        System.out.println("Account help bridge checks PASS: " + checks);
    }
}
