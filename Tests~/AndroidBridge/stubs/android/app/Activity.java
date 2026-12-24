package android.app;
public class Activity {
    public void runOnUiThread(Runnable action) { action.run(); }
    public void startActivityForResult(android.content.Intent intent, int code) { }
}
