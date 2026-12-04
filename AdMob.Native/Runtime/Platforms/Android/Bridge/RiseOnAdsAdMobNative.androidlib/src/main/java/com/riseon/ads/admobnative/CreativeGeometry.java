package com.riseon.ads.admobnative;

import android.graphics.Rect;
import android.graphics.RectF;
import android.graphics.drawable.Drawable;
import android.view.View;
import android.view.ViewGroup;
import android.widget.ImageView;

final class CreativeGeometry {
    private CreativeGeometry() { }

    static Rect DrawnRect(View media, Drawable picture, boolean video) {
        Rect rect = new Rect(0, 0, media.getWidth(), media.getHeight());
        if (media instanceof IconMediaView) return ((IconMediaView) media).MarkRect();
        // Video follows the reported ratio until the SDK supplies reliable geometry.
        if (video) return rect;
        ImageView image = FindImage(media);
        if (image != null && image.getDrawable() != null) {
            Drawable drawn = image.getDrawable();
            RectF fitted = new RectF(drawn.getBounds());
            if (fitted.isEmpty()) fitted.set(0, 0,
                    drawn.getIntrinsicWidth(), drawn.getIntrinsicHeight());
            image.getImageMatrix().mapRect(fitted);
            fitted.offset(image.getPaddingLeft(), image.getPaddingTop());
            rect.set(Math.round(fitted.left), Math.round(fitted.top),
                    Math.round(fitted.right), Math.round(fitted.bottom));
            if (image != media) ((ViewGroup) media).offsetDescendantRectToMyCoords(image, rect);
            rect.intersect(0, 0, media.getWidth(), media.getHeight());
            return rect;
        }
        if (picture == null || picture.getIntrinsicWidth() <= 0
                || picture.getIntrinsicHeight() <= 0) return rect;
        float scale = Math.min(media.getWidth() / (float) picture.getIntrinsicWidth(),
                media.getHeight() / (float) picture.getIntrinsicHeight());
        int width = Math.round(picture.getIntrinsicWidth() * scale);
        int height = Math.round(picture.getIntrinsicHeight() * scale);
        int left = (media.getWidth() - width) / 2;
        int top = (media.getHeight() - height) / 2;
        return new Rect(left, top, left + width, top + height);
    }

    // Test the sharp aspect-fit rectangle, not its letterboxed host. Search
    // the smallest symmetric curve reserve while keeping the column budget
    // fixed, so every released pixel returns to the proportional creative.
    // Square panels and full-screen faces naturally need no curve reserve.
    static Rect RoundedSlot(int widthBudget, int height, int faceWidth,
            float aspect, float radius) {
        int limit = (int) Math.ceil((1 - Math.sqrt(0.5)) * radius);
        Rect slot = new Rect(0, 0, widthBudget, height);
        for (int inset = 0; inset <= limit; ++inset) {
            slot.set(inset, inset, widthBudget, height - inset);
            float width = Math.min(slot.width(), slot.height() * aspect);
            float sharpHeight = width / aspect;
            float x = slot.left + (slot.width() - width) / 2;
            float y = slot.top + (slot.height() - sharpHeight) / 2;
            if (InsideRoundedCorner(x, y, faceWidth, height, radius)
                    && InsideRoundedCorner(x + width, y, faceWidth, height, radius)
                    && InsideRoundedCorner(x, y + sharpHeight, faceWidth, height, radius)
                    && InsideRoundedCorner(x + width, y + sharpHeight, faceWidth, height, radius)) break;
        }
        return slot;
    }

    private static boolean InsideRoundedCorner(float x, float y,
            int width, int height, float radius) {
        double dx = Math.min(x, width - x);
        double dy = Math.min(y, height - y);
        if (dx >= radius || dy >= radius) return true;
        return Math.pow(radius - dx, 2) + Math.pow(radius - dy, 2)
                <= radius * radius + 0.01;
    }

    private static ImageView FindImage(View view) {
        if (view instanceof ImageView) return (ImageView) view;
        if (view instanceof ViewGroup) {
            ViewGroup group = (ViewGroup) view;
            for (int i = 0; i < group.getChildCount(); ++i) {
                ImageView image = FindImage(group.getChildAt(i));
                if (image != null && image.getVisibility() == View.VISIBLE
                        && image.getDrawable() != null) return image;
            }
        }
        return null;
    }
}