# Changelog

## [12.0.0] - 2026-12-31

- Keep the captured Android account and greeting typography consistent in light and dark themes and hide idle account-list scroll bars.

- Editor: redraw the Android Profile overview from the device capture, with the simulated player and account menu. Account decisions remain unchanged.

- Manual sign-in on a signed-out simulated device waits for the player to choose an account, add one, or cancel in a Play Games or Game Center stand-in. Automatic sign-in never asks for an account, and batch mode keeps immediate results. Successful automatic and manual sign-in show the platform greeting at the top, based on device captures.
- Developer controls now live on the Auth settings page and in Debug. Settings and `auth.simulation.set` can answer a waiting sign-in, replay the last account event, and reset the session.
- **Breaking:** the internal shared simulation panel, its theme, the Editor lifecycle hooks, and the former layer simulation input have been removed. Update Friend and Leaderboard together with Auth; custom editor consumers must use Platform stand-ins for player screens or their own settings page for developer controls. No runtime game API changes are required.

## [11.0.2] - 2026-12-28

- Editor only: the simulated device and account moved from `Library` to `UserSettings/RiseOn`, so deleting `Library` no longer loses it. It starts over once.

## [11.0.1] - 2026-12-25

- Android: signing in later in the game works when Play Games did not start with it. The screen this needs was missing from builds.

## [11.0.0] - 2026-12-25

- **Breaking:** `AuthSdk.ConnectAsync` is now `AuthSdk.SignInAsync`, the counterpart of `SignOutAsync`.
- **Breaking:** on Android, `AuthSdk.SignOutAsync` signs out of the game at once and without a dialog, as on iOS. The game leaves Play Games alone, also after a restart, until `SignInAsync`: no sign-in and no greeting.
- New `AuthSdk.SwitchAccountAsync`: the device's dialog shows the way in the player's language and opens the settings of Game Center or Play Games. It completes with the account the player came back with.
- New setting **Sign In New Players**, on by default. Off, a new player starts as a guest and the game leaves Game Center and Play Games alone until they sign in. From then on their own choice counts.
- Android builds start Play Games through the pack's `AuthStart` instead of Google's `PlayGamesInitProvider`.
- The Editor has stand-ins of both settings.

## [10.0.0] - 2026-12-25

- **Breaking:** `AuthSdk.ManageAccountAsync` is now `AuthSdk.SignOutAsync`, for the game's Sign Out button. It returns the state after the sign-out.
- iOS signs out of the game at once, without leaving it, and stays signed out after a restart until `ConnectAsync`. The undocumented links to Settings are gone.
- Android first shows the way to the sign-out in the device's dialog, in the player's language, and then opens Google's Play Games settings.
- The Editor's stand-in of the Play Games settings follows Google's screens: Sign in account, Change, Sign out, Save.

## [9.2.0] - 2026-12-24

- On iOS, `AuthSdk.ManageAccountAsync` opens Settings at once: on the Game Center page before iOS 26, on the front page from iOS 26 on. The link of 9.1.0 ended in the list of apps there. The panel of 9.1.0 is gone: it asked for one more tap and showed what those settings show too.
- With the iOS build target, the Editor shows a stand-in of those settings.

## [9.1.0] - 2026-12-24

- On iOS, `AuthSdk.ManageAccountAsync` opens a panel over the game, the same on every iOS version: the player's name and photo, a button to their Game Center profile, and a button to the device's Settings > Game Center for the nickname, avatar, privacy and signing out. That button uses a link Apple does not document; see the README. It replaces the profile alone on older iOS, and Apple's web page on iOS 26 and for a player who is signed out.
- With the iOS build target, the Editor shows stand-ins of the panel and of both screens behind it.

## [9.0.1] - 2026-12-24

- Fixed: from iOS 26, `AuthSdk.ManageAccountAsync` opened a Game Center profile without Sign Out, so the player could not change the account from there. It now opens Apple's instructions. Older iOS still opens the profile, whose menu leads to Sign Out.
- With the iOS build target, the Editor opens the same instructions. Change the account of the simulated device on the settings page.

