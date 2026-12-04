package com.google.android.gms.games;
import com.google.android.gms.tasks.Task;
public class GamesSignInClient {
    public Task<AuthenticationResult> authentication=new Task<>(new AuthenticationResult(true));
    public Task<AuthenticationResult> manual=new Task<>(new AuthenticationResult(true));
    public int reads, prompts;
    public Task<AuthenticationResult> isAuthenticated() { ++reads; return authentication; }
    public Task<AuthenticationResult> signIn() { ++prompts; return manual; }
}
