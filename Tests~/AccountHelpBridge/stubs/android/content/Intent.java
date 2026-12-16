package android.content;
import android.net.Uri;
import android.os.Bundle;
public class Intent {
    public static final String ACTION_VIEW = "android.intent.action.VIEW", CATEGORY_BROWSABLE = "android.intent.category.BROWSABLE";
    public final String action;
    public final Uri uri;
    public String pkg, category;
    public Bundle extras;
    public Intent(String action) { this(action, null); }
    public Intent(String action, Uri uri) { this.action = action; this.uri = uri; }
    public Intent setPackage(String pkg) { this.pkg = pkg; return this; }
    public Intent addCategory(String category) { this.category = category; return this; }
    public Intent putExtras(Bundle extras) { this.extras = extras; return this; }
}
