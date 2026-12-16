# Sessions for games and adapters

Dispose ObserveState subscriptions with their owners. Observers receive the current snapshot and each new version on Unity's main thread, without replaying history.

Adapters capture the generation and await ValidateSessionAsync immediately before an operation. Auth reads native state without sign-in UI; an account change or authentication loss invalidates older players. Recheck the generation after a long native operation. The guard does not prove iCloud/Drive availability or detect every bypass within one account. An unconfigured build uses the local-only adapter for reads and refreshes.

See the [main README](../../README.md).
