package com.riseon.ads.admobnative;

import android.content.Context;
import android.content.res.Configuration;
import android.graphics.Canvas;
import android.graphics.Color;
import android.graphics.ColorFilter;
import android.graphics.Outline;
import android.graphics.Paint;
import android.graphics.PixelFormat;
import android.graphics.RectF;
import android.graphics.drawable.Drawable;
import android.view.View;
import android.view.ViewOutlineProvider;
import android.widget.ImageView;

// The colors every ad of the pack draws with, in the device's light or dark
// appearance: the Material 3 numbers the Ads pack's Editor placeholders use,
// so a format looks the same in the Editor and on a device.
final class AdTheme {
    private static final int LIGHT_SURFACE = 0xFFFFFFFF;
    private static final int LIGHT_INK = 0xFF1F1F1F;
    private static final int LIGHT_GREY = 0xFF454745;
    private static final int LIGHT_PRIMARY = 0xFF0A57D1;
    private static final int DARK_SURFACE = 0xFF29292B;
    private static final int DARK_INK = 0xFFE3E3E3;
    private static final int DARK_GREY = 0xFFC4C7C4;
    // The call to action stays a saturated fill on a dark surface too: a
    // pale one reads as the weakest thing there.
    private static final int DARK_PRIMARY = 0xFF1A73E8;

    // The Ad tag: a grey tag, square at every corner wherever it stands,
    // white text, solid so it reads the same over any picture - Google's
    // grey 700, 6:1 against the white.
    static final int ATTRIBUTION = 0xFF5F6368;
    static final int ATTRIBUTION_TEXT = 0xFFFFFFFF;

    // The rating's stars: Google's yellow filled on both appearances; the
    // empty ones a grey that reads on the surface - Google's grey 300 on
    // light, 700 on dark.
    private static final int STAR_FILLED = 0xFFFBBC04;
    private static final int LIGHT_STAR_EMPTY = 0xFFDADCE0;
    private static final int DARK_STAR_EMPTY = 0xFF5F6368;

    // An app icon's corners, as a launcher rounds them.
    static final float ICON_CORNER_RATIO = 0.22f;

    // The hairline round an app icon's tile: the rounding reads where the
    // icon's own ground is the surface's color.
    private static final int ICON_EDGE = 0x1F000000;
    private static final float ICON_EDGE_DP = 0.5f;

    // Behind the app open ad's card: the game dimmed, as AdMob's own.
    private static final int APP_OPEN_BACKDROP = 0xB8000000;

    private AdTheme() {}

    static boolean IsDark(Context context) {
        int night = context.getResources().getConfiguration().uiMode
                & Configuration.UI_MODE_NIGHT_MASK;
        return night == Configuration.UI_MODE_NIGHT_YES;
    }

    static int Surface(Context context) {
        return IsDark(context) ? DARK_SURFACE : LIGHT_SURFACE;
    }

    static int Ink(Context context) {
        return IsDark(context) ? DARK_INK : LIGHT_INK;
    }

    static int Grey(Context context) {
        return IsDark(context) ? DARK_GREY : LIGHT_GREY;
    }

    static int StarFilled() {
        return STAR_FILLED;
    }

    static int StarEmpty(boolean onDark) {
        return onDark ? DARK_STAR_EMPTY : LIGHT_STAR_EMPTY;
    }

    static int Primary(Context context) {
        return IsDark(context) ? DARK_PRIMARY : LIGHT_PRIMARY;
    }

    // An app icon as a launcher draws one, in every ad: on a white tile (a
    // transparent ground otherwise loses its dark marks on a dark surface),
    // the corners rounded, a hairline round it.
    static void ShapeIcon(final ImageView icon) {
        icon.setBackgroundColor(Color.WHITE);
        icon.setOutlineProvider(new ViewOutlineProvider() {
            @Override
            public void getOutline(View view, Outline outline) {
                outline.setRoundRect(
                        0
                      , 0
                      , view.getWidth()
                      , view.getHeight()
                      , Math.min(view.getWidth(), view.getHeight())
                            * ICON_CORNER_RATIO);
            }
        });
        icon.setClipToOutline(true);
        icon.setForeground(new IconEdge(icon));
    }

    // The hairline, drawn over the icon along its tile.
    private static final class IconEdge extends Drawable {
        private final ImageView icon;
        private final Paint paint = new Paint(Paint.ANTI_ALIAS_FLAG);

        IconEdge(ImageView icon) {
            this.icon = icon;
            paint.setStyle(Paint.Style.STROKE);
            paint.setColor(ICON_EDGE);
            paint.setStrokeWidth(Math.max(
                    1f
                  , ICON_EDGE_DP
                        * icon.getResources().getDisplayMetrics().density));
        }

        @Override
        public void draw(Canvas canvas) {
            RectF tile = new RectF(0, 0, icon.getWidth(), icon.getHeight());
            float radius =
                    Math.min(tile.width(), tile.height()) * ICON_CORNER_RATIO;
            float half = paint.getStrokeWidth() / 2;
            tile.inset(half, half);
            canvas.drawRoundRect(tile, radius - half, radius - half, paint);
        }

        @Override
        public void setAlpha(int alpha) {}

        @Override
        public void setColorFilter(ColorFilter colorFilter) {}

        @Override
        public int getOpacity() {
            return PixelFormat.TRANSLUCENT;
        }
    }

    // What shows where the creative does not: the dimmed game around the
    // app open ad's card, the theme's surface for every other panel - the
    // interstitial and the end card fill the screen with it.
    static int Panel(Context context, boolean fullScreen, int layout) {
        return fullScreen && layout == OverlayAdContentView.LAYOUT_APP_OPEN
                ? APP_OPEN_BACKDROP
                : Surface(context);
    }
}