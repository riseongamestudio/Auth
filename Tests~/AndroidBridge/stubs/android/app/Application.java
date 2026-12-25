package android.app;
import android.os.Bundle;
public class Application extends android.content.Context {
    public final java.util.List<ActivityLifecycleCallbacks> callbacks=new java.util.ArrayList<>();
    public void registerActivityLifecycleCallbacks(ActivityLifecycleCallbacks value) { callbacks.add(value); }
    public void unregisterActivityLifecycleCallbacks(ActivityLifecycleCallbacks value) { callbacks.remove(value); }
    public interface ActivityLifecycleCallbacks {
        void onActivityCreated(Activity activity, Bundle state); void onActivityStarted(Activity activity); void onActivityResumed(Activity activity); void onActivityPaused(Activity activity);
        void onActivityStopped(Activity activity); void onActivitySaveInstanceState(Activity activity, Bundle state); void onActivityDestroyed(Activity activity);
    }
}
