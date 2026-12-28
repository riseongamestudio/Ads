package com.riseon.ads.admobnative;

import android.content.Context;
import android.graphics.*;
import android.graphics.drawable.Drawable;
import android.graphics.drawable.GradientDrawable;
import android.text.TextUtils;
import android.util.TypedValue;
import android.view.Gravity;
import android.view.View;
import android.widget.*;
import com.google.android.gms.ads.MediaContent;
import com.google.android.gms.ads.nativead.*;
import static com.riseon.ads.admobnative.NativeLayout.*;

// All ad forms use this view. Geometry is exclusively NativeLayout's output.
final class NativeAdSurface extends FrameLayout {
    final NativeLayoutInput input;
    NativeLayoutResult result;
    final NativeAdView adView;
    private final NativeAd ad;
    private final float density;
    private final FrameLayout frame;
    private final View blur, veil;
    private final ImageView picture, icon;
    private final MediaView video;
    private static final String WAY_OUT = "   Continue to app";
    private final String appName;
    private final TextView headline, advertiser, body, action, badge, control, returnPill;
    private final AdChoicesView choices;
    private CreativeBackdrop backdrop;
    private Drawable backdropSource;
    private final Drawable mediaImage, iconImage;
    private boolean clicked;
    private long remaining;

    NativeAdSurface(Context context, NativeAd ad, NativeLayoutInput input) {
        super(context);
        this.ad = ad;
        this.input = input;
        density = getResources().getDisplayMetrics().density;
        mediaImage = FindImage(ad);
        iconImage = ad.getIcon() == null ? null : ad.getIcon().getDrawable();
        setClipChildren(false);
        adView = new NativeAdView(context);
        adView.setClipChildren(false);
        addView(adView, new LayoutParams(-1, -1));
        frame = new FrameLayout(context);
        adView.addView(frame);
        blur = new View(context);
        backdrop = new CreativeBackdrop(context, mediaImage);
        blur.setBackground(backdrop);
        frame.addView(blur);
        picture = new ImageView(context);
        picture.setScaleType(ImageView.ScaleType.FIT_CENTER);
        frame.addView(picture);
        video = new MediaView(context);
        video.setImageScaleType(ImageView.ScaleType.FIT_CENTER);
        frame.addView(video);
        veil = new View(context);
        veil.setBackgroundColor(0x99000000);
        frame.addView(veil);
        icon = new ImageView(context);
        Filter(iconImage);
        icon.setImageDrawable(iconImage);
        icon.setScaleType(ImageView.ScaleType.FIT_CENTER);
        AdTheme.ShapeIcon(icon);
        frame.addView(icon);
        headline = Text(input.Headline); advertiser = Text(input.Advertiser);
        body = Text(input.Body); action = Text(input.Action);
        action.setGravity(Gravity.CENTER);
        action.setBackground(Shape(AdTheme.Primary(context), 24));
        action.setTextColor(Color.WHITE);
        badge = Text("Ad"); badge.setGravity(Gravity.CENTER);
        badge.setTextSize(TypedValue.COMPLEX_UNIT_DIP, 11);
        badge.setTextColor(Color.WHITE); badge.setBackgroundColor(AdTheme.ATTRIBUTION);
        choices = new AdChoicesView(context); frame.addView(choices);
        adView.setAdChoicesView(choices);
        control = new TextView(context); control.setGravity(Gravity.CENTER);
        control.setIncludeFontPadding(false); control.setTextSize(AdTheme.TIMER_DIGIT_SP);
        control.setTextColor(Color.WHITE); addView(control);
        returnPill = new TextView(context); returnPill.setGravity(Gravity.CENTER);
        appName = getContext().getApplicationInfo().loadLabel(getContext().getPackageManager()).toString();
        returnPill.setText(appName + WAY_OUT);
        returnPill.setTypeface(NativeTextMeasure.Font(NativeTextRole.Advertiser));
        returnPill.setSingleLine(true);
        returnPill.setEllipsize(TextUtils.TruncateAt.END);
        android.graphics.drawable.Drawable appIcon=getContext().getApplicationInfo().loadIcon(getContext().getPackageManager());
        int side=Math.round(26*density);appIcon.setBounds(0,0,side,side);
        returnPill.setCompoundDrawables(appIcon,null,null,null);returnPill.setCompoundDrawablePadding(Math.round(8*density));
        returnPill.setTextColor(AdTheme.Ink(context)); returnPill.setTextSize(14);
        GradientDrawable pill = Shape(AdTheme.Surface(context), 0);
        float r = 24 * density;
        pill.setCornerRadii(new float[] {r,r,0,0,0,0,r,r}); returnPill.setBackground(pill);
        addView(returnPill);
        adView.setHeadlineView(headline); adView.setAdvertiserView(advertiser);
        adView.setBodyView(body); adView.setCallToActionView(action); adView.setIconView(icon);
        // 12 padding + 26 icon + 8 gap + text + 8 gap + 20 glyph + 12 padding, and the pixel Place may round away.
        input.ReturnWidth=(Math.ceil(returnPill.getPaint().measureText(appName + WAY_OUT))+1
                +2*Math.round(12*density)+side+Math.round(20*density)+2*returnPill.getCompoundDrawablePadding())/density;
        Apply();
        adView.setNativeAd(ad);
    }

