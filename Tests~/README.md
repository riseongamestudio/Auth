# Adapter checks for maintainers

Account help checks compile the managed coordinator and both conditional native C# routes against modeled Unity interfaces. From a directory using an installed .NET 8+ SDK, run `dotnet run --project <Auth>/Tests~/AccountHelp/AccountHelpChecks.csproj -c Release`, then repeat with `-p:TestPlatform=UNITY_ANDROID` and `-p:TestPlatform=UNITY_IOS`. The iOS modeled run exercises the missing-plugin system-URL fallback; it does not build Objective-C++.

Run `python -I Tests~/AccountHelpBridge/run.py '<Unity AndroidPlayer/OpenJDK>' '<private output directory>'` for Android provider selection, late Activity closure, restricted discovery, fallback, URL, and single-completion checks. Also compile `AccountHelpBridge.java` against the real Android SDK `android.jar`. `AccountHelpTests` adds Unity EditMode public API and cancellation checks. Real Android Back/Custom Tabs, browser-missing fallback, iOS Close/system browser, and post-settings session refresh still require device acceptance; modeled checks do not establish those outcomes.

Run these checks outside Unity. AndroidAdapter compiles the package's AndroidAuth/AuthSession against modeled JNI/Unity/vendor interfaces: vendor cache retains A while native authentication can disappear or switch to B. AndroidBridge compiles AuthBridge.java against modeled Task/PlayGames interfaces. These checks do not certify device accounts or native service availability.

```powershell
dotnet run --project Tests~/AndroidAdapter/AndroidAdapterChecks.csproj -c Release
python -I Tests~/AndroidBridge/run.py '<Unity AndroidPlayer/OpenJDK>' '<private output directory>'
```

Run Unity batchmode EditMode/PlayMode in a Windows project without Apple SDKs. PlayMode covers Android and iOS profiles. AuthEvidence.Compile requires both pinned Apple SDKs and verifies Android/iOS Player compilation and the GameKit assembly. On macOS, validate Apple settings and native iOS with artifacts that retain build provenance; mocks and Player compilation do not replace runtime evidence.

The state/build table covers absent setup, the exact vendor-default manifest bytes, partial/mismatching/nonnumeric setup, missing suppression, and complete setup across Final, Tester, and Marketing. The Debug request read defaults to Final outside its scope. Native acceptance builds through DebugBuild.BuildPlayer and checks boot, retained local achievement progress, unavailable score submission, and one runtime explanation.

With .NET SDK 9.0.321, run `dotnet run --project Tests~/ActionContracts/ActionContractChecks.csproj -c Release -- <Auth> <Friends> <Leaderboard>`. Roslyn checks shared action names across source and documentation; mutation checks insert defects in new files to verify rejection. Update AuthActions and documentation together.
