package android.content.pm;
public class ResolveInfo {
    public ActivityInfo activityInfo;
    public ServiceInfo serviceInfo;
    public static class ActivityInfo { public String packageName; }
    public static class ServiceInfo { public String packageName; }
}
