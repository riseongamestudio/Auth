import android.app.Activity;
import com.google.android.gms.common.api.ApiException;
import com.google.android.gms.games.*;
import com.google.android.gms.tasks.Task;
import com.riseon.auth.AuthActivity;
import com.riseon.auth.AuthBridge;
import com.riseon.auth.AuthStart;

public final class BridgeChecks {
    public static void main(String[] args) {
        try { check(); System.out.println("PASS: 18 native bridge contract checks (modeled Tasks/PlayGames)."); }
        catch (Throwable error) { error.printStackTrace(System.err); System.exit(1); }
    }
    private static void check() {
        Activity activity=new Activity(); State state=new State(); Photo photo=new Photo();
        android.os.Bundle data=new android.os.Bundle(); activity.getPackageManager().application.metaData=data;
        data.values.put("com.riseon.auth.SIGN_IN_NEW_PLAYERS",false); new AuthStart().attach(activity);
        require(AuthBridge.choice(activity)==-1 && !PlayGamesSdk.started,"A new player starts as a guest when the project says so.");
        data.values.clear(); AuthBridge.setChoice(activity,false); new AuthStart().attach(activity);
        require(AuthBridge.choice(activity)==0 && !PlayGamesSdk.started,"A signed-out game starts without Play Games.");
        AuthBridge.connect(activity,false,state);
        require(PlayGamesSdk.started && Activity.opened==AuthActivity.class,"Signing in starts Play Games in the same run, with the screen that shows it the game.");
        require(activity.getApplication().callbacks.isEmpty() && "native-A".equals(state.id),"The sign-in goes on once the game is back in front.");
        Activity.opened=null; AuthBridge.connect(activity,false,state);
        require(Activity.opened==null,"A started Play Games signs in directly.");
        PlayGamesSdk.started=false; AuthBridge.setChoice(activity,true); data.values.put("com.riseon.auth.SIGN_IN_NEW_PLAYERS",false); new AuthStart().attach(activity);
        require(PlayGamesSdk.started,"A player who signed in before starts Play Games with the game.");
        AuthBridge.connect(activity,false,state);
        require("native-A".equals(state.id) && PlayGames.signIn.prompts==0,"Automatic attempt reads native A without signIn UI.");
        PlayGames.signIn.authentication.result.authenticated=false;
        AuthBridge.connect(activity,true,state);
        require(state.id==null && "NotAuthenticated".equals(state.code) && PlayGames.signIn.prompts==1,"Manual success cannot override current unauthenticated state.");
        require("GooglePlayGames.AuthenticationResult".equals(state.domain) && !state.message.toLowerCase().contains("profile"),"NotAuthenticated does not infer that a player profile is missing.");
        PlayGames.signIn.authentication.result.authenticated=true;
        PlayGames.players.current.result=new Player("native-B");
        AuthBridge.connect(activity,true,state);
        require("native-B".equals(state.id) && state.domain==null && PlayGames.signIn.prompts==2,"Manual attempt returns current B and uses native signIn.");
        AuthBridge.refresh(activity,state);
        require("native-B".equals(state.id) && PlayGames.signIn.prompts==2,"Resume refresh never prompts.");
        PlayGames.signIn.authentication.error=new ApiException(4); AuthBridge.refresh(activity,state);
        require("4".equals(state.code) && state.domain.endsWith("ApiException") && PlayGames.signIn.prompts==2,"SIGN_IN_REQUIRED retains its supplied raw domain/code without forcing signIn.");
        PlayGames.signIn.authentication.error=null;
        PlayGames.signIn.manual.canceled=true; AuthBridge.connect(activity,true,state);
        require(state.id==null && "Canceled".equals(state.code),"Canceled Task completes once as canceled.");
        PlayGames.signIn.manual.canceled=false; PlayGames.signIn.manual.error=new ApiException(10); AuthBridge.connect(activity,true,state);
        require(state.id==null && "10".equals(state.code) && state.domain.endsWith("ApiException"),"Native configuration error retains domain/code.");
        PlayGames.signIn.manual.error=null; PlayGames.players.current.result=null; AuthBridge.connect(activity,true,state);
        require(state.id==null && "10".equals(state.code),"Missing native current player is a configuration invariant failure.");
        AuthBridge.photo(activity,"native-B",photo);
        require(photo.url==null && photo.domain==null && "native-B".equals(PlayGames.players.requestedId),"Photo loads the requested native player and allows null image.");
        PlayGames.players.photo.result.get().photo="https://example.invalid/b.png"; AuthBridge.photo(activity,"native-B",photo);
        require("https://example.invalid/b.png".equals(photo.url) && photo.domain==null,"Photo copies the requested player's URI.");
        PlayGames.players.photo.result=new AnnotatedData<>(new Player("stale-A")); AuthBridge.photo(activity,"native-B",photo);
        require(photo.url==null && "InvalidPlayer".equals(photo.code),"Photo rejects a mismatched returned player.");
    }
    private static void require(boolean valid,String message) { if(!valid)throw new AssertionError(message); System.out.println("PASS "+message); }
    private static final class State implements AuthBridge.Callback {
        String id,domain,code,message;
        public void complete(String id,String name,String domain,String code,String message) { this.id=id;this.domain=domain;this.code=code;this.message=message; }
    }
    private static final class Photo implements AuthBridge.PhotoCallback {
        String url,domain,code;
        public void complete(String url,String domain,String code,String message) { this.url=url;this.domain=domain;this.code=code; }
    }
}
