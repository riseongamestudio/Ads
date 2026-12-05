#import "RANNativeAdSurface.h"
#import "RANAdTheme.h"
#import "RANBaseAd.h"
#import "RANCreativeBackdrop.h"
#import <CoreText/CoreText.h>

@implementation RANNativeTextMeasure
+ (UIFont *)Font:(int)role size:(double)size {
    return [UIFont systemFontOfSize:size weight:role==NativeTextRole_Headline || role==NativeTextRole_Action ? UIFontWeightBold : UIFontWeightRegular];
}
+ (NSAttributedString *)Text:(NSString *)text role:(int)role size:(double)size {
    UIFont *font=[self Font:role size:size];
    NSMutableParagraphStyle *style=[NSMutableParagraphStyle new];
    style.minimumLineHeight=style.maximumLineHeight=font.lineHeight;
    style.lineBreakMode=NSLineBreakByTruncatingTail;
    return [[NSAttributedString alloc] initWithString:text ?: @"" attributes:@{NSFontAttributeName:font,NSParagraphStyleAttributeName:style}];
}
+ (NSString *)Ellipsis:(NSString *)text role:(int)role size:(double)size width:(double)width lines:(int)lines {
    if(text.length==0 || width<=0 || lines<=0) return @"";
    RANNativeTextMeasure *measure=[self new];int count=0;
    [measure Height:role size:size text:text width:width maxLines:0 lines:&count];
    if(count<=lines && (lines!=1 || [measure Width:role size:size text:text]<=width)) return text;
    if([measure Width:role size:size text:@"…"]>width) return @"";
    // Search composed-character boundaries so the last kept glyph is always whole.
    NSMutableArray<NSNumber *> *ends=[NSMutableArray arrayWithObject:@0];
    [text enumerateSubstringsInRange:NSMakeRange(0,text.length) options:NSStringEnumerationByComposedCharacterSequences usingBlock:^(NSString *s,NSRange range,NSRange enclosing,BOOL *stop){[ends addObject:@(NSMaxRange(range))];}];
    NSUInteger low=0,high=ends.count-1;
    while(low<high) {
        NSUInteger mid=(low+high+1)/2;
        NSString *candidate=[[text substringToIndex:ends[mid].unsignedIntegerValue] stringByAppendingString:@"…"];
        [measure Height:role size:size text:candidate width:width maxLines:0 lines:&count];
        if(count<=lines && (lines!=1 || [measure Width:role size:size text:candidate]<=width)) low=mid; else high=mid-1;
    }
    NSString *prefix=[[text substringToIndex:ends[low].unsignedIntegerValue] stringByTrimmingCharactersInSet:NSCharacterSet.whitespaceAndNewlineCharacterSet];
    return [prefix stringByAppendingString:@"…"];
}
- (double)Width:(int)role size:(double)size text:(NSString *)text {
    return [[self.class Text:text role:role size:size] size].width;
}
- (double)Height:(int)role size:(double)size text:(NSString *)text width:(double)width maxLines:(int)maxLines lines:(int *)lines {
    *lines=0;
    if(text.length==0 || width<=0 || size<=0) return 0;
    CTTypesetterRef setter=CTTypesetterCreateWithAttributedString((__bridge CFAttributedStringRef)[self.class Text:text role:role size:size]);
    CFIndex start=0;
    while(start<(CFIndex)text.length) {
        CFIndex length=CTTypesetterSuggestLineBreak(setter,start,width);
        if(length<=0) length=1;
        start+=length; ++*lines;
    }
    if([text hasSuffix:@"\n"]) ++*lines;
    CFRelease(setter);
    return (maxLines>0 ? MIN(maxLines,*lines) : *lines)*[self.class Font:role size:size].lineHeight;
}
@end

static UIColor *Color(uint32_t argb) {
    return [UIColor colorWithRed:((argb>>16)&255)/255.0 green:((argb>>8)&255)/255.0 blue:(argb&255)/255.0 alpha:(argb>>24)/255.0];
}
static CGRect ViewRect(NativeRect r,double x,double y) { return CGRectMake(r.X-x,r.Y-y,r.W,r.H); }
static UIImage *Picture(GADNativeAd *ad) {
    for(GADNativeAdImage *image in ad.images) if(image.image) return image.image;
    return ad.mediaContent.mainImage;
}
static double Aspect(UIImage *image) { return image.size.height>0 ? image.size.width/image.size.height : 0; }