## [9.0.0] - 2026-12-24

- **Breaking:** `AuthSdk.OpenAccountHelpAsync` is now `AuthSdk.ManageAccountAsync`.
- On Android it opens Google's own Play Games settings over the game, where the player changes the account. It opened Google's instructions before, which now show only on a device without that screen or without a Google account.
- On iOS it opens the player's Game Center profile over the game, whose menu leads to the device's Game Center settings, with Sign Out in them. Apple's instructions now show only to a player who is signed out.
- In the Editor, stand-ins of both screens show the accounts of the simulated device.
- The settings page manages the simulated device's accounts: add, rename, remove, sign in and sign out. A running game notices at once. The CLI action is `auth.simulation.set`.
- **Breaking:** the simulated device is Android or iOS as the active build target is; its own Platform choice is gone.

## [8.0.0] - 2026-12-24

- **Breaking:** `AuthSdk.OpenAccountHelpAsync` returns `Result<AuthCode>` and completes when the player is back in the game. `AuthAccountHelpPresentation` is gone.
- The help page also opens in the Editor. It returned `Unsupported` before.

## [7.0.1] - 2026-12-23

- Fixed: on iOS, `AuthSdk.OpenAccountHelpAsync` failed while another native popup was open. The help page now opens on top of it.

## [7.0.0] - 2026-12-23

- **Breaking:** needs RiseOn.Bootstrap 9. What happens when the step fails is now chosen in the step's own settings on the Bootstrap page. By default the player continues as a guest, and the outcome is Degraded.

## [6.0.2] - 2026-12-23

- Fixed: on iOS, a player whom Game Center gives only a temporary ID was reported as signed in. The ID changes at every launch, so cloud saves and scores stored under it were lost. This happens while the app is not registered in App Store Connect; `AuthSdk.State` now carries that error instead.

## [6.0.1] - 2026-12-23

- Fixed: an iOS game that followed the README could not link in Xcode. `com.apple.unityplugin.core` must be listed in the project's `dependencies`; the README says so and the build check reports it.
- A failed sign-in at startup now offers Continue as well as Retry, so the game can let the player in without an account. Choose the buttons under the Auth step on the Bootstrap page; a profile saved before this version keeps only Retry until you add Continue.
- Fixed: the package compiles in a project that does not have Newtonsoft Json; it is now a declared dependency.

## [6.0.0] - 2026-12-23

- **Breaking:** needs RiseOn.Bootstrap 7, whose boot steps return `UniTask`.
- **Breaking:** `AuthResult<T>` and `AuthError` -> `RiseOn.Core.Result<T, AuthCode>` and `ResultError` (`Succeeded` -> `IsSuccess`, `Error.Code` -> `Code`, `Error.Platform` removed); `AuthCode.None` -> `AuthCode.Success`; `AuthState.Error` is a `ResultError` next to `AuthState.Code`.
- **Breaking:** awaitable calls return `UniTask`, and canceling the token throws `OperationCanceledException` instead of returning `Canceled`.
- **Breaking:** `AuthSdk.ObserveState(callback)` -> the `AuthSdk.StateChanged` event; read `AuthSdk.State` after subscribing.
- `AuthSdk.IsReady` is new, and calls made before Boot wait for it instead of returning `NotStarted`.
- Sign-in, account reads and photos no longer wait forever when the platform gives no answer. The automatic sign-in ends after 10 seconds and a manual one after 60, both with `AuthCode.Unavailable`; an answer that comes later still signs the player in.
- A manual sign-in requested while the automatic one runs shows the sign-in sheet if the automatic one fails.
- No App Open ad follows the sign-in sheet or the account help page.
- The link to Bootstrap is the shared one, in the same place on every settings page.

## [5.0.11] - 2026-12-19

