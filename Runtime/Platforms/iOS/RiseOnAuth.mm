#import <GameKit/GameKit.h>
#import <UIKit/UIKit.h>

extern "C" int ROAuthPlayerIdIsPersistent(void) {
    // Looked up by name, so the game's Xcode target needs no extra framework for this file.
    return [[NSClassFromString(@"GKLocalPlayer") localPlayer] scopedIDsArePersistent] ? 1 : 0;
}

// The device's first language, such as vi-VN. Unity frees the copy.
extern "C" const char *ROAuthLanguage(void) { return strdup((NSLocale.preferredLanguages.firstObject ?: @"en").UTF8String); }

// Opens Settings > Game Center, or the front page of Settings from iOS 26 on. Apple documents no link to either.
// From iOS 26 on, Settings takes what follows the colon for an app and shows its list of apps.
extern "C" void ROAuthOpenSettings(void (*opened)(int opened)) {
    NSString *link = @"App-prefs:GAMECENTER";
    if (@available(iOS 26.0, *)) link = @"App-prefs:";
    [UIApplication.sharedApplication openURL:[NSURL URLWithString:link] options:@{} completionHandler:^(BOOL success) { opened(success); }];
}
