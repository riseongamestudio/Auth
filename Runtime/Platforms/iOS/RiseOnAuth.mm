#import <GameKit/GameKit.h>

// The class is looked up by name, so the game's Xcode target needs no extra framework for this file.
extern "C" int ROAuthPlayerIdIsPersistent(void) {
    Class type = NSClassFromString(@"GKLocalPlayer");
    return type != nil && [[type localPlayer] scopedIDsArePersistent] ? 1 : 0;
}
