# Adapter checks for maintainers

Run these checks outside Unity. AndroidAdapter compiles the package's AndroidAuth/AuthSession against modeled JNI/Unity/vendor interfaces: vendor cache retains A while native authentication can disappear or switch to B. AndroidBridge compiles AuthBridge.java against modeled Task/PlayGames interfaces. These checks do not certify device accounts or native service availability.

```powershell
# AndroidAdapter reads Core from ../Core, or pass -p:RiseOnCore=<Core package folder>.
dotnet run --project Tests~/AndroidAdapter/AndroidAdapterChecks.csproj -c Release
python -I Tests~/AndroidBridge/run.py '<Unity AndroidPlayer/OpenJDK>' '<private output directory>'
```

Run Unity batchmode EditMode/PlayMode in a Windows project without Apple SDKs. PlayMode covers Android and iOS profiles. AuthEvidence.Compile requires both pinned Apple SDKs and verifies Android/iOS Player compilation and the GameKit assembly. On macOS, validate Apple settings and native iOS with artifacts that retain build provenance; mocks and Player compilation do not replace runtime evidence.

The state/build table covers absent setup, the exact vendor-default manifest bytes, partial/mismatching/nonnumeric setup, Google default/deferred profile policy, and complete setup across Final, Tester, and Marketing. The Debug request read defaults to Final outside its scope. Native acceptance builds through DebugBuild.BuildPlayer and checks boot, retained local achievement progress, unavailable score submission, and one runtime explanation.

With .NET SDK 9.0.321, run `dotnet run --project Tests~/ActionContracts/ActionContractChecks.csproj -c Release -- <Auth> <Friend> <Leaderboard>`. Roslyn checks shared action names across source and documentation; mutation checks insert defects in new files to verify rejection. Update AuthActions and documentation together.

Profile-policy checks cover absent/false/true metadata, invalid and duplicate rejection, preserved APP_ID and XML, explicit default removal, defer writes, stale UI/file snapshots, and modeled Undo/redo. A NotAuthenticated bridge result never proves the account has no player profile.