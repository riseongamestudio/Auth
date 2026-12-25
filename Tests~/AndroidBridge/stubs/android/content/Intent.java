package android.content;
public class Intent {
    public Class<?> target;
    public Intent(String action) { }
    public Intent(Context context,Class<?> target) { this.target=target; }
    public Intent setPackage(String name) { return this; }
}
