package com.riseon.ads.admobnative;

import android.content.Context;
import android.graphics.Bitmap;
import android.graphics.Canvas;
import android.graphics.Color;
import android.graphics.ColorFilter;
import android.graphics.Paint;
import android.graphics.PixelFormat;
import android.graphics.Rect;
import android.graphics.RectF;
import android.graphics.drawable.Drawable;

import com.google.android.gms.ads.MediaContent;
import com.google.android.gms.ads.nativead.NativeAd;

import java.util.List;

// The blurred copy of a creative's picture that a picture stands on
// wherever it meets a rounded edge: the end card's banner, the app open
// card's picture, the half panel's, a rect cell's. The rounding then cuts
// the copy and never the creative. Of the icon when the ad has no picture,
// as the icon then stands in for one; a plain tone when it has neither.
// Black behind a video, as a player's letterbox: the still Google sends with
// one is any frame of it, rarely the one playing, and the frames the player
// draws are out of reach.
//
// Centred on the creative as drawn, at its size or larger: the picture
// stands on its own copy, which runs out from it to the band's edges.
//
// Blurred in software, the same on every API level: the picture shrunk to a
// few dozen pixels and box-blurred three times, drawn back up with
// filtering. It paints only its band, the part of the bounds a layout gives
// it, so a container can carry it as its background behind its children.
// It is not darkened: the picture stands out from it by being sharp, and the
// controls that stand on it carry their own disc (OverlayAdContentView).
final class CreativeBackdrop extends Drawable {
    private static final int SAMPLE_LONG_SIDE_PX = 48;
    private static final int BLUR_RADIUS_PX = 2;
    private static final int BLUR_PASSES = 3;

    private final Bitmap blurred;
    private final int toneColor;
    private final Paint bitmapPaint = new Paint(Paint.FILTER_BITMAP_FLAG);
    private final Paint fillPaint = new Paint();
    private final Rect band = new Rect();
    private final Rect creative = new Rect();
    private final RectF copyRect = new RectF();

    CreativeBackdrop(Context context, NativeAd nativeAd) {
        this(IsVideo(nativeAd) ? null : FindPicture(nativeAd)
           , IsVideo(nativeAd) ? Color.BLACK : Tone(context));
    }

    // Of the given picture: the icon where it stands in for a picture the
    // ad does carry.
    CreativeBackdrop(Context context, Drawable picture) {
        this(picture, Tone(context));
    }

    private CreativeBackdrop(Drawable picture, int toneColor) {
        blurred = Blur(picture);
        this.toneColor = toneColor;
    }

    private static int Tone(Context context) {
        return AdTheme.IsDark(context) ? 0xFF1F1F1F : 0xFFE9EEF6;
    }

    private static boolean IsVideo(NativeAd nativeAd) {
        MediaContent content = nativeAd.getMediaContent();
        return content != null && content.hasVideoContent();
    }

    boolean HasPicture() {
        return blurred != null;
    }

    // The band in the bounds' own coordinates; empty paints nothing.
    void SetBand(int left, int top, int right, int bottom) {
        if (band.left == left
                && band.top == top
                && band.right == right
                && band.bottom == bottom) {
            return;
        }
        band.set(left, top, right, bottom);
        invalidateSelf();
    }

    // The view the creative is drawn in, in the bounds' own coordinates: the
    // picture is fitted inside it, and the copy centred on the picture.
    // Empty centres the copy on the band.
    void SetCreative(int left, int top, int right, int bottom) {
        if (creative.left == left
                && creative.top == top
                && creative.right == right
                && creative.bottom == bottom) {
            return;
        }
        creative.set(left, top, right, bottom);
        invalidateSelf();
    }

    @Override
    public void draw(Canvas canvas) {
        if (band.isEmpty()) return;

        canvas.save();
        canvas.clipRect(band);
        if (blurred == null) {
            fillPaint.setColor(toneColor);
            canvas.drawRect(band, fillPaint);
        } else {
            PlaceCopy(blurred.getWidth(), blurred.getHeight());
            canvas.drawBitmap(blurred, null, copyRect, bitmapPaint);
        }
        canvas.restore();
    }