- Pin the Unity 6.7 registry closure to Core 8.0.19, Bootstrap 6.0.11 and Debug 5.0.8.
- Keep Odin Inspector 4.1 as the only supported analyzer/build symbol and document the served dependency versions.

## [5.0.10] - 2026-12-18

- Require Odin Inspector 4.1 and the corrected Unity 6.7 dependency closure.

## [5.0.7] - 2026-12-18

- Publish with the corrected UPM release workflow pin.

## [5.0.6] - 2026-12-18

- Pin the UPM release tooling used for the served package artifact.

## [5.0.5] - 2026-12-18

- Publish the Odin Inspector 4 and Unity 6.7 dependency closure.


## [5.0.3] - 2026-12-18

- Publish against Debug 5.0.5 while retaining the Unity 6.7 dependency closure.

## [5.0.2] - 2026-12-18

- Publish the clean Unity 6.7 dependency closure.



Package developers follow [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and Semantic Versioning.

## [5.0.1] - 2026-12-17

- Update the Unity 6.7 dependency closure.

## [5.0.0] - 2026-12-17

- **Breaking:** Unity 6000.7.0f1 is now the minimum supported Editor version.

- **Breaking:** Auth now requires Core 8.0.0, Bootstrap 6.0.0 and Debug 5.0.0. The package has no compatibility aliases for the previous graph.

### Changed

- The Auth settings page places Bootstrap navigation before platform setup. Open Bootstrap opens the shared profile settings and ends the current GUI event.

## [4.0.0] - 2026-12-17

### Added

- Explicit Google profile creation policy: GoogleDefault removes the override and Defer writes true. Passive reads retain the manifest; malformed or duplicate metadata is rejected. UI callbacks and file replacement reject stale snapshots and preserve unrelated XML with Undo support.
- Account-management help through `AuthSdk.OpenAccountHelpAsync`, with Android Custom Tabs, iOS Safari overlay, supported browser fallback and retained native importer metadata. Dispatch results do not imply account selection or sign-in.
- Core AI provider `auth` and strict typed `auth.google.profile-policy.set` preview/apply action, with revision and manifest fingerprint guards, redacted diagnostics, readback and explicit partial-failure feedback.

### Changed

- Migration for `com.riseon.auth@4.0.0`: the package ID remains `com.riseon.auth`. Use namespace `RiseOn.Auth` and `AuthSdk`. Update assembly references and singular RiseOn settings/resource paths together. No compatibility aliases are provided. The migrated source requires Core 7.0.0, Bootstrap 5.0.0 and Debug 4.0.0; shared semantic CodeRename remains owned by Core.

### Fixed

- An APP_ID resource attribute is rejected as partial or competing configuration for every build request. It can no longer masquerade as an absent service or pass validation through a separate matching value. Vendor literal placeholders and resolved string values retain their existing behavior.
- Account-help documentation distinguishes launch-request dispatch from browser acceptance or page loading, including the iOS system-browser fallback.
- Live Auth state subscriptions receive shutdown invalidation and follow a later session restart. Startup and attachment handle reentrant reset or disposal without retaining an obsolete listener.


## [3.1.0] - 2026-12-12

### Added

- Tester and Marketing requests can build before Google Play Games is registered, including the untouched vendor manifest template. Final and ordinary Unity builds remain strict; partial, invalid, or unreadable setup still blocks every request.
- The settings page distinguishes informational Not set up from incomplete configuration. Dependents share Auth's Editor setup decision and Debug's current build request.
- The generated Gradle manifest disables the vendor init provider only for a not-set-up non-Final request, preserving the vendor manifest in Assets. A real Gradle build accepts the vendor default escape; no app ID is invented.
- An unconfigured build reports LocalOnly with a Configuration error, completes Boot as Degraded, and avoids Play Games calls across connection, refresh, and resume.
- Reader-facing documentation is translated to English with the historical release facts preserved.

## [3.0.1] - 2026-12-09

- The shared Utils theme control covers all simulation child controls, including overflow scrollbars.

## [3.0.0] - 2026-12-08

### Changed

- Configure boot schedules through Bootstrapper 4.0.0 profiles. The pack declares defaults through CreateDefaults() and retains its own business settings.
- Waiting before activation or while the profile disables the step produces a clear error. RiseOn dependencies match the versions verified in the local sandbox.

## [2.0.1] - 2026-12-07

### Changed

- Narrow settings pages ellipsize asset names while preserving full tooltips, click-to-ping, and double-click-to-open.
- Integrations require served `com.riseon.core` 5.1.3 or later and `com.riseon.bootstrapper` 3.0.1, as listed in the README.

## [2.0.0] - 2026-12-06

Upgrade from 1.0.0 using the public-result renames below.

### Changed

- AuthActions supplies action names for buttons, dialogs, Undo, and instructions. Contract checks cover source and documentation across the pack.
- Contract checks cover current documentation, including every changelog's Unreleased section. Released entries retain their historical action names. Mutation and LF/CRLF boundary fixtures verify that scope.
- Bring controls forward keeps the dock at order 32767 while switching tabs, opening controls, or closing the selected tab; the raised state ends only when the dock closes.
- IL2CPP/iOS preserves GameKit adapter registration when a scene calls only AuthSdk; native startup runs through Boot.
- Rename `Result<T>` to `AuthResult<T>`. Read Succeeded, Value, Error, VendorDomain, and VendorCode; the three social namespaces can be imported together without aliases.
- Simulation uses tabs in a shared dock, scrolling controls, Bring controls forward, and per-pack Overlay order.
- Startup uses BootStep; APIs called before startup return explicit errors. Desktop/WebGL returns Unsupported, Boot returns NotApplicable, and no native SDK is called.
- Dependencies are Bootstrapper 3.0.0, Debug 3.0.0, and Utils 5.1.1.
- ROAU001 covers sessions and ROAU002 covers managed players, allowing separate pragmas/severities. ConnectAsync retries only after AuthSdk.Boot.
- Move `Assets/Resources/RiseOnAuthSettings.asset` to `Assets/RiseOn/Auth/Resources/RiseOnAuthSettings.asset` in the Project window, preserving its .meta. Tools never move assets automatically.

## [1.0.0] - 2026-12-05

### Released

- Exact registry dependencies are Bootstrapper 1.0.0, Debug 1.0.0, and Utils 4.1.0. Play Games 2.3.0 uses the mirror verified against the vendor source.
- The analyzer uses pinned .NET SDK 9.0.321; CI compares committed DLLs against source builds.

### Added

- AuthSdk.Boot/State/ObserveState/ConnectAsync connects PGS v2/Game Center, retains LocalOnly, and delivers sticky state snapshots on the main thread.
- ValidateSessionAsync and generations guard native identity before service operations. AuthPlayer supplies managed PNG photos.
- Project Settings > RiseOn > Auth provides explicit suppression, target validation, and labeled Editor fixtures.
- Debug Status/Connect and semantic ROAU001 diagnostics discourage bypassing wrapped authentication/player APIs.
- Session, lifecycle, manifest, and analyzer tests cover late callbacks, waiter cancellation, account switches, null photos, and analyzer scope.

### Fixed

- Android retries after authentication loss use current native identity. A stale PGS cache cannot restore SignedIn. Photos are requested by native player ID and preserve native errors.
- Installing Auth on Windows does not pull Apple SDKs or run Apple-only Play hooks. Android/iOS simulation shares the same session and UIDocument.
- Internal fields use lowerCamelCase and static local helpers receive explicit context.

### Installation changes

- iOS developers install GameKit 4.1.0 and Core 3.3.0 on macOS. The separate GameKit assembly depends on SDK presence, and iOS builds fail for missing/wrong versions. Existing Windows projects remove direct Apple entries. The public API remains unchanged within the initial 1.0.0 release.
