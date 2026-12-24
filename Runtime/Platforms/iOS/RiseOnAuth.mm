#import <GameKit/GameKit.h>

// The class is looked up by name, so the game's Xcode target needs no extra framework for this file.
extern "C" int ROAuthPlayerIdIsPersistent(void) {
    Class type = NSClassFromString(@"GKLocalPlayer");
    return type != nil && [[type localPlayer] scopedIDsArePersistent] ? 1 : 0;
}

// Polled, as GKAccessPoint reports neither that it could not open nor that the player closed it. It counts as open while the player visits the device's settings.
static void ROAuthWatchProfile(id point, BOOL opened, int checksLeft, void (*closed)(int)) {
    dispatch_after(dispatch_time(DISPATCH_TIME_NOW, NSEC_PER_SEC / 5), dispatch_get_main_queue(), ^{
        if ([point isPresentingGameCenter]) ROAuthWatchProfile(point, YES, 0, closed);
        else if (opened || checksLeft == 0) closed(opened);
        else ROAuthWatchProfile(point, NO, checksLeft - 1, closed);
    });
}

// Calls back with 1 when the player closed their Game Center profile, or with 0 when it did not open: signed out, or Game Center is restricted.
// From iOS 26 the profile has no way to the settings or to Sign Out, so it is not opened there.
extern "C" void ROAuthOpenProfile(void (*closed)(int)) {
    if (@available(iOS 26.0, *)) {
        closed(0);
        return;
    }
    id player = [NSClassFromString(@"GKLocalPlayer") localPlayer];
    id point = [NSClassFromString(@"GKAccessPoint") shared];
    if (point == nil || ![player isAuthenticated]) {
        closed(0);
        return;
    }
    [point triggerAccessPointWithState:GKGameCenterViewControllerStateLocalPlayerProfile handler:^{}];
    ROAuthWatchProfile(point, NO, 10, closed);
}
