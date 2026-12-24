#import <GameKit/GameKit.h>
#import <UIKit/UIKit.h>

// GameKit's classes are looked up by name, so the game's Xcode target needs no extra framework for this file.
static GKLocalPlayer *ROAuthPlayer() {
    return [NSClassFromString(@"GKLocalPlayer") localPlayer];
}

extern "C" int ROAuthPlayerIdIsPersistent(void) {
    return [ROAuthPlayer() scopedIDsArePersistent] ? 1 : 0;
}

#pragma mark - Account panel

typedef void (*ROAuthClosed)(int shown);

// Who plays, their Game Center profile, and the device's Game Center settings, where the account changes: Apple gives games no way to sign a player out.
@interface ROAuthAccountPanel : UIViewController
- (instancetype)initWithWords:(NSArray<NSString *> *)words closed:(ROAuthClosed)closed;
@end

@implementation ROAuthAccountPanel {
    // A line of GameCenterWords.Table.
    NSArray<NSString *> *_words;
    ROAuthClosed _closed;
    UIStackView *_content;
    UIImageView *_photo;
    UILabel *_name;
    UIButton *_profile;
    UIButton *_settings;
}

- (instancetype)initWithWords:(NSArray<NSString *> *)words closed:(ROAuthClosed)closed {
    self = [super initWithNibName:nil bundle:nil];
    _words = [words copy];
    _closed = closed;
    return self;
}

static UILabel *ROAuthLabel(UIFontTextStyle style, UIColor *color) {
    UILabel *label = [UILabel new];
    label.font = [UIFont preferredFontForTextStyle:style];
    label.adjustsFontForContentSizeCategory = YES;
    label.textColor = color;
    label.numberOfLines = 0;
    return label;
}

- (void)viewDidLoad {
    [super viewDidLoad];
    self.title = @"Game Center";
    self.view.backgroundColor = UIColor.systemGroupedBackgroundColor;
    self.navigationItem.rightBarButtonItem = [[UIBarButtonItem alloc] initWithBarButtonSystemItem:UIBarButtonSystemItemClose target:self action:@selector(close)];

    _photo = [UIImageView new];
    _photo.contentMode = UIViewContentModeScaleAspectFill;
    _photo.tintColor = UIColor.systemGray2Color;
    _photo.clipsToBounds = YES;
    _photo.layer.cornerRadius = 44;
    _name = ROAuthLabel(UIFontTextStyleTitle2, UIColor.labelColor);
    _name.textAlignment = NSTextAlignmentCenter;

    UIButtonConfiguration *look = [UIButtonConfiguration filledButtonConfiguration];
    look.title = _words[1];
    look.cornerStyle = UIButtonConfigurationCornerStyleLarge;
    look.buttonSize = UIButtonConfigurationSizeLarge;
    _profile = [UIButton buttonWithConfiguration:look primaryAction:nil];
    [_profile addTarget:self action:@selector(openProfile) forControlEvents:UIControlEventTouchUpInside];

    UIButtonConfiguration *row = [UIButtonConfiguration filledButtonConfiguration];
    row.title = [NSString stringWithFormat:@"%@ \u203A Game Center", _words[2]];
    row.image = [UIImage systemImageNamed:@"gear"];
    row.preferredSymbolConfigurationForImage = [UIImageSymbolConfiguration configurationWithTextStyle:UIFontTextStyleTitle1];
    row.imagePadding = 14;
    row.titlePadding = 2;
    row.titleAlignment = UIButtonConfigurationTitleAlignmentLeading;
    row.cornerStyle = UIButtonConfigurationCornerStyleLarge;
    row.contentInsets = NSDirectionalEdgeInsetsMake(14, 16, 14, 48);
    row.baseBackgroundColor = UIColor.secondarySystemGroupedBackgroundColor;
    row.baseForegroundColor = UIColor.labelColor;
    _settings = [UIButton buttonWithConfiguration:row primaryAction:nil];
    _settings.contentHorizontalAlignment = UIControlContentHorizontalAlignmentLeading;
    [_settings addTarget:self action:@selector(openSettings) forControlEvents:UIControlEventTouchUpInside];
    UIImageView *leaves = [[UIImageView alloc] initWithImage:[UIImage systemImageNamed:@"arrow.up.forward"]];
    leaves.tintColor = UIColor.tertiaryLabelColor;
    [_settings addSubview:leaves];

    UIView *photoRow = [UIView new];
    [photoRow addSubview:_photo];
    _content = [[UIStackView alloc] initWithArrangedSubviews:@[photoRow, _name, _profile, _settings]];
    _content.axis = UILayoutConstraintAxisVertical;
    _content.spacing = 16;
    UIScrollView *scroll = [UIScrollView new];
    [scroll addSubview:_content];
    [self.view addSubview:scroll];
    for (UIView *view in @[_photo, leaves, _content, scroll]) view.translatesAutoresizingMaskIntoConstraints = NO;
    UILayoutGuide *area = self.view.safeAreaLayoutGuide;
    [NSLayoutConstraint activateConstraints:@[
        [_photo.widthAnchor constraintEqualToConstant:88],
        [_photo.heightAnchor constraintEqualToConstant:88],
        [_photo.topAnchor constraintEqualToAnchor:photoRow.topAnchor],
        [_photo.bottomAnchor constraintEqualToAnchor:photoRow.bottomAnchor],
        [_photo.centerXAnchor constraintEqualToAnchor:photoRow.centerXAnchor],
        [leaves.trailingAnchor constraintEqualToAnchor:_settings.trailingAnchor constant:-18],
        [leaves.centerYAnchor constraintEqualToAnchor:_settings.centerYAnchor],
        [scroll.topAnchor constraintEqualToAnchor:area.topAnchor],
        [scroll.bottomAnchor constraintEqualToAnchor:self.view.bottomAnchor],
        [scroll.leadingAnchor constraintEqualToAnchor:area.leadingAnchor],
        [scroll.trailingAnchor constraintEqualToAnchor:area.trailingAnchor],
        [_content.topAnchor constraintEqualToAnchor:scroll.contentLayoutGuide.topAnchor constant:8],
        [_content.bottomAnchor constraintEqualToAnchor:scroll.contentLayoutGuide.bottomAnchor constant:-20],
        [_content.leadingAnchor constraintEqualToAnchor:scroll.frameLayoutGuide.leadingAnchor constant:20],
        [_content.trailingAnchor constraintEqualToAnchor:scroll.frameLayoutGuide.trailingAnchor constant:-20],
    ]];

    [self showPlayer];
    // The player may sign out in the device's settings and come back to this panel.
    [NSNotificationCenter.defaultCenter addObserver:self selector:@selector(playerChanged) name:@"GKPlayerAuthenticationDidChangeNotificationName" object:nil];
}

