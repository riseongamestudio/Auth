# Sessions for games and adapters

Unsubscribe AuthSdk.StateChanged handlers with their owners. Handlers receive each new version on Unity's main thread, without replaying history; read AuthSdk.State after subscribing. A handler that throws does not stop the others.

Adapters capture the generation and await ValidateSessionAsync immediately before an operation. Auth reads native state without sign-in UI; an account change or authentication loss invalidates older players. Recheck the generation after a long native operation. The guard does not prove iCloud/Drive availability or detect every bypass within one account. An unconfigured build uses the local-only adapter for reads and refreshes.

See the [main README](../../README.md).