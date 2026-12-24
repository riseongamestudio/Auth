#import <GameKit/GameKit.h>

extern "C" int ROAuthPlayerIdIsPersistent(void) {
    // Looked up by name, so the game's Xcode target needs no extra framework for this file.
    return [[NSClassFromString(@"GKLocalPlayer") localPlayer] scopedIDsArePersistent] ? 1 : 0;
}
