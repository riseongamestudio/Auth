#import <UIKit/UIKit.h>
#import <SafariServices/SafariServices.h>
extern "C" UIViewController *UnityGetGLViewController(void);
typedef void (*ROAuthAccountHelpCallback)(long long request, int route);

@interface ROAuthAccountHelpDelegate : NSObject<SFSafariViewControllerDelegate>
@end
@implementation ROAuthAccountHelpDelegate
- (void)safariViewControllerDidFinish:(SFSafariViewController *)controller {
    // Safari dismisses itself after this callback; no game-owned view is removed.
}
@end

// iOS presents only from the screen on top, so walk up past any popup that is already open.
static UIViewController *ROAuthTopController(void) {
    UIViewController *top = UnityGetGLViewController();
    while (top.presentedViewController != nil && !top.presentedViewController.isBeingDismissed) top = top.presentedViewController;
    return top;
}

// Acknowledges presentation dispatch or the system browser's actual open result,
// never page loading, dismissal, or a change of account.
extern "C" void RiseOnAuthPresentAccountHelp(const char *rawUrl, long long request, ROAuthAccountHelpCallback completed) {
    if (completed == nullptr) return;
    if (![NSThread isMainThread] || rawUrl == nullptr) { completed(request, 0); return; }
    NSString *text = [NSString stringWithUTF8String:rawUrl];
    if (![text isEqualToString:@"https://support.apple.com/guide/iphone/iph3b2f23e83/ios"]) { completed(request, 0); return; }
    NSURL *url = [NSURL URLWithString:text];
    if (url == nil) { completed(request, 0); return; }
    UIApplication *application = [UIApplication sharedApplication];
    if (application.applicationState != UIApplicationStateActive) { completed(request, -1); return; }
    UIViewController *presenter = ROAuthTopController();
    if (presenter != nil && (presenter.presentedViewController != nil || presenter.isBeingDismissed || presenter.isBeingPresented)) {
        completed(request, -1); return;
    }
    if (presenter == nil || presenter.view.window == nil || NSClassFromString(@"SFSafariViewController") == nil) {
        [application openURL:url options:@{} completionHandler:^(BOOL opened) { completed(request, opened ? 2 : 0); }];
        return;
    }
    static ROAuthAccountHelpDelegate *delegate;
    if (delegate == nil) delegate = [[ROAuthAccountHelpDelegate alloc] init];
    SFSafariViewController *browser = [[SFSafariViewController alloc] initWithURL:url];
    browser.delegate = delegate;
    browser.dismissButtonStyle = SFSafariViewControllerDismissButtonStyleClose;
    [presenter presentViewController:browser animated:YES completion:nil];
#if !__has_feature(objc_arc)
    [browser release];
#endif
    completed(request, 1);
}
