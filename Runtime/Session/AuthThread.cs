﻿﻿using System;
using System.Threading;
using System.Threading.Tasks;

namespace RiseOn.Auth {
    internal static class AuthThread {
        private static SynchronizationContext context;
        private static int thread;
        internal static void Capture() {
            context = SynchronizationContext.Current ?? throw new InvalidOperationException("Auth requires Unity's main thread context.");
            thread = Environment.CurrentManagedThreadId;
        }
        internal static bool IsMain => thread == Environment.CurrentManagedThreadId;
        internal static void Post(Action action) {
            if (IsMain) { action(); return; }
            var target = context ?? throw new InvalidOperationException("Auth main thread has not been captured.");
            target.Post(_ => action(), null);
        }
        internal static T Call<T>(Func<T> action) {
            if (IsMain) return action();
            if (context == null) throw new InvalidOperationException("Run Auth from Unity after its main thread context has been captured.");
            if (IsMain) return action();
            T result = default; Exception failure = null;
            context.Send(_ => { try { result = action(); } catch (Exception error) { failure = error; } }, null);
            if (failure != null) throw failure;
            return result;
        }
        internal static Task<T> Run<T>(Func<Task<T>> action) { return Call(action); }
        internal static async Task<AuthResult<T>> Wait<T>(Task<AuthResult<T>> task, CancellationToken token, AuthPlatform platform, string operation) {
            if (!token.CanBeCanceled) return await task;
            var canceled = new TaskCompletionSource<bool>();
            using (token.Register(() => Post(() => canceled.TrySetResult(true)))) {
                if (await Task.WhenAny(task, canceled.Task) != task) return AuthResult<T>.Failure(new(AuthCode.Canceled, operation, platform, "Only this waiter was canceled."));
                return await task;
            }
        }
    }
}