#import <UIKit/UIKit.h>
#import <SafariServices/SafariServices.h>
extern "C" UIViewController *UnityGetGLViewController(void);

@interface ROAuthAccountHelpDelegate : NSObject<SFSafariViewControllerDelegate>
@end
@implementation ROAuthAccountHelpDelegate
- (void)safariViewControllerDidFinish:(SFSafariViewController *)controller {
    // SFSafariViewController already dismisses itself for the Done/Close action.
}
@end

// Called on Unity's main thread. Return 1 for a modal overlay, 0 for the managed
// system-browser fallback, and -1 when presenting would collide with another UI.
extern "C" int RiseOnAuthOpenAccountHelp(const char *rawUrl) {
    if (![NSThread isMainThread] || rawUrl == nullptr) return 0;
    NSString *text = [NSString stringWithUTF8String:rawUrl];
    if (![text isEqualToString:@"https://support.apple.com/guide/iphone/iph3b2f23e83/ios"]) return -1;
    NSURL *url = [NSURL URLWithString:text];
    UIViewController *presenter = UnityGetGLViewController();
    if (url == nil || presenter == nil || presenter.view.window == nil) return 0;
    if (presenter.presentedViewController != nil || presenter.isBeingDismissed || presenter.isBeingPresented) return -1;
    if (NSClassFromString(@"SFSafariViewController") == nil) return 0;
    static ROAuthAccountHelpDelegate *delegate;
    if (delegate == nil) delegate = [[ROAuthAccountHelpDelegate alloc] init];
    SFSafariViewController *browser = [[SFSafariViewController alloc] initWithURL:url];
    browser.delegate = delegate;
    browser.dismissButtonStyle = SFSafariViewControllerDismissButtonStyleClose;
    [presenter presentViewController:browser animated:YES completion:nil];
#if !__has_feature(objc_arc)
    [browser release];
#endif
    return 1;
}
