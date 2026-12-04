#import "RANCreativeBackdrop.h"
#import "RANAdTheme.h"
#import "RANAdTextLabel.h"
#import "RANNativeAdStarRatingView.h"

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
    // The copy itself, placed inside the band; nil for a tone.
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

@implementation RANProtectionScrimView {
    CALayer *_protection;
    CGRect _attributionFrame;
    UILabel *_separator;
    CGFloat _textTop;
}

- (instancetype)init {
    self = [super init];
    if (self == nil) return nil;
    _protection = [CALayer layer];
    _protection.backgroundColor = [UIColor colorWithWhite:0 alpha:0.75].CGColor;
    [self.layer insertSublayer:_protection atIndex:0];
    _separator = [[UILabel alloc] init];
    _separator.text = @"·";
    _separator.textColor = [UIColor colorWithWhite:1 alpha:0.7];
    _separator.font = [UIFont systemFontOfSize:12];
    [self addSubview:_separator];
    return self;
}

- (CGFloat)textTop { return _textTop; }
- (CGRect)attributionFrame { return _attributionFrame; }

- (void)ran_measureWithWidthSpec:(RANMeasureSpec)widthSpec
                     heightSpec:(RANMeasureSpec)heightSpec {
    self.ran_measuredSize = CGSizeMake(
            widthSpec.mode == RANMeasureSpecUnspecified ? _panelSize.width : widthSpec.size,
            heightSpec.mode == RANMeasureSpecExactly ? heightSpec.size : _panelSize.height);
}

static BOOL RANScrimVisible(UIView *view) {
    return view != nil && !view.ran_gone && !view.hidden;
}

static void RANScrimPlace(UIView *view, CGRect frame) {
    if (view == nil) return;
    view.ran_measuredSize = frame.size;
    [view ran_layoutWithFrame:frame];
}