    static NativeLayoutInput Input(NativeAd ad, int form, double width, double height) {
        NativeLayoutInput i = new NativeLayoutInput();
        i.Form = form; i.Width = width; i.Height = height;
        i.Headline = ad.getHeadline(); i.Advertiser = ad.getAdvertiser();
        i.Body = ad.getBody(); i.Action = ad.getCallToAction();
        MediaContent media = ad.getMediaContent();
        i.Video = media != null && media.hasVideoContent();
        i.MediaAspect = i.Video ? media.getAspectRatio() : Aspect(FindImage(ad));
        i.IconAspect = Aspect(ad.getIcon() == null ? null : ad.getIcon().getDrawable());
        return i;
    }

    static Drawable FindImage(NativeAd ad) {
        if (ad.getImages() != null) for (NativeAd.Image image : ad.getImages())
            if (image != null && image.getDrawable() != null) return image.getDrawable();
        return ad.getMediaContent() == null ? null : ad.getMediaContent().getMainImage();
    }

    private static void Filter(Drawable image) {
        if (image instanceof android.graphics.drawable.BitmapDrawable) {
            android.graphics.drawable.BitmapDrawable bitmap = (android.graphics.drawable.BitmapDrawable) image;
            bitmap.setFilterBitmap(true); bitmap.setDither(true); bitmap.getBitmap().setHasMipMap(true);
        }
    }

    private static double Aspect(Drawable image) {
        return image != null && image.getIntrinsicWidth() > 0 && image.getIntrinsicHeight() > 0
                ? image.getIntrinsicWidth() / (double) image.getIntrinsicHeight() : 0;
    }

    private TextView Text(String value) {
        TextView view = new TextView(getContext()); view.setText(value);
        view.setPadding(0,0,0,0); view.setIncludeFontPadding(false);
        view.setEllipsize(TextUtils.TruncateAt.END); frame.addView(view); return view;
    }

    private GradientDrawable Shape(int color, double radius) {
        GradientDrawable shape = new GradientDrawable(); shape.setColor(color);
        shape.setCornerRadius((float) radius * density); return shape;
    }