@implementation RANNativeAdSurface {
    GADNativeAd *_ad;
    UIView *_frame,*_veil,*_tab;
    UIImageView *_picture,*_icon;
    GADMediaView *_video;
    RANCreativeBackdrop *_blur;
    UIImage *_blurImage;
    UILabel *_headline,*_advertiser,*_body,*_action,*_badge,*_returnText;
    UIImageView *_appIcon;
    GADAdChoicesView *_choices;
    CAShapeLayer *_glyph,*_chevron;
    CAShapeLayer *_spinner;
    int64_t _remaining;
}
+ (NativeLayoutInput *)Input:(GADNativeAd *)ad form:(int)form width:(double)width height:(double)height {
    NativeLayoutInput *i=[NativeLayoutInput new]; i->Form=form; i->Width=width; i->Height=height;
    i->Headline=ad.headline ?: @""; i->Advertiser=ad.advertiser ?: @""; i->Body=ad.body ?: @""; i->Action=ad.callToAction ?: @"";
    i->Video=ad.mediaContent.hasVideoContent; i->MediaAspect=i->Video ? ad.mediaContent.aspectRatio : Aspect(Picture(ad));
    i->IconAspect=Aspect(ad.icon.image); return i;
}
- (UILabel *)label:(NSString *)text {
    UILabel *view=[UILabel new];view.text=text;view.numberOfLines=0;
    view.lineBreakMode=NSLineBreakByTruncatingTail;[_frame addSubview:view];return view;
}
- (instancetype)initWithAd:(GADNativeAd *)ad input:(NativeLayoutInput *)input {
    if(!(self=[super initWithFrame:CGRectZero])) return nil;
    _ad=ad;_input=input;self.clipsToBounds=NO;
    _adView=[RANNativeAdView new];_adView.clipsToBounds=NO;[self addSubview:_adView];
    _frame=[UIView new];_frame.clipsToBounds=YES;[_adView addSubview:_frame];
    _picture=[UIImageView new];_picture.contentMode=UIViewContentModeScaleAspectFit;[_frame addSubview:_picture];
    _video=[GADMediaView new];_video.contentMode=UIViewContentModeScaleAspectFit;[_frame addSubview:_video];
    _veil=[UIView new];_veil.backgroundColor=[UIColor colorWithWhite:0 alpha:.6];[_frame addSubview:_veil];
    _icon=[[UIImageView alloc] initWithImage:ad.icon.image];_icon.contentMode=UIViewContentModeScaleAspectFit;[_frame addSubview:_icon];
    _headline=[self label:input->Headline];_advertiser=[self label:input->Advertiser];_body=[self label:input->Body];_action=[self label:input->Action];
    _action.textAlignment=NSTextAlignmentCenter;_action.backgroundColor=Color(RANThemePrimary());_action.textColor=UIColor.whiteColor;_action.clipsToBounds=YES;
    _badge=[self label:@"Ad"];_badge.font=[UIFont systemFontOfSize:11];_badge.textAlignment=NSTextAlignmentCenter;
    _badge.backgroundColor=Color(kRANThemeAttribution);_badge.textColor=UIColor.whiteColor;RANShapeBadge(_badge);
    _choices=[RANAdChoicesReserve new];((RANAdChoicesReserve *)_choices).hugsCorner=YES;[_frame addSubview:_choices];_adView.adChoicesView=_choices;
    _tab=[UIView new];_tab.layer.cornerRadius=6;[_adView addSubview:_tab];
    _control=[UIButton buttonWithType:UIButtonTypeCustom];_control.titleLabel.font=[UIFont systemFontOfSize:kRANTimerDigit];
    _control.backgroundColor=Color(kRANControlDisc);[_control setTitleColor:UIColor.whiteColor forState:UIControlStateNormal];[_adView addSubview:_control];
    _glyph=[CAShapeLayer layer];[_control.layer addSublayer:_glyph];
    _returnPill=[UIButton buttonWithType:UIButtonTypeCustom];_returnPill.layer.cornerRadius=24;
    _returnPill.layer.maskedCorners=kCALayerMinXMinYCorner|kCALayerMinXMaxYCorner;[_adView addSubview:_returnPill];
    _returnText=[UILabel new];_returnText.font=[UIFont systemFontOfSize:14];
    _returnText.numberOfLines=1;_returnText.lineBreakMode=NSLineBreakByTruncatingTail;
    NSString *name=[NSBundle.mainBundle objectForInfoDictionaryKey:@"CFBundleDisplayName"] ?: [NSBundle.mainBundle objectForInfoDictionaryKey:@"CFBundleName"] ?: @"App";
    _returnText.text=[name stringByAppendingString:@"   Continue to app"];[_returnPill addSubview:_returnText];
    NSDictionary *icons=[NSBundle.mainBundle objectForInfoDictionaryKey:@"CFBundleIcons"];
    NSString *file=[icons[@"CFBundlePrimaryIcon"][@"CFBundleIconFiles"] lastObject];
    _appIcon=[[UIImageView alloc] initWithImage:file ? [UIImage imageNamed:file] : nil];_appIcon.contentMode=UIViewContentModeScaleAspectFit;[_returnPill addSubview:_appIcon];
    // The app icon wears the corners iOS gives every app icon.
    _appIcon.layer.cornerRadius=kRANAppIconCorner;_appIcon.layer.cornerCurve=kCACornerCurveContinuous;_appIcon.clipsToBounds=YES;
    _chevron=[CAShapeLayer layer];[_returnPill.layer addSublayer:_chevron];
    _spinner=[CAShapeLayer layer];[_returnPill.layer addSublayer:_spinner];
    UIBezierPath *arc=[UIBezierPath bezierPathWithArcCenter:CGPointMake(10,10) radius:7 startAngle:0 endAngle:M_PI*1.5 clockwise:YES];
    _spinner.path=arc.CGPath;_spinner.fillColor=UIColor.clearColor.CGColor;_spinner.lineWidth=2;
    CABasicAnimation *spin=[CABasicAnimation animationWithKeyPath:@"transform.rotation.z"];spin.fromValue=@0;spin.toValue=@(M_PI*2);spin.duration=1;spin.repeatCount=HUGE_VALF;[_spinner addAnimation:spin forKey:@"spin"];
    input->ReturnWidth=[_returnText.text sizeWithAttributes:@{NSFontAttributeName:_returnText.font}].width+82;
    for(UIImageView *image in @[_picture,_icon,_appIcon]) {
        image.layer.magnificationFilter=kCAFilterLinear;image.layer.minificationFilter=kCAFilterTrilinear;
        image.layer.minificationFilterBias=0;
    }
    _adView.headlineView=_headline;_adView.advertiserView=_advertiser;_adView.bodyView=_body;_adView.callToActionView=_action;_adView.iconView=_icon;
    [self applyLayout];_adView.nativeAd=ad;return self;
}
- (void)place:(UIView *)view rect:(NativeRect)rect visible:(BOOL)visible origin:(NativeRect)origin {
    view.hidden=!visible;view.frame=ViewRect(rect,origin.X,origin.Y);
}
- (void)label:(UILabel *)view role:(int)role rect:(NativeRect)rect visible:(BOOL)visible size:(double)size lines:(int)lines text:(NSString *)text {
    view.attributedText=[RANNativeTextMeasure Text:[RANNativeTextMeasure Ellipsis:text role:role size:size width:rect.W lines:lines] role:role size:size];view.numberOfLines=MAX(1,lines);
    view.textColor=_result->Veil ? UIColor.whiteColor : Color(role==NativeTextRole_Headline ? RANThemeInk() : RANThemeGrey());
    view.textAlignment=_result->ListingStyle==NativeListingStyle_Column ? NSTextAlignmentCenter : NSTextAlignmentLeft;
    [self place:view rect:rect visible:visible origin:_result->Frame];
}
- (void)applyLayout {
    _result=[RANNativeLayout Layout:_input measure:[RANNativeTextMeasure new]];
    NativeLayoutResult *r=_result;_top=r->HasTab ? MIN(r->Frame.Y,r->Tab.Y) : 0;
    self.hidden=!r->Renderable;_adView.frame=CGRectMake(0,0,_input->Width,_input->Height-_top);
    _frame.frame=ViewRect(r->Frame,0,_top);_frame.layer.cornerRadius=r->Radius;_frame.backgroundColor=Color(RANThemeSurface());
    UIImage *image=r->CreativeKind==NativeCreative_Icon ? _ad.icon.image : Picture(_ad);
    if(_blur==nil || image!=_blurImage) { [_blur removeFromSuperlayer];_blurImage=image;_blur=[[RANCreativeBackdrop alloc] initWithPicture:image];[_frame.layer insertSublayer:_blur atIndex:0]; }
    _blur.hidden=!r->HasMedia;[_blur ran_placeInBand:ViewRect(r->Media,r->Frame.X,r->Frame.Y) creative:CGRectZero];
    BOOL video=_input->Video && r->CreativeKind==NativeCreative_Media && r->HasMedia;
    _adView.imageView=r->CreativeKind==NativeCreative_Media && !video ? _picture : nil;
    _picture.image=image;[self place:_picture rect:r->Creative visible:r->HasMedia && !video origin:r->Frame];
    [self place:_video rect:r->Creative visible:video origin:r->Frame];
    if(video) { _video.mediaContent=_ad.mediaContent;_adView.mediaView=_video; } else _adView.mediaView=nil;
    [self place:_veil rect:r->Frame visible:r->Veil origin:r->Frame];
    [self place:_icon rect:r->Icon visible:r->HasIcon origin:r->Frame];_icon.layer.cornerRadius=r->Icon.W*.22;_icon.clipsToBounds=YES;
    [self label:_headline role:NativeTextRole_Headline rect:r->Headline visible:r->HasHeadline size:r->HeadlineSize lines:r->HeadlineLines text:_input->Headline];
    [self label:_advertiser role:NativeTextRole_Advertiser rect:r->Advertiser visible:r->HasAdvertiser size:r->AdvertiserSize lines:1 text:_input->Advertiser];
    [self label:_body role:NativeTextRole_Body rect:r->Body visible:r->HasBody size:r->BodySize lines:r->BodyLines text:_input->Body];
    [self place:_action rect:r->Action visible:r->HasAction origin:r->Frame];_action.layer.cornerRadius=r->Action.H/2;
    _action.font=[RANNativeTextMeasure Font:NativeTextRole_Action size:r->ActionSize];_action.numberOfLines=1;
    _action.text=[RANNativeTextMeasure Ellipsis:_input->Action role:NativeTextRole_Action size:r->ActionSize width:r->Action.W lines:1];
    [self place:_badge rect:r->Badge visible:YES origin:r->Frame];[self place:_choices rect:r->Choices visible:YES origin:r->Frame];
    NativeRect origin={0,_top,0,0};
    [self place:_tab rect:r->Tab visible:r->HasTab origin:origin];_tab.backgroundColor=Color(RANThemeSurface());
    [self place:_control rect:r->Control visible:r->HasControl origin:origin];
    BOOL timer=_input->Control==NativeControl_Timer;
    _control.layer.cornerRadius=r->Control.W/2;
    [self countdown:_remaining];
    CGFloat c=r->Control.W/2;
    UIBezierPath *path=[UIBezierPath bezierPath];
    if(timer) [path addArcWithCenter:CGPointMake(c,c) radius:kRANTimerRing startAngle:-M_PI_2 endAngle:M_PI clockwise:YES];
    else {
        [path moveToPoint:CGPointMake(c-kRANCloseArm,c-kRANCloseArm)];[path addLineToPoint:CGPointMake(c+kRANCloseArm,c+kRANCloseArm)];
        [path moveToPoint:CGPointMake(c+kRANCloseArm,c-kRANCloseArm)];[path addLineToPoint:CGPointMake(c-kRANCloseArm,c+kRANCloseArm)];
    }
    _glyph.path=path.CGPath;_glyph.strokeColor=UIColor.whiteColor.CGColor;_glyph.fillColor=UIColor.clearColor.CGColor;_glyph.lineWidth=kRANControlStroke;_glyph.lineCap=kCALineCapRound;
    [self place:_returnPill rect:r->ReturnPill visible:r->HasReturnPill origin:origin];_returnPill.backgroundColor=Color(RANThemeSurface());
    double rightInset=_input->InsetRight;
    _appIcon.frame=CGRectMake(12,11,26,26);_returnText.frame=CGRectMake(46,0,MAX(0,r->ReturnPill.W-rightInset-82),48);_returnText.textColor=Color(RANThemeInk());
    double x=r->ReturnPill.W-rightInset-24;
    UIBezierPath *chevron=[UIBezierPath bezierPath];[chevron moveToPoint:CGPointMake(x-4,18)];[chevron addLineToPoint:CGPointMake(x+2,24)];[chevron addLineToPoint:CGPointMake(x-4,30)];
    _chevron.path=chevron.CGPath;_chevron.strokeColor=Color(RANThemeInk()).CGColor;_chevron.fillColor=UIColor.clearColor.CGColor;_chevron.lineWidth=2;_chevron.hidden=timer;
    _spinner.frame=CGRectMake(x-10,14,20,20);_spinner.hidden=!timer;_spinner.strokeColor=Color(RANThemeInk()).CGColor;
}
// The digit belongs to the timer; the close it turns into keeps a bare cross.
// Kept across layouts, so a relayout never flashes a stale digit.
- (void)countdown:(int64_t)remaining {
    _remaining=remaining;
    NSString *digit=_input->Control==NativeControl_Timer ? [NSString stringWithFormat:@"%ld",(long)ceil(remaining/1000.0)] : @"";
    [_control setTitle:digit forState:UIControlStateNormal];
}
- (void)releaseContent { _adView.nativeAd=nil;[self removeFromSuperview]; }
@end
