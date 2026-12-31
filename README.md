# RiseOn Auth

Unity developers use `com.riseon.auth` to connect Google Play Games v2 on Android or Game Center on iOS. Games receive session state and managed players through `RiseOn.Auth` and decide when to use cloud saves, leaderboards, achievements, or friends.

## Contents

- [Requirements](#requirements)
- [Installation](#installation)
- [Before Google Play Games is set up](#before-google-play-games-is-set-up)
- [Overview](#overview)
- [Quick start](#quick-start)
- [Sign in, sign out, switch account](#sign-in-sign-out-switch-account)
- [AI setup and feedback](#ai-setup-and-feedback)
- [Current integration contract](#current-integration-contract)
- [Manual startup scaffolds](#manual-startup-scaffolds)
- [Components](#components)
- [Change log](#change-log)
- [Boot profiles](#boot-profiles)
- [License](#license)

## Requirements

| Dependency | Installation | Purpose |
|---|---|---|
| Unity 6000.7.0f1 or newer | Unity Hub | Editor and builds |
| [Odin Inspector](https://odininspector.com) 4.1 | By hand from the Asset Store, before this package | Editor controls; every RiseOn package requires it |
| `com.cysharp.unitask` | Automatic, OpenUPM registry | Async API |
| `com.riseon.bootstrap` | Automatic, RiseOn registry | Boot steps and startup order |
| `com.riseon.debug` | Automatic, RiseOn registry | Developer tools |
| `com.riseon.core` | Automatic, RiseOn registry | Editor controls and CodeRename |
| `com.riseon.platform` | Automatic, RiseOn registry | The dialog that shows the way to the account settings, and the return from them |
| `com.google.play.games` | Automatic, OpenUPM registry | Google Play Games on Android |
| `com.unity.nuget.newtonsoft-json` | Automatic, Unity registry | CLI action input |
| `com.unity.modules.uielements` | Automatic, built into Unity | UI Toolkit views |
| `com.unity.modules.unitywebrequesttexture` | Automatic, built into Unity | Photo downloads |
| `com.unity.modules.imageconversion` | Automatic, built into Unity | Photo bytes |
| `com.unity.modules.androidjni` | Automatic, built into Unity | Android bridge |
| `com.apple.unityplugin.gamekit` and `com.apple.unityplugin.core` | RiseOn registry, only for iOS on macOS | Game Center sign-in |

The `ODIN_INSPECTOR_4_1` scripting symbol must be defined. Desktop players return `Unsupported`.

Android: set the minimum API level to 24 or higher. Register the game in Play Console, run Google setup with its numeric app ID, then configure signing and testers.

iOS: enable Apple.GameKit and automatic entitlements in Apple Build Settings. Register the app in App Store Connect with Game Center on: before that, Game Center gives a different player ID at every launch, and Auth reports the player as not signed in. Check console setup and provisioning with a real build.

Windows: do not install Apple GameKit or Core. Their native hooks do not support Windows. Remove direct Apple entries from the manifest if there are any.

## Installation

Install Odin Inspector first. Then add this to `Packages/manifest.json`. Keep the registries and packages the project already has.

<!-- riseon:self-install -->
```json
{
  "scopedRegistries": [
    { "name": "RiseOn", "url": "https://upm.riseongamestudio.com", "scopes": ["com.riseon"] },
    { "name": "OpenUPM", "url": "https://package.openupm.com", "scopes": ["com.google", "com.cysharp", "com.annulusgames"] }
  ],
  "dependencies": {
    "com.riseon.auth": "12.0.0"
  }
}
```
<!-- /riseon:self-install -->

Git: in Package Manager, choose **Add package from git URL** and enter `https://github.com/riseongamestudio/Auth.git`. Keep the registries above: the dependencies come from them.

Local: set the dependency to a `file:` path, `"com.riseon.auth": "file:D:/path/to/Auth"`. Keep the registries above: the dependencies come from them.

Play Games comes from [OpenUPM](https://openupm.com/packages/com.google.play.games/). Do not import a second copy of Play Games or External Dependency Manager. If the RiseOn registry entry has a `com.google.play.games` scope, remove it.

iOS on macOS only: add the scope `com.apple.unityplugin` to the RiseOn registry and both `"com.apple.unityplugin.gamekit": "4.1.0"` and `"com.apple.unityplugin.core": "3.3.0"` to `dependencies`. Core needs its own line: Apple's build step reads only the packages listed there, and without Core Xcode stops with undefined symbols. Apple builds target ARM64, iOS 15 or later and macOS 12 or later.

## Before Google Play Games is set up

Install Auth before registering Play Games in Play Console. With no app ID in PlayGamesSettings, a missing vendor manifest or an APP_ID entry that is absent, empty, or exactly the vendor's bare `\u003` prefix means **Not set up**. The manifest the Google plugin creates by itself is expected and should stay in Assets. Do not delete it or enter a fake app ID.

Use `DebugBuild.BuildPlayer(options, DebugBuildType.Tester)` or `Marketing` for this stage. Each absent service produces one build warning explaining what is unavailable. A plain Unity build and a `Final` request remain strict. An ID in only one location, mismatching or nonnumeric IDs, an APP_ID `android:resource` attribute (including a competing value/resource pair), unreadable manifests, and malformed or duplicated profile-creation metadata block every build type. The vendor's literal value and a resolved `android:value="@string/..."` remain supported. There is no persistent bypass toggle. The generated Gradle manifest disables the Play Games init provider for this state so the vendor cannot initialize before Auth; the vendor manifest in Assets stays intact.

At runtime, an unconfigured build exposes `AuthStatus.LocalOnly` with `AuthCode.Configuration` and the message "Google Play Games is not set up in this build". Auth Boot completes as Degraded with its postcondition satisfied. Local achievements retain progress for later synchronization; leaderboard and friends operations return their existing unavailable/authentication errors. Auth logs the missing service once, without a retry loop or per-call warnings. Resume and manual connection requests remain local in that build.

The settings page shows **Not set up** as information with the setup button; partial or invalid setup is an error. After registering the service, run Google's setup tool with the real app ID, choose a profile creation policy, and create the dependents' platform mappings. Apple SDK and entitlement checks remain mandatory on iOS; identifier-based dependent services use the same absent/partial/complete distinction.

## Overview

Every call returns a `RiseOn.Core.Result<T, AuthCode>`: check `IsSuccess`, then read `Value`, or `Code` and `Error` (`Operation`, `Message`, `VendorDomain`, `VendorCode`, `Exception`) on failure. Reading `Value` of a failed result throws. Awaitable calls return `UniTask`; canceling the token throws `OperationCanceledException`, while a player closing a platform dialog returns `AuthCode.Canceled`.

In Play mode, platform stand-ins show only screens a player would see on the active Android or iOS target, in the Editor's light or dark theme. Developer controls are on the pack's settings page and in Debug.

Startup runs through `AuthSdk.Boot` before dependent steps. A `SignInAsync` or `ValidateSessionAsync` call made earlier waits for Boot and then runs; if Boot fails or the platform is unsupported it returns that code. Desktop/WebGL builds pass the platform validator and return Unsupported; Boot returns NotApplicable with a reason, and each pack reports the unsupported platform once during initialization.

Auth consumes native Play Games automatic sign-in results or authenticates Game Center. Android uses GamesSignInClient directly: Boot calls isAuthenticated; a manual retry calls signIn and rereads native authentication/current player. Auth does not restore SignedIn or self photos from the Unity PGS user's cache. Service adapters still guard their operations and must not treat cached vendor C# state as current identity. Sign-in UI belongs to the platform. LocalOnly keeps local play available; incomplete configuration and linkage errors remain Failed.

`AuthSdk.State` is a read-only snapshot that can be read at any time, and `AuthSdk.IsReady` is true once the platform has answered. The static `AuthSdk.StateChanged` event raises each later version on Unity's main thread. Nothing is replayed, so read `State` after subscribing. A session shutdown raises a fresh NotStarted snapshot and keeps subscribers for a later Boot, including Editor simulation reset. Unsubscribe with the owner of the handler. Getters never initialize the SDK.

A game settings button can call `SignInAsync`. Concurrent callers share one attempt; canceling a waiter cancels only that wait. If the platform does not answer, the automatic attempt ends after 10 seconds and a manual one after 60 seconds with `AuthCode.Unavailable`, and the game continues without sign-in. An answer that arrives later still signs the player in and updates `State`. Players manage sign-in and account changes in the platform.

## Quick start

1. Open **Project Settings > RiseOn > Auth**, review Issues, and use the vendor setup buttons.
2. After Google setup, choose **Google profile creation** in Project Settings > RiseOn > Auth. The manifest is authoritative: absent or literal `false` uses Google default; literal `true` defers its automatic profile creation prompt. Checking setup, import, and settings activation only read the policy and retain existing explicit suppression. **Use Google profile creation default** removes the override; **Defer Google profile creation** writes `true`. Both explicit choices support Undo/redo and refuse stale or externally changed manifests. Malformed or duplicate metadata blocks validation and must be corrected in the vendor manifest. Neither choice forces interactive sign-in on launch.
3. Include Auth in the boot plan. Consumers declare `Requires(AuthSdk.Boot)` against the shared singleton. SignedIn returns Succeeded; LocalOnly returns Degraded and allows dependents. When sign-in fails, the player continues as a guest by default; **On failure** in the Auth step can ask the player, hold the game or run your own code instead. **Open Bootstrap** at the top of the page opens **Project Settings > RiseOn > Bootstrap**; Auth has no separate schedule asset.
4. Observe state and dispatch service operations only while SignedIn.

```csharp
using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using RiseOn.Auth;
using UnityEngine;

public class AuthManager : IDisposable {
    public AuthManager() {
        AuthSdk.StateChanged += OnStateChanged;
        OnStateChanged(AuthSdk.State);
    }
    public async UniTask SignInAsync(CancellationToken token) {
        var result = await AuthSdk.SignInAsync(token);
        if (!result.IsSuccess) Debug.Log($"{result.Code}: {result.Error.Message}");
    }
    public void Dispose() { AuthSdk.StateChanged -= OnStateChanged; }
    private void OnStateChanged(AuthState state) {
        // Update service availability; local play remains available.
    }
}
```

Service adapters capture `state.Generation` and await `AuthSdk.ValidateSessionAsync(generation)` immediately before an operation. Account changes or lost authentication invalidate old players with StaleSession. Resume reads state without requesting sign-in UI. The guard does not prove cloud availability or detect every bypass within the same account.

Games use `state.Self.Id`, nullable `DisplayName`, and `LoadPhotoAsync()`. A successful photo may be null. Photos contain managed PNG bytes; games own the Texture2D objects they create. Adapters use `AuthPlayer.FromPlatformId` with a real opaque platform ID and current generation. For a GameKit player other than self, provide a managed loader while retaining the owning GKPlayer through the await and releasing it in finally. The Apple binding has no arbitrary player lookup by ID. Do not dispose vendor singletons or derive player IDs from names, ranks, or game IDs.

### The simulated device

In Play mode the Editor plays the player's device: Android or iOS, as the active build target is. **Project Settings > RiseOn > Auth > Editor simulation** holds what a player does on it. The values are yours alone and stay in `UserSettings/RiseOn/AuthSimulation`.

| Field | What it does |
|---|---|
| Signed in | The account in use, or Nobody. A running game notices a change at once, as after a change in the device's settings |
| Accounts | The accounts on the device. Rename, remove or add one; removing the account in use signs it out |
| Next connection | The simulated result of the next connection; native failures remain developer choices |

While nobody is signed in, automatic sign-in at startup shows nothing and fails. A manual `SignInAsync` opens a Play Games or Game Center sign-in sheet. The player chooses an account or cancels; an empty device offers adding an account. An already signed-in device needs no sheet. Successful automatic or manual sign-in shows the brief Play Games or Game Center greeting at the top, without blocking game input. Batch mode keeps the immediate configured result. The Android `SwitchAccountAsync` stand-in shows the captured Profile overview with the simulated player and account menu. Counts unavailable to Auth are shown as dashes. The account selection and iOS Settings pages change the same accounts. The CLI has all of this in `auth.simulation.set`:

```json
{"accounts":["Simulated player","Second player"],"signedIn":"Second player","nextConnection":"Success"}
```

Fields left out stay as they are, an empty `signedIn` signs out, and `{}` reports the current values.

In Play mode, the settings page offers **Reset simulated session**, **Answer waiting sign-in**, **Cancel waiting sign-in**, and **Replay last account event**. CLI inputs use the same `auth.simulation.set` action: `{"operation":"Reset"}`, `{"operation":"Answer","outcome":"Success"}`, `{"operation":"Answer","outcome":"Canceled"}`, or `{"operation":"Replay"}`. Device fields use the default `Set` operation. Reset ends the old session.

Debug's **Show session status** displays status/native errors; **Connect** requests an intentional retry; **Sign out** calls `SignOutAsync`. Debug does not print full identities, photo URLs, or credentials. Resolve ROAU001 through AuthSdk and ROAU002 through AuthPlayer. Native adapter guards may use a local, justified pragma for the relevant diagnostic. The analyzer requires an Auth reference, resolves real symbols/assemblies rather than lookalike names, and leaves unrelated GameKit service APIs alone.

Editor validators in Achievement.Cloud and Leaderboard read `AuthBuild.AllowsNotSetUp` and `AuthBuild.IsGooglePlayGamesNotSetUp` from `RiseOn.Auth.Editor`, keeping one shared decision.

## Errors

| Code | Meaning | What to do |
|---|---|---|
| Success | The call worked | Read `Value` |
| Canceled | The player closed the sign-in dialog | Keep playing locally; offer the button again |
| AuthenticationFailed | The platform refused sign-in | Let the player sign in through the platform, then retry |
| Unavailable | No answer, no browser or a platform failure | Retry later |
| Unsupported | Not an Android or iOS Player or simulation | Hide the service UI |
| Configuration | Vendor setup is missing or wrong | Fix the Issues in Project Settings > RiseOn > Auth |
| InvalidPlayer | The player cannot be resolved | Use a player from the current session |
| StaleSession | The account or session changed | Read `State` and load again |
| NotStarted | Auth Boot did not start | Add Auth to the boot plan and check `BootstrapSdk.Report` |
| PhotoFailed | The photo could not be loaded | Show a placeholder |

## Sign in, sign out, switch account

Show **Switch Account** and **Sign Out** while someone is signed in, and **Sign In** otherwise. The game needs no text of its own for the screens behind them.

```csharp
await AuthSdk.SignInAsync(token);          // Sign In
await AuthSdk.SignOutAsync(token);          // Sign Out
await AuthSdk.SwitchAccountAsync(token);    // Switch Account
```

| | iOS | Android |
|---|---|---|
| `SignInAsync` | Game Center, with Apple's sheet when needed | Play Games, with Google's sheet when needed |
| `SignOutAsync` | The game stops using Game Center at once | The game stops using Play Games at once |
| `SwitchAccountAsync` | The device's dialog with the way, and a button that opens Settings | The device's dialog with the way, and a button that opens Google's Play Games settings over the game |

In the Editor all three work as on the platform of the active build target, with stand-ins of the system's settings.

- **Sign out:** the game stays signed out after a restart, until `SignInAsync` works. That signs in to the same account again. The state is `LocalOnly` with the code `Canceled`. The system itself still has the game signed in; the player ends that where `SwitchAccountAsync` leads.
- **At the start:** **Project Settings > RiseOn > Auth > Sign In New Players** decides for a player who never signed in or out. On, the default, the game signs them in as Apple and Google expect. Off, they start as a guest and nothing appears until `SignInAsync`. After that the player's own last choice counts: signed in at every start, or left alone after a sign-out.
  Turn it off when the first launch must stay free of sign-in, for example before an age screen.
- **No greeting on Android:** Google's SDK signs in and greets the player when it starts, and it starts by itself with the game. The build turns that start off and lets the pack's `AuthStart` [start the SDK](https://developers.google.com/android/reference/com/google/android/gms/games/PlayGamesSdk) instead, which leaves it alone for a player who is not to be signed in. When that player signs in later, the pack starts the SDK first and opens an empty screen for a moment: the SDK learns the game's screen only from screens that open after it, and would otherwise report the first sign-in as canceled. A game that calls the Play Games plugin itself starts it again, so use the RiseOn packs, or check `AuthSdk.State` first.
- **Switch account:** the call completes when the player is back, with `AuthSdk.State` read again. A game they had signed out of signs in. Closing the dialog changes nothing. `Unavailable` means that nothing could open, which leaves Android without a browser.
- **All games on iOS:** the device has one Game Center account, so switching it changes the account of the other games too.
- **Canceling the token** ends only the wait.

How near the button gets:

| Device | Opens |
|---|---|
| iOS before 26 | Settings › Game Center |
| iOS 26 and later | Settings. No link reaches Game Center there, so the dialog names the way |
| Android | The Play Games settings |
| Android without that screen, or without a Google account | Google's instructions as a web page |

Apple and Google do not document these links. When one stops working, iOS opens the game's own page in Settings and Android the instructions. Play Games lists the game under its name in Play Console and the dialog uses the *Product Name*, so keep them the same.

## AI setup and feedback

The Core AI service discovers provider `auth` and typed mutations `auth.google.profile-policy.set` and `auth.simulation.set`. See [the Auth AI contract](Editor/AI/README.md). Collect issues including informational entries, preview an explicit `GoogleDefault` or `Defer` input, preserve the returned plan, then apply through Core with its exact revision. Collect issues again after the terminal result. A valid local plan does not prove remote console registration or device sign-in.

Use Core's returned status and bounded message as operation feedback: `applied` reports an observed change, `noOp` preserves existing bytes, `stalePlan` requires a fresh preview, and `needsInput` requires valid setup. `partialFailure` can carry `changed=true` when a file replacement succeeded before import or Undo failed; inspect locally before retrying. Never substitute a generic success toast or relay raw vendor exceptions, settings XML, app IDs or credentials through AI diagnostics.

## Current integration contract

Keep `com.riseon.auth`, namespace `RiseOn.Auth`, `AuthSdk`, and existing Auth asset GUIDs. Migrate former shared Utility/Utils references to `RiseOn.Core` / `RiseOn.Core.Editor` and Bootstrapper references to `RiseOn.Bootstrap`, matching the exact package prerequisites above. Auth keeps one `AuthSdk.Boot` singleton and uses Bootstrap's existing profile settings; do not create another Auth schedule asset. New callers use `Requires(AuthSdk.Boot)`.

CodeRename belongs to Core. For game-owned generated symbols, preview the semantic rename before regenerating their declaration, review paths, then apply the unchanged plan through Core's existing integration. This package migration does not authorize a bulk replacement in game scripts or a second rename engine. Existing metadata, native account-help files, analyzer tooling and strict profile-policy guards remain part of the package source.

## Manual startup scaffolds

`Templates~/BootStep.cs.txt` and `Templates~/BootStepSettings.cs.txt` are a manual pair for developers adding their own startup step. Auth does not run a template generator or validate these substitutions. Copy both files to your own source folder, replace every placeholder in both files, and save them as `<Name>.cs` and `<Name>Settings.cs`.

- Replace `#SCRIPTNAME#` with one unescaped C# identifier spelling, for example `StartupStep`. Do not include `@`, Unicode escape sequences, whitespace, punctuation, or source text. Unicode identifier letters and combining characters are supported. Keywords and contextual keywords such as `class`, `record`, and `var`, and compiler tokens such as `__arglist`, are usable names: the templates supply `@` at every identifier use. Keep the raw spelling in filenames and string literals; `@` is not part of the type or asset name.
- Do not use `CreateDefaults`, `Declare`, or `ExecuteAsync` as the step name. The step must override these inherited methods, and C# forbids a member with its containing type's name (CS0542). Escaping cannot remove this collision. Choose `CreateDefaultsStep`, `DeclareStep`, or `ExecuteAsyncStep` instead. Other inherited member names, such as `Name`, `Owner`, `WhenReady`, and `ToString`, remain valid; there is no blanket ban on inherited names.
- Replace `#NAMESPACE#` with a nonempty dotted namespace, escaping each identifier component, for example `@Game.@Auth` or `@Game.@class`. A component follows the same lexical rules as the step name, without the three method-name exclusions. Before copying a pair, reserve all four generated type names in the destination namespace: `<Name>`, `<Name>Sdk`, `<Name>Stage`, and `<Name>Settings`. Check every existing or pending source file in the destination compilation, including other manual pairs and unrelated declarations. The four-name sets for all pairs in the same namespace must be disjoint, in either copy order. For example, `StartupStep` conflicts with `StartupStepSdk`, `StartupStepStage`, and `StartupStepSettings`; choose an unrelated name such as `DownloadStep`, or use a distinct namespace for the other pair. Separate folders or filenames do not separate C# namespaces, and `@` escaping does not change type identity. The placeholder represents the whole namespace; the template cannot add `@` separately to its components.

External Bootstrap, Unity, and System types use `global::` qualification, so names such as `BootStep`, `BootStepSettings`, `System`, `Task`, and `Resources` remain usable. The scaffold starts disabled and throws until you implement its work. Implement `ExecuteAsync`, review defaults and stage declarations, create the `<Name>Settings` asset in a Resources folder if you use `Current`, then include `<Name>Sdk.Boot` in your boot plan before enabling the step. This manual pair does not configure Auth or any platform account.

## Components

| Component | Reader and purpose | Details |
|---|---|---|
| AuthSdk and Boot | Game developers connecting through the boot plan | [Boot](Runtime/Boot/README.md) |
| Session | Adapter developers validating generations | [Session](Runtime/Session/README.md) |
| AuthPlayer | Game developers using identities and managed photos | [Players](Runtime/Players/README.md) |
| Settings and simulation | Developers configuring vendor SDKs and Editor scenarios | [Editor](Editor/README.md) |
| ROAU001 / ROAU002 | Maintainers preventing session/player bypasses | [Analyzer](Generator~/README.md) |

## Change log

See [CHANGELOG](CHANGELOG.md) for package changes and migration instructions.

## Boot profiles

Configure enabled/background behavior, predecessors, weights, text, error actions, and slow-step thresholds per profile in **Project Settings > RiseOn > Bootstrap**. Auth declares `CreateDefaults()` and mandatory dependencies; business settings remain in Auth.

Auto starts once from the first scene, using Default for unassigned scenes. To start explicitly, disable Auto and call `BootstrapSdk.Start(BootProfiles.Gameplay)` after generating the profile key on the Bootstrap page. Repeating the same profile returns the same BootRun immediately. Await `BootstrapSdk.WhenReady()` for blocking steps or a step's `WhenReady()` for its result. Waiting before activation or on a disabled step reports an error; another profile is rejected after activation. Snapshot/Report includes background steps.

### Google profile creation diagnostics

The native bridge preserves the provider error domain and raw status code when supplied. NotAuthenticated alone does not identify a missing player profile; do not map it to that cause. Google's manifest policy controls only automatic profile creation prompts, not all sign-in/welcome UI or authentication retries. See [Google platform authentication](https://developer.android.com/games/pgs/android/android-signin).


## License

RiseOn code uses [MIT](LICENSE.md). Distributors retain the vendor SDK licenses, Apache-2.0 notices, and applicable Google/Apple service terms. This package does not contain vendor binaries.
