package android.content;
public class SharedPreferences {
    private final java.util.Map<String,Integer> values=new java.util.HashMap<>();
    public int getInt(String key,int fallback) { return values.getOrDefault(key,fallback); }
    public Editor edit() { return new Editor(); }
    public class Editor {
        public Editor putInt(String key,int value) { values.put(key,value); return this; }
        public boolean commit() { return true; }
    }
}
