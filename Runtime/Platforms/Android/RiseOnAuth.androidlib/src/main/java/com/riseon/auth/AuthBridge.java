package com.riseon.auth;

import android.app.Activity;
import android.content.Context;
import android.content.Intent;
import android.net.Uri;
import com.google.android.gms.common.api.ApiException;
import com.google.android.gms.games.PlayGames;

/** Uses native authentication and player data independently of the Unity plugin's cached user. */
public final class AuthBridge {
    private static final int SETTINGS_REQUEST = 0x5241;
    private static final String PREFERENCES = "com.riseon.auth", CHOICE = "signIn";

    private AuthBridge() {}
    /** 1 when the player last signed in to this game, 0 when out of it, -1 before the first one. AuthStart reads it before Unity starts, so it is not one of Unity's own preferences. */
    public static int choice(Context context) {
        return context.getSharedPreferences(PREFERENCES, Context.MODE_PRIVATE).getInt(CHOICE, -1);
    }
    public static void setChoice(Context context, boolean signedIn) {
        context.getSharedPreferences(PREFERENCES, Context.MODE_PRIVATE).edit().putInt(CHOICE, signedIn ? 1 : 0).commit();
    }
    public interface Callback {
        void complete(String id, String name, String domain, String code, String message);
    }
    public interface PhotoCallback {
        void complete(String url, String domain, String code, String message);
    }
    public static void connect(Activity activity, boolean manual, Callback callback) {
        activity.runOnUiThread(() -> {
            try {
                if (!AuthStart.started) { AuthActivity.start(activity, game -> connect(game, manual, callback)); return; }
                if (!manual) { refresh(activity, callback); return; }
                PlayGames.getGamesSignInClient(activity).signIn().addOnCompleteListener(task -> {
                    if (task.isCanceled()) { canceled(callback); return; }
                    if (!task.isSuccessful()) { fail(callback, task.getException()); return; }
                    // Re-read native identity even after signIn reports success.
                    refresh(activity, callback);
                });
            } catch (Exception error) { fail(callback, error); }
        });
    }
    public static void refresh(Activity activity, Callback callback) {
        activity.runOnUiThread(() -> {
            try {
                PlayGames.getGamesSignInClient(activity).isAuthenticated().addOnCompleteListener(task -> {
                    if (task.isCanceled()) { canceled(callback); return; }
                    if (!task.isSuccessful()) { fail(callback, task.getException()); return; }
                    if (!task.getResult().isAuthenticated()) {
                        callback.complete(null, null, "GooglePlayGames.AuthenticationResult", "NotAuthenticated", "Play Games is not authenticated.");
                        return;
                    }
                    readPlayer(activity, callback);
                });
            } catch (Exception error) { fail(callback, error); }
        });
    }
    private static void readPlayer(Activity activity, Callback callback) {
        try {
            PlayGames.getPlayersClient(activity).getCurrentPlayer().addOnCompleteListener(task -> {
                if (task.isCanceled()) { canceled(callback); return; }
                if (!task.isSuccessful()) { fail(callback, task.getException()); return; }
                var player = task.getResult();
                if (player == null || player.getPlayerId() == null || player.getPlayerId().trim().isEmpty()) {
                    callback.complete(null, null, "GooglePlayGames.Player", "10", "Play Games returned an invalid current player.");
                    return;
                }
                callback.complete(player.getPlayerId(), player.getDisplayName(), null, null, null);
            });
        } catch (Exception error) { fail(callback, error); }
    }
    public static void photo(Activity activity, String id, PhotoCallback callback) {
        activity.runOnUiThread(() -> {
            try {
                PlayGames.getPlayersClient(activity).loadPlayer(id).addOnCompleteListener(task -> {
                    if (task.isCanceled()) { callback.complete(null, "GooglePlayGames.Task", "Canceled", "The native photo task was canceled."); return; }
                    if (!task.isSuccessful()) { photoFailure(callback, task.getException()); return; }
                    var data = task.getResult();
                    var player = data == null ? null : data.get();
                    if (player == null || !id.equals(player.getPlayerId())) {
                        callback.complete(null, "GooglePlayGames.Player", "InvalidPlayer", "Play Games did not return the requested player.");
                        return;
                    }
                    Uri uri = player.getHiResImageUri();
                    callback.complete(uri == null ? null : uri.toString(), null, null, null);
                });
            } catch (Exception error) { photoFailure(callback, error); }
        });
    }
    /**
     * Opens Google's Play Games settings over the game, with the sign-in account in them. Throws when the device has no such screen.
     * The screen closes at once unless it is started for a result, which is how it learns what game asks. The result itself says nothing.
     */
    public static void openAccountSettings(Activity activity) {
        activity.startActivityForResult(new Intent("com.google.android.gms.games.ui.settings.LAUNCH_GAMES_SETTINGS_V2").setPackage("com.google.android.gms"), SETTINGS_REQUEST);
    }
    private static void canceled(Callback callback) {
        callback.complete(null, null, "GooglePlayGames.Task", "Canceled", "The native authentication task was canceled.");
    }
    private static void fail(Callback callback, Exception error) {
        String code = error instanceof ApiException ? Integer.toString(((ApiException)error).getStatusCode()) : null;
        callback.complete(null, null, error.getClass().getName(), code, error.getMessage());
    }
    private static void photoFailure(PhotoCallback callback, Exception error) {
        String code = error instanceof ApiException ? Integer.toString(((ApiException)error).getStatusCode()) : null;
        callback.complete(null, error.getClass().getName(), code, error.getMessage());
    }
}
