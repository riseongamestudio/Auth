package android.app;
import java.util.ArrayList;
public class Activity extends android.content.Context {
    public static Class<?> opened;
    private static final Application application=new Application();
    public Application getApplication() { return application; }
    public void runOnUiThread(Runnable action) { action.run(); }
    public void startActivityForResult(android.content.Intent intent, int code) { }
    public void startActivity(android.content.Intent intent) {
        opened=intent.target;
        for (Application.ActivityLifecycleCallbacks callback : new ArrayList<>(application.callbacks)) callback.onActivityResumed(this);
    }
    protected void onCreate(android.os.Bundle state) { }
    public void finish() { }
}
