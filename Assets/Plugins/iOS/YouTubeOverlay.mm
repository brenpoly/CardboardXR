#import <UIKit/UIKit.h>
#import <WebKit/WebKit.h>

extern UIViewController *UnityGetGLViewController(void);

@interface CardboardXRYouTubeBridge : NSObject
+ (void)closePlayer;
+ (void)closeTapped;
@end

static WKWebView *s_Player = nil;
static UIButton *s_Close = nil;
static CGRect s_NormalizedRect = {{0.18, 0.18}, {0.64, 0.64}};

static void ApplyPlayerFrame(void)
{
    if (s_Player == nil) return;
    UIViewController *controller = UnityGetGLViewController();
    UIView *view = controller.view;
    CGRect bounds = view.bounds;
    // Unity reports bottom-left normalized coordinates; UIKit uses top-left points.
    CGFloat x = s_NormalizedRect.origin.x * bounds.size.width;
    CGFloat width = s_NormalizedRect.size.width * bounds.size.width;
    CGFloat height = s_NormalizedRect.size.height * bounds.size.height;
    CGFloat y = (1.0 - s_NormalizedRect.origin.y - s_NormalizedRect.size.height) * bounds.size.height;
    s_Player.frame = CGRectMake(x, y, width, height);

    CGFloat buttonSize = 42.0;
    s_Close.frame = CGRectMake(CGRectGetMaxX(s_Player.frame) - buttonSize * 0.72,
                               MAX(4.0, CGRectGetMinY(s_Player.frame) - buttonSize * 0.28),
                               buttonSize, buttonSize);
}

@implementation CardboardXRYouTubeBridge
+ (void)closePlayer
{
    [s_Player stopLoading];
    [s_Player removeFromSuperview];
    [s_Close removeFromSuperview];
    s_Player = nil;
    s_Close = nil;
}

+ (void)closeTapped
{
    [self closePlayer];
}
@end

extern "C" void CardboardXR_OpenYouTube(const char *url)
{
    if (url == NULL) return;
    NSString *address = [NSString stringWithUTF8String:url];
    dispatch_async(dispatch_get_main_queue(), ^{
        [CardboardXRYouTubeBridge closePlayer];
        UIViewController *controller = UnityGetGLViewController();
        WKWebViewConfiguration *configuration = [[WKWebViewConfiguration alloc] init];
        configuration.allowsInlineMediaPlayback = YES;
        configuration.mediaTypesRequiringUserActionForPlayback = WKAudiovisualMediaTypeNone;
        s_Player = [[WKWebView alloc] initWithFrame:CGRectZero configuration:configuration];
        s_Player.autoresizingMask = UIViewAutoresizingNone;
        s_Player.backgroundColor = UIColor.blackColor;
        s_Player.opaque = YES;
        [controller.view addSubview:s_Player];
        [s_Player loadRequest:[NSURLRequest requestWithURL:[NSURL URLWithString:address]]];

        s_Close = [UIButton buttonWithType:UIButtonTypeSystem];
        s_Close.autoresizingMask = UIViewAutoresizingNone;
        s_Close.backgroundColor = [UIColor colorWithWhite:0.05 alpha:0.85];
        s_Close.layer.cornerRadius = 24.0;
        [s_Close setTitle:@"×" forState:UIControlStateNormal];
        [s_Close setTitleColor:UIColor.whiteColor forState:UIControlStateNormal];
        s_Close.titleLabel.font = [UIFont systemFontOfSize:34.0 weight:UIFontWeightRegular];
        [s_Close addTarget:CardboardXRYouTubeBridge.class action:@selector(closeTapped) forControlEvents:UIControlEventTouchUpInside];
        [controller.view addSubview:s_Close];
        ApplyPlayerFrame();
    });
}

extern "C" void CardboardXR_SetYouTubeRect(float x, float y, float width, float height, bool visible)
{
    dispatch_async(dispatch_get_main_queue(), ^{
        if (s_Player == nil) return;
        s_NormalizedRect = CGRectMake(x, y, width, height);
        s_Player.hidden = !visible;
        s_Close.hidden = !visible;
        if (visible) ApplyPlayerFrame();
    });
}

extern "C" void CardboardXR_CloseYouTube(void)
{
    dispatch_async(dispatch_get_main_queue(), ^{ [CardboardXRYouTubeBridge closePlayer]; });
}
