#import <UIKit/UIKit.h>

static UIEdgeInsets STScreenSafeAreaInsets(void)
{
#pragma clang diagnostic push
#pragma clang diagnostic ignored "-Wdeprecated-declarations"
    if (@available(iOS 11.0, *))
    {
        UIWindow *window = UIApplication.sharedApplication.windows.firstObject;
        if (window != nil)
        {
            return window.safeAreaInsets;
        }
    }
#pragma clang diagnostic pop
    return UIEdgeInsetsZero;
}

static CGFloat STScreenScale(void)
{
    return UIScreen.mainScreen.scale;
}

extern "C"
{
    int STScreenHasNotch(void)
    {
        UIEdgeInsets insets = STScreenSafeAreaInsets();
        if (insets.left > 0.0f || insets.right > 0.0f || insets.top > 0.0f || insets.bottom > 0.0f)
        {
            return 1;
        }
        return 0;
    }

    float STScreenSafeAreaLeft(void)
    {
        return (float)(STScreenSafeAreaInsets().left * STScreenScale());
    }

    float STScreenSafeAreaTop(void)
    {
        return (float)(STScreenSafeAreaInsets().top * STScreenScale());
    }

    float STScreenSafeAreaRight(void)
    {
        return (float)(STScreenSafeAreaInsets().right * STScreenScale());
    }

    float STScreenSafeAreaBottom(void)
    {
        return (float)(STScreenSafeAreaInsets().bottom * STScreenScale());
    }
}
