package android.os;
import java.util.HashMap;
public class Bundle {
    public final HashMap<String,Object> values = new HashMap<>();
    public void putBinder(String key, Object value) { values.put(key, value); }
}