- (void)ran_layoutWithFrame:(CGRect)frame {
    self.frame = frame;
    CGFloat width = frame.size.width;
    CGFloat height = frame.size.height;
    CGFloat inset = height < 120 ? 8 : height < 200 ? 12 : 16;
    CGFloat blockWidth = MAX(1, width - 2 * inset);
    BOOL wide = blockWidth >= 480;
    BOOL hasIcon = _icon.image != nil;
    _icon.hidden = _icon.ran_gone = !hasIcon;
    CGFloat badgeWidth = _attribution != nil ? kRANAttributionWidth + 4 : 0;
    CGFloat iconSize = hasIcon ? (height < 200 ? 36 : 40) : 0;
    CGFloat ctaHeight = MAX(32, _callToAction.ran_minimumSize.height);
    ctaHeight = MIN(height < 120 ? 44 : kRANCTAHeight, ctaHeight);
    RANStyleCTA(_callToAction, ctaHeight);
    _callToAction.titleLabel.numberOfLines = 1;
    _callToAction.titleLabel.adjustsFontSizeToFitWidth = NO;
    _callToAction.titleLabel.lineBreakMode = NSLineBreakByTruncatingTail;
    _callToAction.contentEdgeInsets = UIEdgeInsetsMake(0, 24, 0, 24);
    CGFloat ctaWidth = wide ? MAX(112, ceil([_callToAction.titleLabel
            sizeThatFits:CGSizeMake(CGFLOAT_MAX, ctaHeight)].width) + 48) : MIN(kRANCTAMaxWidth, blockWidth);
    ctaWidth = wide ? RANHorizontalCTAWidth(ctaWidth, blockWidth,
            hasIcon ? iconSize + 12 : 0, 12) : MIN(kRANCTAMaxWidth, ctaWidth);
    CGFloat textLeft = inset + (hasIcon ? iconSize + 12 : 0);
    CGFloat textWidth = MAX(1, width - inset - textLeft - (wide ? ctaWidth + 12 : 0));
    for (RANAdTextLabel *text in @[ _headline ?: (id)NSNull.null,
            _advertiser ?: (id)NSNull.null, _body ?: (id)NSNull.null ]) {
        if (text == (id)NSNull.null) continue;
        text.ran_padding = UIEdgeInsetsZero;
        text.textAlignment = NSTextAlignmentLeft;
        text.ellipsizes = NO;
        text.marquee = NO;
        text.textColor = [UIColor colorWithWhite:1 alpha:text == _body ? 0.85 : text == _advertiser ? 0.7 : 1];
    }
    BOOL hasAdvertiser = _advertiser != nil && _advertiser.text.length > 0;
    BOOL hasRating = RANScrimVisible(_rating);
    CGFloat ratingWidth = hasRating ? ceil([_rating sizeThatFits:CGSizeMake(CGFLOAT_MAX, 24)].width) : 0;
    CGFloat advertiserWidth = MAX(1, textWidth - badgeWidth - (hasRating ? ratingWidth + 12 : 0));
    NSMutableArray *texts = [NSMutableArray array];
    for (id text in @[ _headline ?: (id)NSNull.null, _advertiser ?: (id)NSNull.null,
            _body ?: (id)NSNull.null ]) if (text != NSNull.null) [texts addObject:text];
    CGFloat ctaGap = 8;
    CGFloat textBudget = MAX(0, height - inset - MAX(inset, _minimumTextTop)
            - (wide ? 0 : ctaHeight + ctaGap));
    RANAllocateTextLinesKeepingFields(texts, textBudget, 32, ^CGFloat {
        for (RANAdTextLabel *text in texts) {
            CGFloat offered = text == _body ? blockWidth : text == _advertiser ? advertiserWidth : textWidth;
            [text ran_measureWithWidthSpec:RANMeasureSpecMake(RANMeasureSpecExactly, offered)
                    heightSpec:RANMeasureSpecMake(RANMeasureSpecUnspecified, 0)];
        }
        CGFloat meta = _advertiser.ran_gone ? (hasRating ? 16 : 0) : MAX(16, _advertiser.ran_measuredSize.height);
        CGFloat identity = MAX(iconSize, _headline.ran_measuredSize.height + (meta > 0 ? meta + 2 : 0));
        if (wide) identity = MAX(identity, ctaHeight);
        return identity + (_body.ran_gone ? 0 : _body.ran_measuredSize.height + 8);
    });
    hasAdvertiser = hasAdvertiser && !_advertiser.ran_gone;
    CGFloat headlineHeight = _headline.ran_measuredSize.height;
    CGFloat metaHeight = hasAdvertiser ? MAX(16, _advertiser.ran_measuredSize.height) : hasRating ? 16 : 0;
    CGFloat identityHeight = MAX(iconSize, headlineHeight + (metaHeight > 0 ? metaHeight + 2 : 0));
    if (wide) identityHeight = MAX(identityHeight, ctaHeight);
    CGFloat bodyHeight = _body.ran_gone ? 0 : _body.ran_measuredSize.height;
    CGFloat listingHeight = identityHeight + (bodyHeight > 0 ? bodyHeight + 8 : 0);
    ctaGap += MIN(4, MAX(0, textBudget - listingHeight));
    CGFloat fixedHeight = identityHeight + (wide ? 0 : ctaHeight + ctaGap);
    CGFloat blockHeight = fixedHeight + (bodyHeight > 0 ? bodyHeight + 8 : 0);
    CGFloat top = height - inset - blockHeight;
    _textTop = top;
    RANScrimPlace(_icon, CGRectMake(inset, top + (identityHeight - iconSize) / 2, iconSize, iconSize));
    CGFloat nameTop = top + (identityHeight - headlineHeight - (metaHeight > 0 ? metaHeight + 2 : 0)) / 2;
    RANScrimPlace(_headline, CGRectMake(textLeft, nameTop, textWidth, headlineHeight));
    CGFloat metaTop = nameTop + headlineHeight + 2;
    if (!hasAdvertiser) advertiserWidth = 0;
    _attributionFrame = CGRectMake(textLeft, metaTop + (metaHeight - kRANAttributionHeight) / 2, kRANAttributionWidth, kRANAttributionHeight);
    RANScrimPlace(_advertiser, CGRectMake(textLeft + badgeWidth, metaTop, advertiserWidth, metaHeight));
    _separator.hidden = !hasAdvertiser || !hasRating;
    _separator.frame = CGRectMake(textLeft + badgeWidth + advertiserWidth + 4, metaTop, 8, metaHeight);
    CGFloat ratingLeft = textLeft + badgeWidth + (hasAdvertiser ? advertiserWidth + 12 : 0);
    RANScrimPlace(_rating, CGRectMake(ratingLeft, metaTop, MIN(ratingWidth, MAX(0, textLeft + textWidth - ratingLeft)), metaHeight));
    if ([_rating isKindOfClass:RANAdTextLabel.class]) {
        ((RANAdTextLabel *)_rating).textColor = [UIColor colorWithWhite:1 alpha:0.7];
        ((RANAdTextLabel *)_rating).starsOnDark = YES;
        ((RANAdTextLabel *)_rating).starColor = [UIColor colorWithWhite:1 alpha:0.7];
    } else if ([_rating isKindOfClass:RANNativeAdStarRatingView.class]) {
        ((RANNativeAdStarRatingView *)_rating).textColor = [UIColor colorWithWhite:1 alpha:0.7];
        ((RANNativeAdStarRatingView *)_rating).starColor = [UIColor colorWithWhite:1 alpha:0.7];
    }
    RANScrimPlace(_body, CGRectMake(inset, top + identityHeight + 8, blockWidth, bodyHeight));
    RANScrimPlace(_callToAction, CGRectMake(wide ? width - inset - ctaWidth : (width - ctaWidth) / 2,
            wide ? top + (identityHeight - ctaHeight) / 2 : height - inset - ctaHeight, ctaWidth, ctaHeight));
    _callToAction.layer.cornerRadius = ctaHeight / 2;
    [CATransaction begin];
    [CATransaction setDisableActions:YES];
    CGFloat surfaceHeight = height + MAX(0, _bottomSurfaceInset);
    _protection.frame = CGRectMake(0, 0, width, surfaceHeight);
    [CATransaction commit];
}

@end