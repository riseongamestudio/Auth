package com.google.android.gms.games;
import com.google.android.gms.tasks.Task;
public class PlayersClient {
    public Task<Player> current=new Task<>(new Player("native-A"));
    public Task<AnnotatedData<Player>> photo=new Task<>(new AnnotatedData<>(new Player("native-B")));
    public String requestedId;
    public Task<Player> getCurrentPlayer() { return current; }
    public Task<AnnotatedData<Player>> loadPlayer(String id) { requestedId=id; return photo; }
}
