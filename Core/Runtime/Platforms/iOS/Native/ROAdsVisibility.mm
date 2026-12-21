#import <UIKit/UIKit.h>
#import <mach/mach_time.h>
#include <stdint.h>

typedef void (*ROAdsVisibilityCallback)(int64_t generation, int away, int64_t timestampMs);

// All observer state belongs to the main queue. No app-delegate replacement or
// swizzling: resign-active can just be Control Center, permission UI or an ad.
static id roAdsBackgroundObserver;
static id roAdsActiveObserver;
static ROAdsVisibilityCallback roAdsVisibilityCallback;
static int64_t roAdsVisibilityGeneration;
static bool roAdsVisibilityRetired;
static bool roAdsVisibilityArmed;
static bool roAdsVisibilityAway;

static int64_t ROAdsVisibilityNowMs() {
    mach_timebase_info_data_t timebase;
    mach_timebase_info(&timebase);
    // Continuous time includes suspension. Convert before narrowing so this
    // cannot overflow after a long system uptime.
    return (int64_t)((long double)mach_continuous_time() * timebase.numer /
                     timebase.denom / 1000000.0L);
}

static void ROAdsVisibilityOnMain(dispatch_block_t work) {
    if ([NSThread isMainThread]) work();
    else dispatch_async(dispatch_get_main_queue(), work);
}

static void ROAdsVisibilityRemoveObservers() {
    NSNotificationCenter *center = [NSNotificationCenter defaultCenter];
    if (roAdsBackgroundObserver) [center removeObserver:roAdsBackgroundObserver];
    if (roAdsActiveObserver) [center removeObserver:roAdsActiveObserver];
    roAdsBackgroundObserver = nil;
    roAdsActiveObserver = nil;
    roAdsVisibilityCallback = nullptr;
    roAdsVisibilityArmed = false;
    roAdsVisibilityAway = false;
}

static void ROAdsVisibilityNotify(int64_t generation, bool away, int64_t timestampMs) {
    ROAdsVisibilityOnMain(^{
        if (generation != roAdsVisibilityGeneration || roAdsVisibilityRetired ||
            !roAdsVisibilityCallback) return;
        UIApplicationState state = [UIApplication sharedApplication].applicationState;
        if (away) {
            if (state != UIApplicationStateBackground || !roAdsVisibilityArmed ||
                roAdsVisibilityAway) return;
            roAdsVisibilityAway = true;
        } else {
            if (state != UIApplicationStateActive) return;
            roAdsVisibilityArmed = true;
            if (!roAdsVisibilityAway) return;
            roAdsVisibilityAway = false;
        }
        roAdsVisibilityCallback(generation, away ? 1 : 0, timestampMs);
    });
}

extern "C" void ROAdsVisibilitySubscribe(ROAdsVisibilityCallback callback, int64_t generation) {
    ROAdsVisibilityOnMain(^{
        // A disposed or superseded subscription cannot install late.
        if (generation < roAdsVisibilityGeneration ||
            (generation == roAdsVisibilityGeneration && roAdsVisibilityRetired)) return;
        ROAdsVisibilityRemoveObservers();
        roAdsVisibilityGeneration = generation;
        roAdsVisibilityRetired = false;
        roAdsVisibilityCallback = callback;
        roAdsVisibilityArmed = [UIApplication sharedApplication].applicationState == UIApplicationStateActive;
        NSNotificationCenter *center = [NSNotificationCenter defaultCenter];
        roAdsBackgroundObserver = [center addObserverForName:UIApplicationDidEnterBackgroundNotification
            object:nil queue:nil usingBlock:^(__unused NSNotification *notification) {
                ROAdsVisibilityNotify(generation, true, ROAdsVisibilityNowMs());
            }];
        roAdsActiveObserver = [center addObserverForName:UIApplicationDidBecomeActiveNotification
            object:nil queue:nil usingBlock:^(__unused NSNotification *notification) {
                ROAdsVisibilityNotify(generation, false, ROAdsVisibilityNowMs());
            }];
        // Deliberately no initial event, even if installed while backgrounded.
    });
}

extern "C" void ROAdsVisibilityUnsubscribe(int64_t generation) {
    ROAdsVisibilityOnMain(^{
        if (generation < roAdsVisibilityGeneration) return;
        ROAdsVisibilityRemoveObservers();
        roAdsVisibilityGeneration = generation;
        roAdsVisibilityRetired = true;
    });
}
