# Players for games and adapters

Games use an opaque platform/game-scoped ID, nullable DisplayName, and LoadPhotoAsync. A successful null photo means no photo is available. Games own and destroy textures created from the managed PNG bytes.

Adapters create AuthPlayer.FromPlatformId only from a real native player in the current generation, never from a name/rank. For GameKit players other than self, provide a managed loader and retain the native handle through the await, releasing it in finally. Do not dispose vendor singletons or retain identity/photos across sessions.

Android reads the photo from native PlayersClient for the requested ID, does not use cached PGS self photos, and rejects a returned player with a different ID.

See the [main README](../../README.md).
