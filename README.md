# RiseOn Auth

Unity developers use `com.riseon.auth` to connect Google Play Games v2 on Android or Game Center on iOS. Games receive session state and managed players through `RiseOn.Auth` and decide when to use cloud saves, leaderboards, achievements, or friends.

## Contents

- [Requirements](#requirements)
- [Installation](#installation)
- [Before Google Play Games is set up](#before-google-play-games-is-set-up)
- [Overview](#overview)
- [Quick start](#quick-start)
- [Components](#components)
- [Change log](#change-log)
- [Boot profiles](#boot-profiles)
- [License](#license)

## Requirements

| Dependency | Version | Source | Purpose |
|---|---|---|---|
| Unity | 6000.3 | Unity Hub | Editor, Android, iOS; desktop returns Unsupported |
| Odin Inspector | Project license | Asset Store; enable `ODIN_INSPECTOR` | Assembly gates and Editor controls |
| `com.riseon.bootstrapper` | 4.0.0 | RiseOn registry | Boot steps and startup ordering |
| `com.riseon.debug` | 3.1.0 | RiseOn registry | Developer tools and the current Editor build request |
| `com.riseon.utils` | 6.1.0 | RiseOn registry | Editor controls and CodeRename |
| `com.google.play.games` | 2.3.0 | RiseOn registry | Play Games v2 on Android |
| `com.unity.modules.uielements` | 1.0.0 | Unity module | Runtime UI |
| `com.unity.modules.unitywebrequesttexture` | 1.0.0 | Unity module | Photo downloads |
| `com.unity.modules.imageconversion` | 1.0.0 | Unity module | Managed photo bytes |
| `com.unity.modules.androidjni` | 1.0.0 | Unity module | Android bridge |
| `com.apple.unityplugin.gamekit` | 4.1.0 | Install separately on macOS | Authentication and Game Center |
| `com.apple.unityplugin.core` | 3.3.0 | Install separately on macOS | Apple native interop |

Android developers set the minimum SDK to API 24 or later. Once the service is registered, run Google setup with the numeric Play Console app ID and configure the game's signing and testers. iOS developers enable Apple.GameKit and automatic entitlements in Apple Build Settings; console and provisioning still require a real build check.

Windows projects use Auth's default dependencies for Android development and simulation of both platforms. Do not install Apple GameKit/Core in a Windows project: Apple release 27.0 has native hooks that do not support Windows. Existing Windows projects remove direct Apple entries from their manifest and let Unity resolve the lock again. iOS projects on macOS install the Apple dependencies below. Auth keeps vendor source and gates intact and does not suppress vendor exceptions or logs.

## Installation

Add the served package and dependencies through the RiseOn registry:

<!-- riseon:self-install -->
```json
{
  "scopedRegistries": [
    {
      "name": "RiseOn",
      "url": "https://upm.riseongamestudio.com",
      "scopes": ["com.riseon", "com.google.play.games", "com.apple.unityplugin"]
    },
    {
      "name": "OpenUPM",
      "url": "https://package.openupm.com",
      "scopes": ["com.google", "com.cysharp", "com.annulusgames"]
    }
  ],
  "dependencies": {
    "com.riseon.auth": "3.1.1"
  }
}
```
<!-- /riseon:self-install -->

Play Games 2.3.0 comes from [GooglePlayGamesMirror](https://github.com/riseongamestudio/GooglePlayGamesMirror), preserving vendor source, GUIDs, license, and notices. The specific `com.google.play.games` scope keeps EDM4U on OpenUPM; do not redirect all of `com.google` to RiseOn or import another EDM4U DLL.

Maintainers create the Google UPM artifact from `Assets/GooglePlayGames/com.google.play.games` in the 2.3.0 unitypackage, preserving metadata and notices. Build Apple native libraries with the vendor's `python3 build.py -p Core GameKit`; unbuilt C# source is insufficient for iOS. See the [Google source](https://github.com/playgameservices/play-games-plugin-for-unity) and [Apple 27.0 source](https://github.com/apple/unityplugins/tree/27.0).

On macOS, add the following served artifacts or local tarballs with build provenance. The `RiseOn.Auth.GameKit` assembly compiles only when the corresponding SDK is installed and iOS is selected. Its internal factory registers before Boot; getters never authenticate. Missing or wrong SDK versions produce blocking issues with installation instructions. Auth does not install packages or substitute Editor simulation in a Player.

```json
{
  "com.apple.unityplugin.gamekit": "4.1.0",
  "com.apple.unityplugin.core": "3.3.0"
}
```

Developers can use `https://github.com/riseongamestudio/Auth.git` as a Git package URL; dependencies still resolve through the project manifest and registries. Local development uses `"com.riseon.auth": "file:D:/path/to/Auth"`.

## Before Google Play Games is set up

Install Auth before registering Play Games in Play Console. With no app ID in PlayGamesSettings, a missing vendor manifest or an APP_ID entry that is absent, empty, or exactly the vendor's bare `\u003` prefix means **Not set up**. The manifest the Google plugin creates by itself is expected and should stay in Assets. Do not delete it or enter a fake app ID.

Use `DebugBuild.BuildPlayer(options, DebugBuildType.Tester)` or `Marketing` for this stage. Each absent service produces one build warning explaining what is unavailable. A plain Unity build and a `Final` request remain strict. An ID in only one location, mismatching or nonnumeric IDs, unreadable manifests, and missing suppression after setup has started block every build type. There is no persistent bypass toggle. The generated Gradle manifest disables the Play Games init provider for this state so the vendor cannot initialize before Auth; the vendor manifest in Assets stays intact.

At runtime, an unconfigured build exposes `AuthStatus.LocalOnly` with `AuthCode.Configuration` and the message "Google Play Games is not set up in this build". Auth Boot completes as Degraded with its postcondition satisfied. Local achievements retain progress for later synchronization; leaderboard and friends operations return their existing unavailable/authentication errors. Auth logs the missing service once, without a retry loop or per-call warnings. Resume and manual connection requests remain local in that build.

The settings page shows **Not set up** as information with the setup button; partial or invalid setup is an error. After registering the service, run Google's setup tool with the real app ID, apply suppression, and create the dependents' platform mappings. Apple SDK and entitlement checks remain mandatory on iOS; identifier-based dependent services use the same absent/partial/complete distinction.

## Overview

### Account-management help

Call `await AuthSdk.OpenAccountHelpAsync(cancellationToken)` from a user action to open the official Play Games or Game Center account-management instructions. It works before Auth Boot and while signed out. Android prefers a browser-owned Custom Tab (the default compatible browser, then Chrome or another compatible provider) and falls back to an `ACTION_VIEW` system-browser request. iOS presents `SFSafariViewController` modally with its Close control and falls back to `Application.OpenURL` when the overlay is unavailable. No WebView or embedded browser SDK is installed. Android Back and iOS Close return to the game; the system-browser fallback uses normal OS navigation.

```csharp
var help = await AuthSdk.OpenAccountHelpAsync();
if (!help.Succeeded) ShowError(help.Error.Message);
```

`AuthResult<AuthAccountHelpPresentation>` reports `Overlay` or `SystemBrowser`. Completion reports the presentation request, not browser dismissal, page/network success, authentication, or account switching. The iOS `Application.OpenURL` fallback cannot confirm that the browser opened. A busy iOS native presenter returns `Unavailable` instead of replacing another modal. Editor and unsupported Players return `Unsupported` without opening a URL. A canceled token before dispatch prevents UI; canceling after dispatch affects only the waiter and leaves OS browser controls intact. The API does not sign out, show a forced account picker, modify cloud ownership, or merge progress. Auth's existing resume validation reads native identity after returning from account settings; consumers continue to observe `AuthSdk.State` and honor session generations.

Official instructions: [Play Games account profiles](https://support.google.com/googleplay/answer/14754238) and [iPhone game-related settings](https://support.apple.com/guide/iphone/iph3b2f23e83/ios). The native presentations follow [Chrome's low-level Custom Tabs protocol](https://developer.chrome.com/docs/android/custom-tabs/howto-custom-tab-low-level-api) and [Apple's modal Safari presentation](https://developer.apple.com/documentation/safariservices/sfsafariviewcontroller).

Games read `AuthResult<T>.Succeeded`, `Value`, and `Error`. Native errors expose `Code`, `Operation`, `Platform`, `Message`, `VendorDomain`, and `VendorCode`. Developers upgrading from 1.0.0 follow the public-result and asset-path migration in the changelog.

Editor simulation shares one UI Toolkit dock across Auth, Friends, and Leaderboard. Only the selected tab accepts control input. **Bring controls forward** raises the dock to order 32767; each pack's Overlay order applies when its tab is selected again. The dock scrolls in narrow windows. **Hide simulation controls** in Auth/Friends and **Close simulated native UI** in Leaderboard close that pack's controls.

Startup runs through `AuthSdk.Boot` before dependent steps. Calling `ConnectAsync` before Boot returns NotStarted. Desktop/WebGL builds pass the platform validator and return Unsupported; Boot returns NotApplicable with a reason, and each pack reports the unsupported platform once during initialization.

Auth consumes native Play Games automatic sign-in results or authenticates Game Center. Android uses GamesSignInClient directly: Boot calls isAuthenticated; a manual retry calls signIn and rereads native authentication/current player. Auth does not restore SignedIn or self photos from the Unity PGS user's cache. Service adapters still guard their operations and must not treat cached vendor C# state as current identity. Sign-in UI belongs to the platform. LocalOnly keeps local play available; incomplete configuration and linkage errors remain Failed.

`AuthSdk.State` is a read-only snapshot. `ObserveState` immediately delivers the current snapshot and each subsequent version once on Unity's main thread. Dispose subscriptions with their owner. Getters never initialize the SDK.

A game settings button can call `ConnectAsync`. Concurrent callers share one attempt; canceling a waiter cancels only that wait. If the SDK never calls back, the attempt stays pending. Auth does not turn a timeout into success or create a retry timer. Players manage sign-in and account changes in the platform.

## Quick start

1. Open **Project Settings > RiseOn > Auth**, review Issues, and use the vendor setup buttons.
2. After Google setup, choose **Apply suppression**. This edits only the suppression metadata in Google's manifest. It defers profile creation; automatic sign-in, welcome UI, and Play Games history remain possible. Import, settings activation, and validation read configuration.
3. Include Auth in the boot plan. Consumers declare `Requires(AuthSdk.Boot)` against the shared singleton. SignedIn returns Succeeded; LocalOnly returns Degraded and allows dependents. **Open boot plan** opens Bootstrapper; Auth has no separate schedule asset.
4. Observe state and dispatch service operations only while SignedIn.

```csharp
using System;
using RiseOn.Auth;

public class AuthManager : IDisposable {
    private readonly IDisposable subscription;
    public AuthManager() {
        subscription = AuthSdk.ObserveState(state => {
            // Update service availability; local play remains available.
        });
    }
    public void Dispose() { subscription.Dispose(); }
}
```

Service adapters capture `state.Generation` and await `AuthSdk.ValidateSessionAsync(generation)` immediately before an operation. Account changes or lost authentication invalidate old players with StaleSession. Resume reads state without requesting sign-in UI. The guard does not prove cloud availability or detect every bypass within the same account.

Games use `state.Self.Id`, nullable `DisplayName`, and `LoadPhotoAsync()`. A successful photo may be null. Photos contain managed PNG bytes; games own the Texture2D objects they create. Adapters use `AuthPlayer.FromPlatformId` with a real opaque platform ID and current generation. For a GameKit player other than self, provide a managed loader while retaining the owning GKPlayer through the await and releasing it in finally. The Apple binding has no arbitrary player lookup by ID. Do not dispose vendor singletons or derive player IDs from names, ranks, or game IDs.

In **Editor simulation**, choose Android/iOS and a scenario, then enter Play Mode. Fixtures stay in `Library/RiseOn/AuthSimulation`. The labeled UIDocument uses the Editor theme and order 30000-32767 without an EventSystem. Controls complete pending callbacks, switch/lose accounts, and emit duplicate events. Reset is Editor-only and ends the old session.

Debug's **Show session status** displays status/native errors; **Connect** requests an intentional retry. Debug does not print full identities, photo URLs, or credentials. Resolve ROAU001 through AuthSdk and ROAU002 through AuthPlayer. Native adapter guards may use a local, justified pragma for the relevant diagnostic. The analyzer requires an Auth reference, resolves real symbols/assemblies rather than lookalike names, and leaves unrelated GameKit service APIs alone.

Editor validators in Achievement.Cloud and Leaderboard read `AuthBuild.AllowsNotSetUp` and `AuthBuild.IsGooglePlayGamesNotSetUp` from `RiseOn.Auth.Editor`, keeping one shared decision.

## Components

| Component | Reader and purpose | Details |
|---|---|---|
| AuthSdk and Boot | Game developers connecting through the boot plan | [Boot](Runtime/Boot/README.md) |
| Session | Adapter developers validating generations | [Session](Runtime/Session/README.md) |
| AuthPlayer | Game developers using identities and managed photos | [Players](Runtime/Players/README.md) |
| Settings and simulation | Developers configuring vendor SDKs and Editor scenarios | [Editor](Editor/README.md) |
| ROAU001 / ROAU002 | Maintainers preventing session/player bypasses | [Analyzer](https://github.com/riseongamestudio/Auth/blob/v3.1.0/Generator~/README.md) |

## Change log

See [CHANGELOG](CHANGELOG.md) for package changes and migration instructions.

## Boot profiles

Configure enabled/background behavior, predecessors, weights, text, error actions, and slow-step thresholds per profile in **Project Settings > RiseOn > Bootstrapper**. Auth declares `CreateDefaults()` and mandatory dependencies; business settings remain in Auth.

Auto starts once from the first scene, using Default for unassigned scenes. To start explicitly, disable Auto and call `BootSdk.Start(BootProfiles.Gameplay)` after generating the profile key on the Bootstrapper page. Repeating the same profile returns the same BootRun immediately. Await `BootSdk.Completed` for blocking steps or a step's `WhenReady()` for its result. Waiting before activation or on a disabled step reports an error; another profile is rejected after activation. Snapshot/Report includes background steps.

## License

RiseOn code uses [MIT](LICENSE.md). Distributors retain the vendor SDK licenses, Apache-2.0 notices, and applicable Google/Apple service terms. This package does not contain vendor binaries.
