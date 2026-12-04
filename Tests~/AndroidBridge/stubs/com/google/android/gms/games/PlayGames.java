package com.google.android.gms.games;
import android.app.Activity;
public class PlayGames {
    public static final GamesSignInClient signIn=new GamesSignInClient();
    public static final PlayersClient players=new PlayersClient();
    public static GamesSignInClient getGamesSignInClient(Activity activity) { return signIn; }
    public static PlayersClient getPlayersClient(Activity activity) { return players; }
}
