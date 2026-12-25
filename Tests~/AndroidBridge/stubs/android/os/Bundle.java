package android.os;
public class Bundle {
    public final java.util.Map<String,Boolean> values=new java.util.HashMap<>();
    public boolean getBoolean(String key,boolean fallback) { return values.getOrDefault(key,fallback); }
}
