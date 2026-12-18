#import <AVFoundation/AVFoundation.h>
#import <UIKit/UIKit.h>
#import <dispatch/dispatch.h>
#import <objc/runtime.h>

#import "UI/UnityAppController+ViewHandling.h"
#import "UnityAppController.h"

@interface SPSplashOverlayView : UIView
@property (nonatomic, strong) UIImageView* splashImageView;
@end

@implementation SPSplashOverlayView

- (instancetype)initWithFrame:(CGRect)frame splashImage:(UIImage*)splashImage
{
    if ((self = [super initWithFrame:frame]))
    {
        self.backgroundColor = [UIColor whiteColor];
        self.clipsToBounds = YES;
        self.userInteractionEnabled = NO;
        self.autoresizingMask = UIViewAutoresizingFlexibleWidth | UIViewAutoresizingFlexibleHeight;
        self.splashImageView = [[UIImageView alloc] initWithImage:splashImage];
        self.splashImageView.contentMode = UIViewContentModeScaleAspectFit;
        [self addSubview:self.splashImageView];
    }
    return self;
}

- (void)layoutSubviews
{
    [super layoutSubviews];

    // 与 Launch 场景的 CanvasScaler（1920x1080 参考分辨率，Expand）和 SplashPanel 的 1200x600 前景尺寸保持一致。
    CGFloat width = CGRectGetWidth(self.bounds);
    CGFloat height = CGRectGetHeight(self.bounds);
    CGFloat scale = MIN(width / 1920.0, height / 1080.0);
    CGFloat imageWidth = 1200.0 * scale;
    CGFloat imageHeight = 600.0 * scale;
    self.splashImageView.bounds = CGRectMake(0.0, 0.0, imageWidth, imageHeight);
    self.splashImageView.center = CGPointMake(CGRectGetMidX(self.bounds), CGRectGetMidY(self.bounds));
}

@end

static SPSplashOverlayView* s_SPSplashOverlay = nil;

static UIImage* SPLoadFirstSplashImage(void)
{
    NSString* imagePath = [[NSBundle mainBundle] pathForResource:@"lingren_sdk_logo_cg2"
                                                           ofType:@"png"
                                                      inDirectory:@"Data/Raw"];
    if (imagePath == nil)
    {
        imagePath = [[[NSBundle mainBundle] bundlePath] stringByAppendingPathComponent:@"Data/Raw/lingren_sdk_logo_cg2.png"];
    }

    BOOL isFileExists = [[NSFileManager defaultManager] fileExistsAtPath:imagePath];
    if (!isFileExists)
    {
        return nil;
    }

    return [UIImage imageWithContentsOfFile:imagePath];
}

static void SPConfigureAudioSessionPlayback(void)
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

    NSMutableArray<NSString*>* outputPorts = [NSMutableArray array];
    for (AVAudioSessionPortDescription* port in session.currentRoute.outputs)
    {
        if (port.portType != nil)
        {
            [outputPorts addObject:port.portType];
        }
    }

    NSLog(@"[SPAudio] AVAudioSession category=%@ mode=%@ active=%d volume=%.2f outputs=%@",
        session.category, session.mode, isActive, session.outputVolume,
        [outputPorts componentsJoinedByString:@","]);
}

extern "C" void STScreenConfigureAudioPlayback(void)
{
    if ([NSThread isMainThread])
    {
        SPConfigureAudioSessionPlayback();
        return;
    }

    dispatch_sync(dispatch_get_main_queue(), ^{
        SPConfigureAudioSessionPlayback();
    });
}

@interface UnityAppController (SPSplashOverlay)
- (void)sp_createUI;
- (void)sp_showGameUI;
- (void)sp_configureAudioSession;
- (void)sp_installSplashOverlay;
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

        [[NSNotificationCenter defaultCenter] addObserverForName:UIApplicationDidBecomeActiveNotification
                                                          object:nil
                                                           queue:[NSOperationQueue mainQueue]
                                                      usingBlock:^(NSNotification* notification) {
            SPConfigureAudioSessionPlayback();
        }];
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

    // 正常情况下由游戏闪屏首帧通过 NativeModule.NotifySplashReady 触发移除，这里只做异常兜底。
    dispatch_after(dispatch_time(DISPATCH_TIME_NOW, (int64_t)(5.0 * NSEC_PER_SEC)), dispatch_get_main_queue(), ^{
        if (s_SPSplashOverlay != nil)
        {
            NSLog(@"[SPSplash] 未收到游戏闪屏就绪消息，超时后移除原生启动遮罩");
            [s_SPSplashOverlay removeFromSuperview];
            s_SPSplashOverlay = nil;
        }
    });
}

- (void)sp_configureAudioSession
{
    SPConfigureAudioSessionPlayback();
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

    UIImage* splashImage = SPLoadFirstSplashImage();
    if (splashImage == nil)
    {
        NSLog(@"[SPSplash] 未找到首张闪屏图 Data/Raw/lingren_sdk_logo_cg2.png");
        return;
    }

    SPSplashOverlayView* overlay = [[SPSplashOverlayView alloc] initWithFrame:rootView.bounds splashImage:splashImage];
    [rootView addSubview:overlay];
    [rootView bringSubviewToFront:overlay];
    s_SPSplashOverlay = overlay;
    [overlay setNeedsLayout];
    [overlay layoutIfNeeded];
    NSLog(@"[SPSplash] 已安装原生启动遮罩 frame=%@ image=%@",
        NSStringFromCGRect(overlay.frame), NSStringFromCGRect(overlay.splashImageView.frame));
}

@end

extern "C" void STScreenRemoveLaunchOverlay(void)
{
    void (^removeOverlay)(void) = ^{
        UIView* overlay = s_SPSplashOverlay;
        s_SPSplashOverlay = nil;
        if (overlay == nil)
        {
            return;
        }

        [overlay removeFromSuperview];
        NSLog(@"[SPSplash] 收到游戏闪屏首帧就绪消息，已移除原生启动遮罩");
    };

    if ([NSThread isMainThread])
    {
        removeOverlay();
    }
    else
    {
        dispatch_async(dispatch_get_main_queue(), removeOverlay);
    }
}
