package android.content.pm;
import android.content.Intent;
import java.util.*;
public class PackageManager {
    public static final int MATCH_DEFAULT_ONLY = 65536;
    public String preferred;
    public boolean restricted;
    public final List<ResolveInfo> providers = new ArrayList<>();
    public final Set<String> nonBrowsers = new HashSet<>();
    public void add(String name) { ResolveInfo info = new ResolveInfo(); info.serviceInfo = new ResolveInfo.ServiceInfo(); info.serviceInfo.packageName = name; providers.add(info); }
    public List<ResolveInfo> queryIntentServices(Intent intent, int flags) {
        if (restricted) throw new SecurityException("restricted discovery");
        if (!intent.action.equals("android.support.customtabs.action.CustomTabsService")) throw new AssertionError("wrong service");
        return providers;
    }
    public ResolveInfo resolveActivity(Intent intent, int flags) {
        String name = intent.pkg != null ? intent.pkg : preferred;
        if (name == null || nonBrowsers.contains(name)) return null;
        ResolveInfo info = new ResolveInfo(); info.activityInfo = new ResolveInfo.ActivityInfo(); info.activityInfo.packageName = name; return info;
    }
}
