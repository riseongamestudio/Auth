# Boot integration

Use the registered Auth step in the boot plan. Consumers declare Requires(AuthSdk.Boot) against the singleton. SignedIn returns Succeeded; LocalOnly returns Degraded with its postcondition satisfied. An unconfigured Tester/Marketing build stays LocalOnly with a Configuration explanation; incomplete configuration/linkage is Failed and offers Retry and Continue; the boot profile decides which of them the player sees. Open Bootstrap on the Auth settings page opens Bootstrap profiles; Auth has no separate schedule asset.

Getters never initialize the SDK. Games do not add a simulated logout or retry timer. ConnectAsync is an explicit retry after Boot; called earlier, it waits for Boot. Canceling one waiter does not cancel native work.

See the [main README](../../README.md).