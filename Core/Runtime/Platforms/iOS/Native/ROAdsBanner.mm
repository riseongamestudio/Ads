#import <UIKit/UIKit.h>
#import "UnityInterface.h"

extern "C" float ROAdsViewWidth() {
    return UnityGetGLView().bounds.size.width;
}
extern "C" float ROAdsScreenScale() {
    return UIScreen.mainScreen.scale;
}