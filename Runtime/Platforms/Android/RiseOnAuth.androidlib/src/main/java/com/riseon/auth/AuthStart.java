package com.riseon.auth;

import android.content.ContentProvider;
import android.content.ContentValues;
import android.content.Context;
import android.content.pm.PackageManager;
import android.database.Cursor;
import android.net.Uri;
import com.google.android.gms.games.PlayGamesSdk;

/**
 * Starts Play Games with the game, in place of Google's own PlayGamesInitProvider, which the build takes out. Starting signs in and greets the player,
 * so a game they are signed out of leaves Play Games alone until they sign in.
 */
public final class AuthStart extends ContentProvider {
    /** In the manifest: false when a new player starts as a guest. */
    private static final String NEW_PLAYERS = "com.riseon.auth.SIGN_IN_NEW_PLAYERS";
    static boolean started;

    static void start(Context context) {
        PlayGamesSdk.initialize(context);
        started = true;
    }
    private static boolean wanted(Context context) {
        int choice = AuthBridge.choice(context);
        if (choice >= 0) return choice == 1;
        try {
            var data = context.getPackageManager().getApplicationInfo(context.getPackageName(), PackageManager.GET_META_DATA).metaData;
            return data == null || data.getBoolean(NEW_PLAYERS, true);
        } catch (PackageManager.NameNotFoundException error) { throw new IllegalStateException(error); }
    }
    @Override public boolean onCreate() {
        Context context = getContext();
        if (context != null && wanted(context)) start(context);
        return true;
    }
    @Override public Cursor query(Uri uri, String[] projection, String selection, String[] arguments, String order) { return null; }
    @Override public String getType(Uri uri) { return null; }
    @Override public Uri insert(Uri uri, ContentValues values) { return null; }
    @Override public int delete(Uri uri, String selection, String[] arguments) { return 0; }
    @Override public int update(Uri uri, ContentValues values, String selection, String[] arguments) { return 0; }
}
