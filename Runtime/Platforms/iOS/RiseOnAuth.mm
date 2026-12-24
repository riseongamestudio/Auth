#import <GameKit/GameKit.h>
#import <UIKit/UIKit.h>

extern "C" int ROAuthPlayerIdIsPersistent(void) {
    // Looked up by name, so the game's Xcode target needs no extra framework for this file.
    return [[NSClassFromString(@"GKLocalPlayer") localPlayer] scopedIDsArePersistent] ? 1 : 0;
}

// Settings > Game Center, the only place where the player can change the account. Apple documents no link to it, nor to the front of Settings.
// From iOS 26 on, Settings takes what follows the colon for an app and shows its list of apps, so there the link names no page and opens the front.
extern "C" void ROAuthOpenSettings(void (*opened)(int opened)) {
    NSString *link = @"App-prefs:GAMECENTER";
    if (@available(iOS 26.0, *)) link = @"App-prefs:";
    [UIApplication.sharedApplication openURL:[NSURL URLWithString:link] options:@{} completionHandler:^(BOOL success) { opened(success); }];
}
