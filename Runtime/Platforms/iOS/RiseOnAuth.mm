#import <GameKit/GameKit.h>
#import <UIKit/UIKit.h>

extern "C" int ROAuthPlayerIdIsPersistent(void) {
    // Looked up by name, so the game's Xcode target needs no extra framework for this file.
    return [[NSClassFromString(@"GKLocalPlayer") localPlayer] scopedIDsArePersistent] ? 1 : 0;
}

// The language of the device, as a tag such as vi-VN. The caller frees it.
extern "C" char *ROAuthLanguage(void) {
    return strdup((NSLocale.preferredLanguages.firstObject ?: @"en").UTF8String);
}

// Opens Settings > Game Center, or as near to it as the system lets an app. Apple documents only the link to the game's own page, so that one is the last resort.
// From iOS 26 on, Settings takes what follows the colon for an app and shows its list of apps, so there the link names no page.
extern "C" void ROAuthOpenSettings(void) {
    NSString *link = @"App-prefs:GAMECENTER";
    if (@available(iOS 26.0, *)) link = @"App-prefs:";
    [UIApplication.sharedApplication openURL:[NSURL URLWithString:link] options:@{} completionHandler:^(BOOL opened) {
        if (!opened) [UIApplication.sharedApplication openURL:[NSURL URLWithString:UIApplicationOpenSettingsURLString] options:@{} completionHandler:nil];
    }];
}
