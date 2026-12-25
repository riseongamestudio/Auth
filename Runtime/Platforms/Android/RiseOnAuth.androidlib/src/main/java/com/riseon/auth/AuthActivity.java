package com.riseon.auth;

import android.app.Activity;
import android.app.Application;
import android.content.Intent;
import android.os.Bundle;

/**
 * Starts Play Games while the game already runs. Its SDK learns the screen in front from what the system reports, so it does not know a game that was there before it,
 * and its sign-in then ends as if the player had canceled. This screen opens and closes at once without showing anything, and the system reports the game again.
 */
public final class AuthActivity extends Activity {
    interface Ready { void run(Activity game); }

    static void start(Activity game, Ready ready) {
        AuthStart.start(game);
        Application application = game.getApplication();
        application.registerActivityLifecycleCallbacks(new Application.ActivityLifecycleCallbacks() {
            @Override public void onActivityResumed(Activity activity) {
                application.unregisterActivityLifecycleCallbacks(this);
                ready.run(activity);
            }
            @Override public void onActivityCreated(Activity activity, Bundle state) { }
            @Override public void onActivityStarted(Activity activity) { }
            @Override public void onActivityPaused(Activity activity) { }
            @Override public void onActivityStopped(Activity activity) { }
            @Override public void onActivitySaveInstanceState(Activity activity, Bundle state) { }
            @Override public void onActivityDestroyed(Activity activity) { }
        });
        game.startActivity(new Intent(game, AuthActivity.class));
    }
    @Override protected void onCreate(Bundle state) {
        super.onCreate(state);
        finish();
    }
}
