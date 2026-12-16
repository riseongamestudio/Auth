package android.app;
import android.content.Intent;
import android.content.pm.PackageManager;
import java.util.*;
public class Activity {
    public boolean finishing, destroyed, rejectOverlay, rejectView;
    public final PackageManager packages = new PackageManager();
    public final List<Intent> started = new ArrayList<>();
    public final List<Runnable> queued = new ArrayList<>();
    public void runOnUiThread(Runnable runnable) { queued.add(runnable); }
    public void drain() { for (Runnable runnable : queued) runnable.run(); queued.clear(); }
    public boolean isFinishing() { return finishing; }
    public boolean isDestroyed() { return destroyed; }
    public PackageManager getPackageManager() { return packages; }
    public void startActivity(Intent intent) {
        started.add(intent);
        if (intent.extras != null ? rejectOverlay : rejectView) throw new IllegalStateException("no handler");
    }
}