- (CGFloat)heightThatFits {
    [self loadViewIfNeeded];
    // A sheet can be narrower than the window, so wide screens count as a phone's width.
    CGFloat width = MIN((self.view.window ?: self.view).bounds.size.width, 420) - 40;
    CGFloat bar = self.navigationController.navigationBar.frame.size.height;
    return bar + 8 + [_content systemLayoutSizeFittingSize:CGSizeMake(width, 0) withHorizontalFittingPriority:UILayoutPriorityRequired verticalFittingPriority:UILayoutPriorityFittingSizeLevel].height + 20;
}

- (void)playerChanged {
    dispatch_async(dispatch_get_main_queue(), ^{
        [UIView transitionWithView:self->_content duration:.25 options:UIViewAnimationOptionTransitionCrossDissolve animations:^{ [self showPlayer]; } completion:nil];
        [self.navigationController.sheetPresentationController animateChanges:^{ [self.navigationController.sheetPresentationController invalidateDetents]; }];
    });
}

- (void)showPlayer {
    GKLocalPlayer *player = ROAuthPlayer();
    BOOL signedIn = player.isAuthenticated;
    _photo.image = [UIImage systemImageNamed:@"person.crop.circle.fill"];
    _name.text = player.alias;
    _name.hidden = _profile.hidden = !signedIn;
    UIButtonConfiguration *row = _settings.configuration;
    row.attributedSubtitle = [[NSAttributedString alloc] initWithString:signedIn ? [[_words subarrayWithRange:NSMakeRange(3, 4)] componentsJoinedByString:@" \u00B7 "] : _words[7] attributes:@{
        NSFontAttributeName: [UIFont preferredFontForTextStyle:UIFontTextStyleSubheadline],
        NSForegroundColorAttributeName: UIColor.secondaryLabelColor,
    }];
    _settings.configuration = row;
    if (!signedIn) return;
    NSString *shown = player.gamePlayerID;
    [player loadPhotoForSize:GKPhotoSizeNormal withCompletionHandler:^(UIImage *photo, NSError *error) {
        dispatch_async(dispatch_get_main_queue(), ^{
            GKLocalPlayer *now = ROAuthPlayer();
            if (!photo || !now.isAuthenticated || ![now.gamePlayerID isEqualToString:shown]) return;
            [UIView transitionWithView:self->_photo duration:.25 options:UIViewAnimationOptionTransitionCrossDissolve animations:^{ self->_photo.image = photo; } completion:nil];
        });
    }];
}

