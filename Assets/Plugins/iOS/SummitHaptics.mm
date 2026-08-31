#import <UIKit/UIKit.h>

extern "C"
{
    void SummitHaptics_Impact(int style)
    {
        if (@available(iOS 10.0, *))
        {
            UIImpactFeedbackStyle feedbackStyle = UIImpactFeedbackStyleLight;
            if (style == 1)
            {
                feedbackStyle = UIImpactFeedbackStyleMedium;
            }
            else if (style >= 2)
            {
                feedbackStyle = UIImpactFeedbackStyleHeavy;
            }

            UIImpactFeedbackGenerator *generator = [[UIImpactFeedbackGenerator alloc] initWithStyle:feedbackStyle];
            [generator impactOccurred];
        }
    }

    void SummitHaptics_Notification(int type)
    {
        if (@available(iOS 10.0, *))
        {
            UINotificationFeedbackType feedbackType = UINotificationFeedbackTypeSuccess;
            if (type == 1)
            {
                feedbackType = UINotificationFeedbackTypeWarning;
            }
            else if (type >= 2)
            {
                feedbackType = UINotificationFeedbackTypeError;
            }

            UINotificationFeedbackGenerator *generator = [[UINotificationFeedbackGenerator alloc] init];
            [generator notificationOccurred:feedbackType];
        }
    }
}
