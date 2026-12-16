// Native iOS bridge called from IosHaptics.cs via [DllImport("__Internal")].
// Unity copies this file into the generated Xcode project.
#import <UIKit/UIKit.h>

extern "C" void GameHaptics_Impact(int style)
{
    UIImpactFeedbackStyle feedbackStyle;
    switch (style)
    {
        case 0:  feedbackStyle = UIImpactFeedbackStyleLight;  break;
        case 2:  feedbackStyle = UIImpactFeedbackStyleHeavy;  break;
        default: feedbackStyle = UIImpactFeedbackStyleMedium; break;
    }

    UIImpactFeedbackGenerator* generator = [[UIImpactFeedbackGenerator alloc] initWithStyle:feedbackStyle];
    [generator prepare];
    [generator impactOccurred];
}
