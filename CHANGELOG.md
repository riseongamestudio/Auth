# Changelog

Package developers follow [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and Semantic Versioning.

## [Unreleased]

## [3.1.1] - 2026-12-15

### Added

- `AuthSdk.OpenAccountHelpAsync` opens official platform account-management instructions without requiring Auth Boot or sign-in. Android prefers browser-owned Custom Tabs and falls back to the system URL handler; iOS presents `SFSafariViewController` and falls back to `Application.OpenURL`.
- The result distinguishes the accepted presentation (`Overlay` or `SystemBrowser`) from authentication or account changes. Cancellation, native presenter conflicts, and unsupported platforms have explicit results. The API never signs out, selects an account, or changes cloud ownership.
- Android bridge and managed cancellation/fallback checks cover provider selection, activity lifecycle, and single completion. Documentation records that Back/Close returns to the game and that post-return identity refresh remains the existing Auth resume path.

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
- Integrations require served `com.riseon.utils` 5.1.3 or later and `com.riseon.bootstrapper` 3.0.1, as listed in the README.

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
