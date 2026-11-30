#import <UIKit/UIKit.h>

extern "C" void XONative_TriggerImpact(int style)
{
    dispatch_async(dispatch_get_main_queue(), ^{
        if (@available(iOS 10.0, *)) {
            UIImpactFeedbackStyle feedbackStyle = UIImpactFeedbackStyleLight;
            if (style == 1) {
                feedbackStyle = UIImpactFeedbackStyleMedium;
            } else if (style >= 2) {
                feedbackStyle = UIImpactFeedbackStyleHeavy;
            }
            UIImpactFeedbackGenerator* generator = [[UIImpactFeedbackGenerator alloc] initWithStyle:feedbackStyle];
            [generator prepare];
            [generator impactOccurred];
        }
    });
}