    void Apply() {
        result = NativeLayout.Layout(input, new NativeTextMeasure(getContext()));
        setVisibility(result.Renderable ? VISIBLE : INVISIBLE);
        // GMA draws its mark in its own top-right overlay, even with a registered Choices view.
        // Move that overlay to Choices; cancel the padding on our frame so every asset keeps its rect.
        int markTop = Math.max(0, (int) Math.round(result.Choices.Y * density));
        int markRight = Math.max(0, (int) Math.round((input.Width - result.Choices.Right()) * density));
        adView.setPadding(0, markTop, markRight, 0); adView.setClipToPadding(false);
        Place(frame, result.Frame, true, 0, markTop / (double) density);
        frame.setBackground(Shape(AdTheme.Surface(getContext()), result.Radius));
        RoundedSurface.Apply(frame, (float) result.Radius * density, 0);
        Place(blur, result.Media, result.HasMedia, result.Frame.X, result.Frame.Y);
        Drawable selected = result.CreativeKind == NativeCreative.Icon ? iconImage : mediaImage;
        Filter(selected);
        picture.setImageDrawable(selected);
        // The blurred band uses the same selected creative, including an icon stand-in.
        if(backdropSource!=selected) { backdropSource=selected;backdrop=new CreativeBackdrop(getContext(),selected);blur.setBackground(backdrop); }
        backdrop.SetBand(0,0,(int)Math.round(result.Media.W*density),(int)Math.round(result.Media.H*density));
        boolean movie = input.Video && result.CreativeKind == NativeCreative.Media && result.HasMedia;
        adView.setImageView(result.CreativeKind == NativeCreative.Media && !movie ? picture : null);
        Place(picture, result.Creative, result.HasMedia && !movie, result.Frame.X, result.Frame.Y);
        Place(video, result.Creative, movie, result.Frame.X, result.Frame.Y);
        if (movie) { video.setMediaContent(ad.getMediaContent()); adView.setMediaView(video); }
        else adView.setMediaView(null);
        Place(veil, result.Frame, result.Veil, result.Frame.X, result.Frame.Y);
        Place(icon, result.Icon, result.HasIcon, result.Frame.X, result.Frame.Y);
        Label(headline, NativeTextRole.Headline, result.Headline, result.HasHeadline, result.HeadlineSize, result.HeadlineLines, result.HeadlineScroll);
        Label(advertiser, NativeTextRole.Advertiser, result.Advertiser, result.HasAdvertiser, result.AdvertiserSize, 1, false);
        Label(body, NativeTextRole.Body, result.Body, result.HasBody, result.BodySize, result.BodyLines, false);
        Label(action, NativeTextRole.Action, result.Action, result.HasAction, result.ActionSize, 1, result.ActionScroll);
        // A scrolling CTA runs its words inside its rounded ends.
        int pad = result.ActionScroll ? (int) Math.round(NativeLayout.ActionPaddingMin * density) : 0;
        action.setPadding(pad, 0, pad, 0);
        action.setGravity(result.ActionScroll ? Gravity.CENTER_VERTICAL | Gravity.START : Gravity.CENTER);
        Place(badge, result.Badge, true, result.Frame.X, result.Frame.Y);
        // Marks and the control may be shrunk on a short panel; their drawing keeps its proportions.
        badge.setTextSize(TypedValue.COMPLEX_UNIT_DIP, (float) (11 * result.Badge.H / NativeLayout.MarkHeight));
        if (result.HasControl) control.setTextSize(TypedValue.COMPLEX_UNIT_SP, (float) (AdTheme.TIMER_DIGIT_SP * result.Control.W / NativeLayout.Disc));
        Place(choices, result.Choices, true, result.Frame.X, result.Frame.Y);
        Place(control, result.Control, result.HasControl, 0, 0);
        boolean timer = input.Control == NativeControl.Timer;
        Countdown(remaining);
        control.setBackground(new VectorControl(timer));
        returnPill.setPadding(Math.round(12*density),0,(int)Math.round((input.InsetRight+12)*density),0);
        returnPill.setText(ReturnLine(input.ReturnWidth + input.InsetRight - result.ReturnPill.W));
        Place(returnPill, result.ReturnPill, result.HasReturnPill, 0, 0);
        Drawable chevron=new VectorChevron(getContext(),timer);
        int edge=Math.round(20*density);chevron.setBounds(0,0,edge,edge);
        returnPill.setCompoundDrawables(returnPill.getCompoundDrawables()[0],null,chevron,null);
        requestLayout();
    }

