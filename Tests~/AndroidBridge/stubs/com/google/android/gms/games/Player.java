package com.google.android.gms.games;
import android.net.Uri;
public class Player { public String id, photo; public Player(String id) { this.id=id; } public String getPlayerId() { return id; } public String getDisplayName() { return id; } public Uri getHiResImageUri() { return photo==null?null:new Uri(photo); } }
