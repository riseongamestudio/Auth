#import <GameKit/GameKit.h>
#import <UIKit/UIKit.h>

extern "C" int ROAuthPlayerIdIsPersistent(void) {
    // Looked up by name, so the game's Xcode target needs no extra framework for this file.
    return [[NSClassFromString(@"GKLocalPlayer") localPlayer] scopedIDsArePersistent] ? 1 : 0;
}

// The place of the device's language in the list, or 0 when it is not there. languages: tags with a space between them.
extern "C" int ROAuthLanguage(const char *languages) {
    NSArray<NSString *> *tags = [@(languages) componentsSeparatedByString:@" "];
    NSString *tag = [NSBundle preferredLocalizationsFromArray:tags forPreferences:NSLocale.preferredLanguages].firstObject;
    NSUInteger place = tag ? [tags indexOfObject:tag] : NSNotFound;
    return place == NSNotFound ? 0 : (int) place;
}

// Opens Settings > Game Center, or the front page of Settings. Apple documents no link to either.
// From iOS 26 on, Settings takes what follows the colon for an app and shows its list of apps, so there only the front page can open.
extern "C" void ROAuthOpenSettings(int gameCenter, void (*opened)(int opened)) {
    if (gameCenter) {
        if (@available(iOS 26.0, *)) { opened(0); return; }
    }
    NSString *link = gameCenter ? @"App-prefs:GAMECENTER" : @"App-prefs:";
    [UIApplication.sharedApplication openURL:[NSURL URLWithString:link] options:@{} completionHandler:^(BOOL success) { opened(success); }];
}