    // A bar narrower than its line shortens the game's name, never the way out.
    private String ReturnLine(double missing) {
        // The widths are sums of fractions, equal but for their last digits.
        if (missing < .01) return appName + WAY_OUT;
        float room = (float) (returnPill.getPaint().measureText(appName) - missing * density);
        String name = room <= 0 ? "" : TextUtils.ellipsize(appName, returnPill.getPaint(), room, TextUtils.TruncateAt.END).toString();
        return name.isEmpty() ? WAY_OUT.trim() : name + WAY_OUT;
    }

    private void Label(TextView view, int role, NativeRect rect, boolean visible, double size, int lines, boolean scroll) {
        NativeTextMeasure.Configure(view, role, size);
        // A line narrower than its words scrolls them in a marquee, as AdMob forbids cutting them short.
        view.setSingleLine(scroll);
        view.setMaxLines(Math.max(1, lines));
        view.setEllipsize(scroll ? TextUtils.TruncateAt.MARQUEE : TextUtils.TruncateAt.END);
        view.setMarqueeRepeatLimit(-1);
        view.setSelected(scroll);
        if (role != NativeTextRole.Action) {
            view.setTextColor(result.Veil ? Color.WHITE : role == NativeTextRole.Headline ? AdTheme.Ink(getContext()) : AdTheme.Grey(getContext()));
            view.setGravity(Gravity.TOP | (result.ListingStyle == NativeListingStyle.Column ? Gravity.CENTER_HORIZONTAL : Gravity.LEFT));
        }
        Place(view, rect, visible, result.Frame.X, result.Frame.Y);
    }

    private void Place(View view, NativeRect rect, boolean visible, double ox, double oy) {
        view.setVisibility(visible ? VISIBLE : GONE);
        int left = (int) Math.round((rect.X - ox) * density), y = (int) Math.round((rect.Y - oy) * density);
        LayoutParams p = new LayoutParams(Math.max(0, (int) Math.round((rect.Right() - ox) * density) - left),
                Math.max(0, (int) Math.round((rect.Bottom() - oy) * density) - y));
        p.leftMargin = left; p.topMargin = y; view.setLayoutParams(p);
    }

    int HeightPx() { return (int) Math.ceil(input.Height * density); }
    // The digit belongs to the timer; the close it turns into keeps a bare cross.
    // Kept across Apply, so a relayout never flashes a stale digit.
    void Countdown(long remaining) {
        this.remaining = remaining;
        control.setText(input.Control == NativeControl.Timer ? String.valueOf((int) Math.ceil(remaining / 1000.0)) : "");
    }
    TextView ControlView() { return control; }
    void RedirectClose(Runnable arm) {
        control.setOnClickListener(null);control.setClickable(false);
        control.setOnTouchListener((view,event)->{ if(input.Control==NativeControl.Close && event.getActionMasked()==android.view.MotionEvent.ACTION_DOWN) arm.run();return false; });
        returnPill.setOnClickListener(null);returnPill.setClickable(false);
        returnPill.setOnTouchListener((view,event)->{ if(input.Control==NativeControl.Close && event.getActionMasked()==android.view.MotionEvent.ACTION_DOWN) arm.run();return false; });
    }
    void OnClose(Runnable callback) {
        control.setOnClickListener(v -> { if (input.Control == NativeControl.Close) callback.run(); });
        returnPill.setOnClickListener(v -> { if (input.Control == NativeControl.Close) callback.run(); });
    }
    void CommitAdClick() { clicked = true; }
    @Override public boolean dispatchTouchEvent(android.view.MotionEvent event) {
        if(clicked) {
            for(View chrome:new View[]{control,returnPill}) {
                if(chrome.getVisibility()!=VISIBLE || input.Control!=NativeControl.Close) continue;
                if(event.getX()>=chrome.getLeft() && event.getX()<chrome.getRight() && event.getY()>=chrome.getTop() && event.getY()<chrome.getBottom()) {
                    android.view.MotionEvent copy=android.view.MotionEvent.obtain(event);copy.offsetLocation(-chrome.getLeft(),-chrome.getTop());
                    boolean handled=chrome.dispatchTouchEvent(copy);copy.recycle();return handled;
                }
            }
            return true;
        }
        return super.dispatchTouchEvent(event);
    }
    @Override protected void onWindowVisibilityChanged(int visibility) {
        super.onWindowVisibilityChanged(visibility); if (visibility == VISIBLE) clicked = false;
    }
    void Release() { adView.destroy(); removeAllViews(); }