- (void)openProfile {
    GKAccessPoint *point = [NSClassFromString(@"GKAccessPoint") shared];
    if (!point.isPresentingGameCenter) [point triggerAccessPointWithState:GKGameCenterViewControllerStateLocalPlayerProfile handler:^{}];
}

// Apple documents no link to this page. This one opens it on iOS 17; newer versions may stop at the front of Settings, so the button spells out the way.
- (void)openSettings {
    [UIApplication.sharedApplication openURL:[NSURL URLWithString:@"App-prefs:GAMECENTER"] options:@{} completionHandler:nil];
}

- (void)close {
    [self.navigationController.presentingViewController dismissViewControllerAnimated:YES completion:nil];
}

// Also when the player drags the panel down, or the screen under it closes.
- (void)viewDidDisappear:(BOOL)animated {
    [super viewDidDisappear:animated];
    if (!self.navigationController.isBeingDismissed && self.navigationController.presentingViewController) return;
    ROAuthClosed closed = _closed;
    _closed = nullptr;
    if (closed) closed(1);
}

@end

static UIViewController *ROAuthPresenter() {
    UIViewController *top = nil;
    for (UIScene *scene in UIApplication.sharedApplication.connectedScenes) {
        if (![scene isKindOfClass:UIWindowScene.class] || scene.activationState == UISceneActivationStateUnattached) continue;
        for (UIWindow *window in ((UIWindowScene *)scene).windows) if (window.isKeyWindow && window.rootViewController) top = window.rootViewController;
    }
    while (top.presentedViewController && !top.presentedViewController.isBeingDismissed) top = top.presentedViewController;
    return top;
}

static void ROAuthPresent(NSArray<NSString *> *words, ROAuthClosed closed) {
    UIViewController *presenter = ROAuthPresenter();
    if (!presenter) {
        closed(0);
        return;
    }
    // UIKit drops a presentation that starts while another screen is still opening or closing.
    if (presenter.presentedViewController || presenter.isBeingPresented) {
        dispatch_after(dispatch_time(DISPATCH_TIME_NOW, 50 * NSEC_PER_MSEC), dispatch_get_main_queue(), ^{ ROAuthPresent(words, closed); });
        return;
    }
    ROAuthAccountPanel *panel = [[ROAuthAccountPanel alloc] initWithWords:words closed:closed];
    UINavigationController *sheet = [[UINavigationController alloc] initWithRootViewController:panel];
    sheet.modalPresentationStyle = UIModalPresentationPageSheet;
    // In landscape too it stays a sheet at the bottom instead of covering the game.
    sheet.sheetPresentationController.prefersEdgeAttachedInCompactHeight = YES;
    __weak ROAuthAccountPanel *sized = panel;
    sheet.sheetPresentationController.detents = @[[UISheetPresentationControllerDetent customDetentWithIdentifier:nil resolver:^CGFloat(id<UISheetPresentationControllerDetentResolutionContext> context) {
        return MIN(sized.heightThatFits, context.maximumDetentValue);
    }]];
    [presenter presentViewController:sheet animated:YES completion:nil];
}

// languages: GameCenterWords.Table.
// Calls back with 1 when the player closed the panel, or with 0 when there was no screen to show it on.
extern "C" void ROAuthShowAccount(const char *languages, ROAuthClosed closed) {
    NSMutableDictionary<NSString *, NSArray<NSString *> *> *words = [NSMutableDictionary dictionary];
    NSMutableArray<NSString *> *tags = [NSMutableArray array];
    for (NSString *line in [@(languages) componentsSeparatedByString:@"\n"]) {
        NSArray<NSString *> *row = [line componentsSeparatedByString:@"\t"];
        [tags addObject:row[0]];
        words[row[0]] = row;
    }
    // The device's language, not the game's: the words have to match the ones in the Settings app.
    NSString *tag = [NSBundle preferredLocalizationsFromArray:tags forPreferences:NSLocale.preferredLanguages].firstObject ?: tags[0];
    ROAuthPresent(words[tag], closed);
}
