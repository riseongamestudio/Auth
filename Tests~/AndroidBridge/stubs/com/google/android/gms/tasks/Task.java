package com.google.android.gms.tasks;
import java.util.function.Consumer;
public class Task<T> {
    public T result; public Exception error; public boolean canceled;
    public Task(T result) { this.result=result; }
    public boolean isCanceled() { return canceled; }
    public boolean isSuccessful() { return !canceled && error==null; }
    public T getResult() { return result; }
    public Exception getException() { return error; }
    public Task<T> addOnCompleteListener(Consumer<Task<T>> callback) { callback.accept(this); return this; }
}