    private static final class VectorChevron extends Drawable {
        private final Paint paint=new Paint(Paint.ANTI_ALIAS_FLAG);
        private final boolean timer;
        private final Context context;
        VectorChevron(Context context,boolean timer) { this.context=context;this.timer=timer; }
        @Override public void draw(Canvas canvas) {
            Rect b=getBounds();float x=b.exactCenterX(),y=b.exactCenterY(),r=b.width()*.34f;
            paint.setColor(AdTheme.Ink(context));paint.setStyle(Paint.Style.STROKE);paint.setStrokeWidth(b.width()*.1f);paint.setStrokeCap(Paint.Cap.ROUND);
            if(timer) {
                float angle=(android.os.SystemClock.uptimeMillis()%1000)*.36f;
                canvas.drawArc(x-r,y-r,x+r,y+r,angle,270,false,paint);invalidateSelf();
            } else { canvas.drawLine(x-r*.5f,y-r,x+r*.5f,y,paint);canvas.drawLine(x+r*.5f,y,x-r*.5f,y+r,paint); }
        }
        @Override public void setAlpha(int value) { paint.setAlpha(value); }
        @Override public void setColorFilter(ColorFilter value) { paint.setColorFilter(value); }
        @Override public int getOpacity() { return PixelFormat.TRANSLUCENT; }
    }

    private static final class VectorControl extends Drawable {
        private final Paint paint = new Paint(Paint.ANTI_ALIAS_FLAG);
        private final boolean timer;
        VectorControl(boolean timer) { this.timer = timer; }
        @Override public void draw(Canvas canvas) {
            // Strokes scale with the disc, so a shrunk control looks like the full one.
            Rect b = getBounds(); float x=b.exactCenterX(), y=b.exactCenterY(), r=Math.min(b.width(),b.height())/2f, density=2*r/(float)NativeLayout.Disc;
            paint.setStyle(Paint.Style.FILL); paint.setColor(AdTheme.CONTROL_DISC);
            canvas.drawCircle(x,y,r,paint);
            paint.setColor(Color.WHITE); paint.setStyle(Paint.Style.STROKE);
            paint.setStrokeWidth(AdTheme.CONTROL_STROKE_DP * density); paint.setStrokeCap(Paint.Cap.ROUND);
            if (timer) { float ring = AdTheme.TIMER_RING_DP * density; canvas.drawArc(x-ring,y-ring,x+ring,y+ring,-90,270,false,paint); }
            else { float arm = AdTheme.CLOSE_ARM_DP * density; canvas.drawLine(x-arm,y-arm,x+arm,y+arm,paint); canvas.drawLine(x+arm,y-arm,x-arm,y+arm,paint); }
        }
        @Override public void setAlpha(int alpha) { paint.setAlpha(alpha); }
        @Override public void setColorFilter(ColorFilter filter) { paint.setColorFilter(filter); }
        @Override public int getOpacity() { return PixelFormat.TRANSLUCENT; }
    }
}
