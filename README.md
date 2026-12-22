# RiseOn Auth

Unity developers use `com.riseon.auth` to connect Google Play Games v2 on Android or Game Center on iOS. Games receive session state and managed players through `RiseOn.Auth` and decide when to use cloud saves, leaderboards, achievements, or friends.

## Contents

- [Requirements](#requirements)
- [Installation](#installation)
- [Before Google Play Games is set up](#before-google-play-games-is-set-up)
- [Overview](#overview)
- [Quick start](#quick-start)
- [Account management help](#account-management-help)
- [AI setup and feedback](#ai-setup-and-feedback)
- [Current integration contract](#current-integration-contract)
- [Manual startup scaffolds](#manual-startup-scaffolds)
- [Components](#components)
- [Change log](#change-log)
- [Boot profiles](#boot-profiles)
- [License](#license)

## Requirements

| Dependency | Version | Source | Purpose |
|---|---|---|---|
| Unity | 6000.7.0f1 | Unity Hub | Editor, Android, iOS; desktop returns Unsupported |
| Odin Inspector | Project license | Asset Store; enable `ODIN_INSPECTOR_4_1` | Assembly gates and Editor controls |
| `com.riseon.bootstrap` | 6.0.11 | RiseOn registry | Boot steps and startup ordering |
| `com.riseon.debug` | 5.0.8 | RiseOn registry | Developer tools and the current Editor build request |
| `com.riseon.core` | 8.0.19 | RiseOn registry | Editor controls and CodeRename |
| `com.google.play.games` | 2.3.0 | OpenUPM | Play Games v2 on Android |
| `com.unity.modules.uielements` | 1.0.0 | Unity module | Runtime UI |
| `com.unity.modules.unitywebrequesttexture` | 1.0.0 | Unity module | Photo downloads |
| `com.unity.modules.imageconversion` | 1.0.0 | Unity module | Managed photo bytes |
| `com.unity.modules.androidjni` | 1.0.0 | Unity module | Android bridge |
| `com.apple.unityplugin.gamekit` | 4.1.0 | RiseOn Apple registry, opt-in on macOS for iOS | Authentication and Game Center |
| `com.apple.unityplugin.core` | 3.3.0 | Transitive dependency of GameKit 4.1.0 | Apple native interop |

Android developers set the minimum SDK to API 24 or later. Once the service is registered, run Google setup with the numeric Play Console app ID and configure the game's signing and testers. iOS developers enable Apple.GameKit and automatic entitlements in Apple Build Settings; console and provisioning still require a real build check.

Windows projects use Auth's default dependencies for Android development and simulation of both platforms. Do not install Apple GameKit/Core in a Windows project: Apple release 27.0 has native hooks that do not support Windows. Existing Windows projects remove direct Apple entries from their manifest and let Unity resolve the lock again. iOS projects on macOS install the Apple dependencies below. Auth keeps vendor source and gates intact and does not suppress vendor exceptions or logs.

## Installation

The source below targets 5.0.11. Confirm that this version and its exact prerequisites are served before changing a consumer manifest; a local Sandbox package is not a published release. Once served, add the package through the RiseOn registry:

<!-- riseon:self-install -->
```json
{
  "scopedRegistries": [
    {
      "name": "RiseOn",
      "url": "https://upm.riseongamestudio.com",
      "scopes": ["com.riseon"]
    },
    {
      "name": "OpenUPM",
      "url": "https://package.openupm.com",
      "scopes": ["com.google.play.games", "com.google.external-dependency-manager", "com.cysharp", "com.annulusgames"]
    }
  ],
  "dependencies": {
    "com.riseon.auth": "5.0.11"
  }
}
```
<!-- /riseon:self-install -->

Play Games 2.3.0 is available directly from [OpenUPM](https://openupm.com/packages/com.google.play.games/). Its declared EDM4U dependency remains on OpenUPM. An existing `com.google` scope on OpenUPM covers both packages. Keep the more specific `com.google.firebase` scope on RiseOn if your project uses Firebase. Remove any `com.google.play.games` scope from RiseOn when migrating. Do not import a second Play Games or EDM4U copy. Google setup continues to use the [official vendor plugin](https://github.com/playgameservices/play-games-plugin-for-unity).

For iOS development on macOS only, opt in to the hosted Apple packages. Add `com.apple.unityplugin` to the existing RiseOn registry scopes and GameKit to `dependencies`. The example shows the combined RiseOn entry. Preserve the project's other registries and dependencies:

```json
{
  "scopedRegistries": [
    { "name": "RiseOn", "url": "https://upm.riseongamestudio.com", "scopes": ["com.riseon", "com.apple.unityplugin"] }
  ],
  "dependencies": {
    "com.apple.unityplugin.gamekit": "4.1.0"
  }
}
```

GameKit 4.1.0 resolves Core 3.3.0 transitively; Core declares no package dependencies. These ARM64 builds target iOS 15 or later, including the simulator, and macOS 12 or later on Apple silicon. They retain Apple's metadata and licenses. A local Apple source checkout or manual tarball build is not required for this installation route. Keep Apple Build Settings, Game Center entitlements, provisioning and native iOS validation as separate requirements. Do not add Apple packages to Windows projects: Android development and both Editor simulations remain available without them.

The `RiseOn.Auth.GameKit` assembly compiles only when the corresponding SDK is installed and iOS is selected. Its internal factory registers before Boot; getters never authenticate. Missing or wrong SDK versions produce blocking issues with installation instructions. Auth does not install packages or substitute Editor simulation in a Player. Install the hosted version pair only after its registry metadata and native artifact hashes have been verified. Registry resolution does not replace native iOS build and device validation.

Developers can use `https://github.com/riseongamestudio/Auth.git` as a Git package URL; dependencies still resolve through the project manifest and registries. Local development uses `"com.riseon.auth": "5.0.11"`.

## Before Google Play Games is set up

Install Auth before registering Play Games in Play Console. With no app ID in PlayGamesSettings, a missing vendor manifest or an APP_ID entry that is absent, empty, or exactly the vendor's bare `\u003` prefix means **Not set up**. The manifest the Google plugin creates by itself is expected and should stay in Assets. Do not delete it or enter a fake app ID.

Use `DebugBuild.BuildPlayer(options, DebugBuildType.Tester)` or `Marketing` for this stage. Each absent service produces one build warning explaining what is unavailable. A plain Unity build and a `Final` request remain strict. An ID in only one location, mismatching or nonnumeric IDs, an APP_ID `android:resource` attribute (including a competing value/resource pair), unreadable manifests, and malformed or duplicated profile-creation metadata block every build type. The vendor's literal value and a resolved `android:value="@string/..."` remain supported. There is no persistent bypass toggle. The generated Gradle manifest disables the Play Games init provider for this state so the vendor cannot initialize before Auth; the vendor manifest in Assets stays intact.

At runtime, an unconfigured build exposes `AuthStatus.LocalOnly` with `AuthCode.Configuration` and the message "Google Play Games is not set up in this build". Auth Boot completes as Degraded with its postcondition satisfied. Local achievements retain progress for later synchronization; leaderboard and friends operations return their existing unavailable/authentication errors. Auth logs the missing service once, without a retry loop or per-call warnings. Resume and manual connection requests remain local in that build.

The settings page shows **Not set up** as information with the setup button; partial or invalid setup is an error. After registering the service, run Google's setup tool with the real app ID, choose a profile creation policy, and create the dependents' platform mappings. Apple SDK and entitlement checks remain mandatory on iOS; identifier-based dependent services use the same absent/partial/complete distinction.

## Overview

Every call returns a `RiseOn.Core.Result<T, AuthCode>`: check `IsSuccess`, then read `Value`, or `Code` and `Error` (`Operation`, `Message`, `VendorDomain`, `VendorCode`, `Exception`) on failure. Reading `Value` of a failed result throws. Awaitable calls return `UniTask`; canceling the token throws `OperationCanceledException`, while a player closing a platform dialog returns `AuthCode.Canceled`.

Editor simulation shares one UI Toolkit dock across Auth, Friend, and Leaderboard. Only the selected tab accepts control input. **Bring controls forward** raises the dock to order 32767; each pack's Overlay order applies when its tab is selected again. The dock scrolls in narrow windows. **Hide simulation controls** in Auth/Friend and **Close simulated native UI** in Leaderboard close that pack's controls.

Startup runs through `AuthSdk.Boot` before dependent steps. A `ConnectAsync` or `ValidateSessionAsync` call made earlier waits for Boot and then runs; if Boot fails or the platform is unsupported it returns that code. Desktop/WebGL builds pass the platform validator and return Unsupported; Boot returns NotApplicable with a reason, and each pack reports the unsupported platform once during initialization.

Auth consumes native Play Games automatic sign-in results or authenticates Game Center. Android uses GamesSignInClient directly: Boot calls isAuthenticated; a manual retry calls signIn and rereads native authentication/current player. Auth does not restore SignedIn or self photos from the Unity PGS user's cache. Service adapters still guard their operations and must not treat cached vendor C# state as current identity. Sign-in UI belongs to the platform. LocalOnly keeps local play available; incomplete configuration and linkage errors remain Failed.

`AuthSdk.State` is a read-only snapshot that can be read at any time, and `AuthSdk.IsReady` is true once the platform has answered. The static `AuthSdk.StateChanged` event raises each later version on Unity's main thread. Nothing is replayed, so read `State` after subscribing. A session shutdown raises a fresh NotStarted snapshot and keeps subscribers for a later Boot, including Editor simulation reset. Unsubscribe with the owner of the handler. Getters never initialize the SDK.

A game settings button can call `ConnectAsync`. Concurrent callers share one attempt; canceling a waiter cancels only that wait. If the platform does not answer, the automatic attempt ends after 10 seconds and a manual one after 60 seconds with `AuthCode.Unavailable`, and the game continues without sign-in. An answer that arrives later still signs the player in and updates `State`. Players manage sign-in and account changes in the platform.

## Quick start

1. Open **Project Settings > RiseOn > Auth**, review Issues, and use the vendor setup buttons.
2. After Google setup, choose **Google profile creation** in Project Settings > RiseOn > Auth. The manifest is authoritative: absent or literal `false` uses Google default; literal `true` defers its automatic profile creation prompt. Checking setup, import, and settings activation only read the policy and retain existing explicit suppression. **Use Google profile creation default** removes the override; **Defer Google profile creation** writes `true`. Both explicit choices support Undo/redo and refuse stale or externally changed manifests. Malformed or duplicate metadata blocks validation and must be corrected in the vendor manifest. Neither choice forces interactive sign-in on launch.
3. Include Auth in the boot plan. Consumers declare `Requires(AuthSdk.Boot)` against the shared singleton. SignedIn returns Succeeded; LocalOnly returns Degraded and allows dependents. **Open Bootstrap** at the top of the page opens **Project Settings > RiseOn > Bootstrap**; Auth has no separate schedule asset.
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
        var result = await AuthSdk.ConnectAsync(token);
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

In **Editor simulation**, choose Android/iOS and a scenario, then enter Play Mode. Fixtures stay in `Library/RiseOn/AuthSimulation`. The labeled UIDocument uses the Editor theme and order 30000-32767 without an EventSystem. Controls complete pending callbacks, switch/lose accounts, and emit duplicate events. Reset is Editor-only and ends the old session.

Debug's **Show session status** displays status/native errors; **Connect** requests an intentional retry. Debug does not print full identities, photo URLs, or credentials. Resolve ROAU001 through AuthSdk and ROAU002 through AuthPlayer. Native adapter guards may use a local, justified pragma for the relevant diagnostic. The analyzer requires an Auth reference, resolves real symbols/assemblies rather than lookalike names, and leaves unrelated GameKit service APIs alone.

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

## Account management help

Call `await AuthSdk.OpenAccountHelpAsync(token)` from an explicit game settings action. It works before Auth Boot or sign-in and returns `Result<AuthAccountHelpPresentation, AuthCode>`. Android opens Google's official per-game Play Games account instructions using a browser-owned Custom Tab; iOS presents Apple's official Game Center instructions using `SFSafariViewController`. A supported system-browser fallback returns `SystemBrowser`; an accepted overlay returns `Overlay`. The page and account selection remain under platform control.

Completion acknowledges overlay dispatch or a successful native system-browser open, without waiting for dismissal or proving an account change. Cancellation before dispatch opens nothing; cancellation afterwards ends only that caller's wait. Both throw `OperationCanceledException`. An existing iOS presentation reports Unavailable. Editor and unsupported platforms return Unsupported. The Android library includes its browser queries and the iOS postprocessor weak-links SafariServices; preserve their native files and importer metadata on upgrade.

The iOS system-browser fallback reports `SystemBrowser` only after UIKit confirms the URL opened. A rejected open or missing native plugin returns Unavailable. Browser acceptance does not prove that the page loaded. An inactive iOS app returns Unavailable without presenting over a background game.

Show the returned error as feedback if dispatch fails. On return, keep following `AuthSdk.StateChanged` and validate the actual native session before dependent service operations. A Play Games gamer name is not a Google account email. This API does not choose a principal, sign out, transfer cloud ownership or migrate progress.

## AI setup and feedback

The Core AI service discovers provider `auth` and typed mutation `auth.google.profile-policy.set`. See [the Auth AI contract](Editor/AI/README.md). Collect issues including informational entries, preview an explicit `GoogleDefault` or `Defer` input, preserve the returned plan, then apply through Core with its exact revision. Collect issues again after the terminal result. A valid local plan does not prove remote console registration or device sign-in.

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

Local package folder: `Packages/com.riseon.auth` or a local package checkout containing this package folder.

Dependency installation sources: com.riseon.bootstrap, com.riseon.debug, com.riseon.core, com.google.play.games and Unity module dependencies are declared in package.json and resolved from their configured registries or OpenUPM.

Git: https://github.com/riseongamestudio/Auth.git
Local: file:../Auth

Git: https://github.com/riseongamestudio/Auth.git
Local: file:../Auth
