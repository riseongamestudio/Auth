package android.content.pm;
public class PackageManager {
    public static final int GET_META_DATA=128;
    public static class NameNotFoundException extends Exception { }
    public final ApplicationInfo application=new ApplicationInfo();
    public ApplicationInfo getApplicationInfo(String name,int flags) throws NameNotFoundException { return application; }
}
