#import "RANCreativeBackdrop.h"
#import "RANAdTheme.h"

static const CGFloat kRANSampleLongSide = 48;
static const int kRANBlurRadius = 2;
static const int kRANBlurPasses = 3;

// One box pass along lines of `length` pixels `step` apart, lines `lineStep`
// apart; edges clamp. Four bytes a pixel, each channel on its own.
static void RANBoxBlur(
        const uint8_t *from
      , uint8_t *to
      , int length
      , int lines
      , int step
      , int lineStep) {
    int span = 2 * kRANBlurRadius + 1;
    for (int line = 0; line < lines; ++line) {
        int start = line * lineStep;
        for (int i = 0; i < length; ++i) {
            int sums[4] = { 0, 0, 0, 0 };
            for (int k = -kRANBlurRadius; k <= kRANBlurRadius; ++k) {
                int at = MIN(length - 1, MAX(0, i + k));
                const uint8_t *pixel = from + 4 * (start + at * step);
                for (int c = 0; c < 4; ++c) sums[c] += pixel[c];
            }
            uint8_t *out = to + 4 * (start + i * step);
            for (int c = 0; c < 4; ++c) out[c] = (uint8_t)(sums[c] / span);
        }
    }
}

static CGImageRef RANCreateBlurredCopy(UIImage *picture) CF_RETURNS_RETAINED {
    CGSize size = picture.size;
    if (size.width <= 0 || size.height <= 0) return NULL;

    CGFloat scale = kRANSampleLongSide / MAX(size.width, size.height);
    int width = MAX(1, (int)lround(size.width * scale));
    int height = MAX(1, (int)lround(size.height * scale));
    CGColorSpaceRef space = CGColorSpaceCreateDeviceRGB();
    CGContextRef context = CGBitmapContextCreate(
            NULL, width, height, 8, 4 * width, space
          , kCGImageAlphaPremultipliedLast | kCGBitmapByteOrder32Big);
    CGColorSpaceRelease(space);
    if (context == NULL) return NULL;

    UIGraphicsPushContext(context);
    CGContextTranslateCTM(context, 0, height);
    CGContextScaleCTM(context, 1, -1);
    [picture drawInRect:CGRectMake(0, 0, width, height)];
    UIGraphicsPopContext();

    uint8_t *pixels = (uint8_t *)CGBitmapContextGetData(context);
    uint8_t *scratch = (uint8_t *)malloc((size_t)(4 * width * height));
    if (pixels != NULL && scratch != NULL) {
        for (int pass = 0; pass < kRANBlurPasses; ++pass) {
            RANBoxBlur(pixels, scratch, width, height, 1, width);
            RANBoxBlur(scratch, pixels, height, width, width, 1);
        }
    }
    free(scratch);
    CGImageRef blurred = CGBitmapContextCreateImage(context);
    CGContextRelease(context);
    return blurred;
}

@implementation RANCreativeBackdrop {
    // The copy itself, placed inside the band; nil for a tone or a video.
    CALayer *_copy;
}

- (instancetype)initWithPicture:(UIImage *)picture {
    self = [super init];
    if (self == nil) return nil;

    self.masksToBounds = YES;
    CGImageRef blurred = picture != nil ? RANCreateBlurredCopy(picture) : NULL;
    if (blurred == NULL) {
        CGFloat tone = RANThemeIsDark() ? 0x1F / 255.0 : 0;
        self.backgroundColor = RANThemeIsDark()
                ? [UIColor colorWithRed:tone green:tone blue:tone alpha:1].CGColor
                : [UIColor colorWithRed:0xE9 / 255.0
                                  green:0xEE / 255.0
                                   blue:0xF6 / 255.0
                                  alpha:1].CGColor;
        return self;
    }
    _copy = [CALayer layer];
    _copy.contents = (__bridge id)blurred;
    _copy.bounds = CGRectMake(0, 0, CGImageGetWidth(blurred), CGImageGetHeight(blurred));
    CGImageRelease(blurred);
    _copy.contentsGravity = kCAGravityResize;
    _copy.minificationFilter = kCAFilterLinear;
    _copy.magnificationFilter = kCAFilterLinear;
    // Placed by the layout, never animated into place.
    _copy.actions = @{ @"position": [NSNull null], @"bounds": [NSNull null], @"transform": [NSNull null] };
    [self addSublayer:_copy];
    return self;
}

- (instancetype)initForVideo {
    self = [super init];
    if (self == nil) return nil;

    self.masksToBounds = YES;
    self.backgroundColor = UIColor.blackColor.CGColor;
    return self;
}

- (void)ran_placeInBand:(CGRect)band creative:(CGRect)creative {
    self.frame = band;
    if (_copy == nil) return;

    // Centred on the picture fitted in the creative's view, no smaller than
    // it, and large enough to cover the band all round.
    CGSize image = _copy.bounds.size;
    CGRect around = CGRectIsEmpty(creative)
            ? CGRectMake(0, 0, band.size.width, band.size.height)
            : CGRectOffset(creative, -band.origin.x, -band.origin.y);
    CGFloat centreX = CGRectGetMidX(around);
    CGFloat centreY = CGRectGetMidY(around);
    CGFloat scale = 2 * MAX(
            MAX(centreX, band.size.width - centreX) / image.width
          , MAX(centreY, band.size.height - centreY) / image.height);
    if (!CGRectIsEmpty(creative)) {
        scale = MAX(scale, MIN(around.size.width / image.width
                             , around.size.height / image.height));
    }
    _copy.position = CGPointMake(centreX, centreY);
    _copy.transform = CATransform3DMakeScale(scale, scale, 1);
}

// Placed by the layout, never animated into place.
- (id<CAAction>)actionForKey:(NSString *)event {
    return (id<CAAction>)[NSNull null];
}

@end