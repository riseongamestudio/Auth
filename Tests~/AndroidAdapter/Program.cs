﻿﻿using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GooglePlayGames;
using RiseOn.Auth;
using UnityEngine;

internal static class Program {
    private static int Main() {
        try {
            var context = new Pump(); SynchronizationContext.SetSynchronizationContext(context); AuthThread.Capture();
            var task = Check();
            var deadline = DateTime.UtcNow.AddSeconds(20);
            while (!task.IsCompleted) {
                if (DateTime.UtcNow > deadline) throw new TimeoutException("Adapter checks did not complete.");
                if (context.work.TryDequeue(out var callback)) callback(); else Thread.Sleep(1);
            }
            task.GetAwaiter().GetResult();
            Console.WriteLine("PASS: 13 Android adapter/session checks; signed-in validation refreshes native identity without prompting.");
            return 0;
        } catch (Exception error) { Console.Error.WriteLine(error); return 1; }

        static async Task Check() {
            using var adapter = new AndroidAuth(); using var session = new AuthSession(adapter);
            var seen = new List<AuthState>(); using var observer = session.Observe(seen.Add);
            var first = await session.Connect(false);
            Require(first.Value.Self.Id is "native-player-A" && AndroidJavaClass.manualConnects is 0, "Boot uses native identity without manual UI.");
            var oldGeneration = session.State.Generation;
            AndroidJavaClass.nativeId = null;
            await session.RefreshAsync();
            Require(session.State.Status is AuthStatus.LocalOnly && session.State.Self == null && session.State.Generation > oldGeneration, "Native loss clears cached A and advances generation.");
            var lostGeneration = session.State.Generation;
            var lost = await session.Connect(true);
            Require(lost.Value.Status is AuthStatus.LocalOnly && lost.Value.Self == null && lost.Value.Generation == lostGeneration && AndroidJavaClass.manualConnects is 1, "Manual retry cannot restore cached A while native is unauthenticated.");
            AndroidJavaClass.nativeId = "native-player-B";
            var recovered = await session.Connect(true);
            Require(recovered.Value.Self.Id is "native-player-B" && recovered.Value.Generation > lostGeneration && AndroidJavaClass.manualConnects is 2 && ReferenceEquals(seen[^1], recovered.Value), "Retry resolves current B, generation, observer, and waiter consistently.");
            var version = session.State.Version; var count = AndroidJavaClass.connects;
            var duplicate = await session.Connect(true);
            Require(duplicate.Value.Self.Id is "native-player-B" && session.State.Version == version && AndroidJavaClass.connects == count, "Already signed in revalidates without another prompt.");
            var signedInGeneration = session.State.Generation;
            var validated = await session.ValidateAsync(signedInGeneration);
            Require(validated.Succeeded && validated.Value.Self.Id is "native-player-B" && AndroidJavaClass.connects == count, "Signed-in validation checks native identity without another connect.");
            AndroidJavaClass.nativeId = null;
            var invalidated = await session.ValidateAsync(signedInGeneration);
            Require(!invalidated.Succeeded && invalidated.Error.Code is AuthCode.StaleSession && session.State.Self == null && AndroidJavaClass.connects == count, "Validation rejects a cached signed-in identity after native sign-out without prompting.");
            AndroidJavaClass.nativeId = "native-player-B";
            var oldSession = await session.ValidateAsync(signedInGeneration);
            Require(!oldSession.Succeeded && oldSession.Error.Code is AuthCode.StaleSession && session.State.Generation > signedInGeneration, "Restored native identity cannot revive an old session generation.");
            Require((await session.ValidateAsync(session.State.Generation)).Succeeded && AndroidJavaClass.connects == count, "Current restored generation validates with no interactive sign-in.");
            var photo = await session.LoadPhoto(session.State.Self);
            Require(photo.Succeeded && photo.Value == null && AndroidJavaClass.photoId is "native-player-B", "Photo uses B's native ID and nullable image, never vendor A.");
            AndroidJavaClass.nativeId = null; await session.RefreshAsync();
            AndroidJavaClass.defer = true; AndroidJavaClass.nativeId = "old-player-C";
            var pending = session.Connect(true); var shared = session.Connect(true);
            Require(ReferenceEquals(pending, shared) && !pending.IsCompleted && AndroidJavaClass.pending.Count is 1, "Deferred native callback keeps one shared attempt.");
            session.Dispose(); AndroidJavaClass.pending[0]();
            Require((await pending).Error.Code is AuthCode.StaleSession && session.State.Self == null, "Shutdown ignores the delayed identity and completes the waiter as stale.");
            AndroidJavaClass.defer = false; AndroidJavaClass.nativeId = null; AndroidJavaClass.domain = "com.google.android.gms.common.api.ApiException"; AndroidJavaClass.code = "10";
            using var failed = new AuthSession(new AndroidAuth());
            var configuration = await failed.Connect(true);
            Require(!configuration.Succeeded && configuration.Error.Code is AuthCode.Configuration && configuration.Error.VendorCode is "10" && PlayGamesPlatform.calls is 0, "Configuration preserves native code; no cached vendor API was used.");
        }
        static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); Console.WriteLine("PASS " + message); }
    }
    private sealed class Pump : SynchronizationContext {
        internal readonly ConcurrentQueue<Action> work = new();
        public override void Post(SendOrPostCallback callback, object state) { work.Enqueue(() => callback(state)); }
    }
}