    // Centred on the picture fitted in the creative's view, no smaller than
    // it, and large enough to cover the band all round.
    private void PlaceCopy(int width, int height) {
        Rect around = creative.isEmpty() ? band : creative;
        float centreX = around.exactCenterX();
        float centreY = around.exactCenterY();
        float scale = 2f * Math.max(
                Math.max(centreX - band.left, band.right - centreX) / width
              , Math.max(centreY - band.top, band.bottom - centreY) / height);
        if (!creative.isEmpty()) {
            scale = Math.max(scale, Math.min(
                    (float) creative.width() / width
                  , (float) creative.height() / height));
        }
        float halfWidth = width * scale / 2f;
        float halfHeight = height * scale / 2f;
        copyRect.set(
                centreX - halfWidth
              , centreY - halfHeight
              , centreX + halfWidth
              , centreY + halfHeight);
    }

    @Override
    public void setAlpha(int alpha) {
        bitmapPaint.setAlpha(alpha);
        fillPaint.setAlpha(alpha);
        invalidateSelf();
    }

    @Override
    public void setColorFilter(ColorFilter colorFilter) {
        bitmapPaint.setColorFilter(colorFilter);
        invalidateSelf();
    }

    @Override
    public int getOpacity() {
        return PixelFormat.TRANSLUCENT;
    }

    // The picture the copy is made of: the first image the ad carries, else
    // the media's own still, else the icon.
    private static Drawable FindPicture(NativeAd nativeAd) {
        List<NativeAd.Image> images = nativeAd.getImages();
        if (images != null) {
            for (NativeAd.Image image : images) {
                if (image != null && image.getDrawable() != null) {
                    return image.getDrawable();
                }
            }
        }
        MediaContent content = nativeAd.getMediaContent();
        if (content != null && content.getMainImage() != null) {
            return content.getMainImage();
        }
        NativeAd.Image icon = nativeAd.getIcon();
        return icon != null ? icon.getDrawable() : null;
    }

    private static Bitmap Blur(Drawable picture) {
        if (picture == null) return null;
        int width = picture.getIntrinsicWidth();
        int height = picture.getIntrinsicHeight();
        if (width <= 0 || height <= 0) return null;

        float scale = (float) SAMPLE_LONG_SIDE_PX / Math.max(width, height);
        int sampleWidth = Math.max(1, Math.round(width * scale));
        int sampleHeight = Math.max(1, Math.round(height * scale));
        Bitmap sample = Bitmap.createBitmap(
                sampleWidth, sampleHeight, Bitmap.Config.ARGB_8888);
        Drawable copy = picture.getConstantState() != null
                ? picture.getConstantState().newDrawable().mutate()
                : picture;
        Rect bounds = new Rect(copy.getBounds());
        copy.setBounds(0, 0, sampleWidth, sampleHeight);
        copy.draw(new Canvas(sample));
        copy.setBounds(bounds);

        int[] pixels = new int[sampleWidth * sampleHeight];
        int[] scratch = new int[pixels.length];
        sample.getPixels(pixels, 0, sampleWidth, 0, 0, sampleWidth, sampleHeight);
        for (int pass = 0; pass < BLUR_PASSES; ++pass) {
            BoxBlur(pixels, scratch, sampleWidth, sampleHeight, 1, sampleWidth);
            BoxBlur(scratch, pixels, sampleHeight, sampleWidth, sampleWidth, 1);
        }
        sample.setPixels(pixels, 0, sampleWidth, 0, 0, sampleWidth, sampleHeight);
        return sample;
    }

    // One box pass along lines of `length` pixels `step` apart, lines
    // `lineStep` apart; edges clamp.
    private static void BoxBlur(
            int[] from
          , int[] to
          , int length
          , int lines
          , int step
          , int lineStep) {
        int span = 2 * BLUR_RADIUS_PX + 1;
        for (int line = 0; line < lines; ++line) {
            int start = line * lineStep;
            for (int i = 0; i < length; ++i) {
                int a = 0;
                int r = 0;
                int g = 0;
                int b = 0;
                for (int k = -BLUR_RADIUS_PX; k <= BLUR_RADIUS_PX; ++k) {
                    int at = Math.min(length - 1, Math.max(0, i + k));
                    int pixel = from[start + at * step];
                    a += pixel >>> 24;
                    r += (pixel >> 16) & 0xFF;
                    g += (pixel >> 8) & 0xFF;
                    b += pixel & 0xFF;
                }
                to[start + i * step] = ((a / span) << 24)
                        | ((r / span) << 16)
                        | ((g / span) << 8)
                        | (b / span);
            }
        }
    }
}