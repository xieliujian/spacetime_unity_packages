#import <AVFoundation/AVFoundation.h>
#import <UIKit/UIKit.h>
#import <dispatch/dispatch.h>
#import <objc/runtime.h>

#import "UI/UnityAppController+ViewHandling.h"
#import "UnityAppController.h"

static UIImageView* s_SPSplashOverlay = nil;

@interface UnityAppController (SPSplashOverlay)
- (void)sp_createUI;
- (void)sp_showGameUI;
- (void)sp_configureAudioSession;
- (void)sp_installSplashOverlay;
- (void)sp_removeSplashOverlayAfterFirstFrame;
@end

@implementation UnityAppController (SPSplashOverlay)

+ (void)load
{
    static dispatch_once_t onceToken;
    dispatch_once(&onceToken, ^{
        Class controllerClass = self;
        Method originalCreateUI = class_getInstanceMethod(controllerClass, @selector(createUI));
        Method overlayCreateUI = class_getInstanceMethod(controllerClass, @selector(sp_createUI));
        if (originalCreateUI != NULL && overlayCreateUI != NULL)
        {
            method_exchangeImplementations(originalCreateUI, overlayCreateUI);
        }

        Method originalShowGameUI = class_getInstanceMethod(controllerClass, @selector(showGameUI));
        Method overlayShowGameUI = class_getInstanceMethod(controllerClass, @selector(sp_showGameUI));
        if (originalShowGameUI != NULL && overlayShowGameUI != NULL)
        {
            method_exchangeImplementations(originalShowGameUI, overlayShowGameUI);
        }
    });
}

- (void)sp_createUI
{
    [self sp_configureAudioSession];
    [self sp_createUI];
    [self sp_installSplashOverlay];
}

- (void)sp_showGameUI
{
    [self sp_showGameUI];

    AVAudioSession* session = [AVAudioSession sharedInstance];
    if (session.category == nil || ![session.category isEqualToString:AVAudioSessionCategoryPlayback])
    {
        NSLog(@"[SPAudio] FMOD 初始化后 AVAudioSession 分类为 %@，重新切换为 Playback", session.category);
        [self sp_configureAudioSession];
    }
    else
    {
        NSLog(@"[SPAudio] AVAudioSession 初始化后 category=%@ mode=%@", session.category, session.mode);
    }

    dispatch_after(dispatch_time(DISPATCH_TIME_NOW, (int64_t)(0.1 * NSEC_PER_SEC)), dispatch_get_main_queue(), ^{
        AVAudioSession* delayedSession = [AVAudioSession sharedInstance];
        if (delayedSession.category == nil || ![delayedSession.category isEqualToString:AVAudioSessionCategoryPlayback])
        {
            NSLog(@"[SPAudio] 启动完成后 AVAudioSession 分类为 %@，重新切换为 Playback", delayedSession.category);
            [self sp_configureAudioSession];
        }
    });

    [self sp_removeSplashOverlayAfterFirstFrame];
}

- (void)sp_configureAudioSession
{
    AVAudioSession* session = [AVAudioSession sharedInstance];
    NSError* error = nil;
    BOOL isCategorySet = [session setCategory:AVAudioSessionCategoryPlayback mode:AVAudioSessionModeDefault options:0 error:&error];
    if (!isCategorySet)
    {
        NSLog(@"[SPAudio] 设置 AVAudioSessionCategoryPlayback 失败：%@", error);
    }

    error = nil;
    BOOL isActive = [session setActive:YES error:&error];
    if (!isActive)
    {
        NSLog(@"[SPAudio] 激活 AVAudioSession 失败：%@", error);
    }

    NSLog(@"[SPAudio] AVAudioSession category=%@ mode=%@ active=%d", session.category, session.mode, isActive);
}

- (void)sp_installSplashOverlay
{
    [s_SPSplashOverlay removeFromSuperview];
    s_SPSplashOverlay = nil;

    UIWindow* window = self.window;
    UIView* rootView = self.rootView;
    if (window == nil || rootView == nil)
    {
        return;
    }

    window.backgroundColor = [UIColor whiteColor];
    rootView.backgroundColor = [UIColor whiteColor];

    UIImage* splashImage = [UIImage imageNamed:@"LaunchScreen-iPhonePortrait.png"];
    if (splashImage == nil)
    {
        return;
    }

    UIImageView* overlay = [[UIImageView alloc] initWithImage:splashImage];
    overlay.backgroundColor = [UIColor whiteColor];
    overlay.contentMode = UIViewContentModeScaleAspectFill;
    overlay.clipsToBounds = YES;
    overlay.userInteractionEnabled = NO;
    overlay.frame = rootView.bounds;
    overlay.autoresizingMask = UIViewAutoresizingFlexibleWidth | UIViewAutoresizingFlexibleHeight;
    [rootView addSubview:overlay];
    [rootView bringSubviewToFront:overlay];
    s_SPSplashOverlay = overlay;
    NSLog(@"[SPSplash] 已安装原生启动遮罩 frame=%@", NSStringFromCGRect(overlay.frame));
}

- (void)sp_removeSplashOverlayAfterFirstFrame
{
    UIImageView* overlay = s_SPSplashOverlay;
    s_SPSplashOverlay = nil;
    if (overlay == nil)
    {
        return;
    }

    // 闪屏由启动节点在首个 Update 中打开，保留遮罩到首张闪屏完成渲染后再移除。
    dispatch_after(dispatch_time(DISPATCH_TIME_NOW, (int64_t)(0.25 * NSEC_PER_SEC)), dispatch_get_main_queue(), ^{
        [overlay removeFromSuperview];
        NSLog(@"[SPSplash] 首帧显示后已移除原生启动遮罩");
    });
}

@end
