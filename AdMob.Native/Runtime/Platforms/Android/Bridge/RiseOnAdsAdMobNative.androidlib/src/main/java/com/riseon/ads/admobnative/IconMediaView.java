package com.riseon.ads.admobnative;

import android.content.Context;
import android.graphics.Color;
import android.graphics.drawable.Drawable;
import android.graphics.drawable.BitmapDrawable;
import android.view.View;
import android.view.ViewParent;
import android.widget.FrameLayout;
import android.widget.ImageView;

// The icon standing in for the creative's picture - one it does not carry,
// or a still one its place cannot show at the 120dp the policy holds a
// MediaView to: shown as the picture would be, fitted to the whole slot with
// square corners, on the icon's blurred copy the layout paints behind the
// slot (CreativeBackdrop). On a white ground, as every icon: a transparent
// one keeps its dark marks. No MediaView is registered then; leaving the
// picture out is allowed, as a main image or video is not a required asset.
//
// The slot takes its layout's size alone: measured from its child, it would
// take the icon bitmap's own size, routinely taller than the whole place.
//
// It draws its own copy of the icon: a drawable keeps one set of bounds, and
// the icon's own view, at another size, would set them under this one.
//
// Any other child is a mark on the picture - the Ad badge, the AdChoices
// reserve - and is placed on the icon's corners by its gravity and margins,
// as a FrameLayout would place it on its own.
//
// Inside a cell with rounded corners (Within) the icon is the largest whose
// four corners stay clear of the curve. The curve's depth at a corner's x is
// continuous - nothing at a whole radius in from the side, deeper the nearer
// the side - so an icon well inside the cell's width reaches its very edge,
// and a wide one stops exactly where its corners meet the curve. The slot
// may reach into the cell's edge clearance for this; the icon takes only
// what its corners allow.
final class IconMediaView extends FrameLayout {
    final ImageView icon;
    private final float aspectRatio;
    private final int pixelHeight;
    private View cell;
    private int cornerRadius;

    IconMediaView(Context context, Drawable picture) {
        super(context);
        aspectRatio = picture != null
                && picture.getIntrinsicWidth() > 0
                && picture.getIntrinsicHeight() > 0
                ? (float) picture.getIntrinsicWidth() / picture.getIntrinsicHeight()
                : 1f;
        pixelHeight = picture instanceof BitmapDrawable
                ? ((BitmapDrawable) picture).getBitmap().getHeight()
                : picture != null ? picture.getIntrinsicHeight() : 0;
        icon = new ImageView(context);
        icon.setScaleType(ImageView.ScaleType.FIT_XY);
        icon.setBackgroundColor(Color.WHITE);
        icon.setImageDrawable(Copy(picture));
        addView(icon);
    }

    // The rounded cell this slot stands in, an ancestor; the icon keeps its
    // corners off that cell's curve.
    void Within(View cell, int cornerRadius) {
        this.cell = cell;
        this.cornerRadius = Math.max(0, cornerRadius);
    }

    private static Drawable Copy(Drawable picture) {
        if (picture == null) return null;
        Drawable.ConstantState state = picture.getConstantState();
        return state != null ? state.newDrawable().mutate() : picture;
    }

    @Override
    protected void onMeasure(int widthMeasureSpec, int heightMeasureSpec) {
        setMeasuredDimension(
                resolveSize(getSuggestedMinimumWidth(), widthMeasureSpec)
              , resolveSize(getSuggestedMinimumHeight(), heightMeasureSpec));
    }

    // Placed from the bounds alone: the rect ad lays its slot out at the
    // plan's frame without measuring it there first.
    @Override
    protected void onLayout(boolean changed, int left, int top, int right, int bottom) {
        int width = right - left;
        int height = bottom - top;
        int[] origin = OriginInCell();
        // The largest height whose icon fits; fitting only gets harder as
        // the icon grows, so the search halves.
        int low = 0;
        // Preserve bitmap detail at no more than twice its pixel size.
        int high = pixelHeight > 0 ? Math.min(height, pixelHeight * 2) : height;
        while (low < high) {
            int middle = (low + high + 1) / 2;
            if (Fits(middle, width, height, origin)) {
                low = middle;
            } else {
                high = middle - 1;
            }
        }
        int iconHeight = low;
        int iconWidth = Math.round(iconHeight * aspectRatio);
        int x = (width - iconWidth) / 2;
        int[] room = VerticalRoom(iconWidth, width, height, origin);
        // Centered in the height its corners may use.
        int y = room[0] + (height - room[0] - room[1] - iconHeight) / 2;
        icon.measure(
                MeasureSpec.makeMeasureSpec(iconWidth, MeasureSpec.EXACTLY)
              , MeasureSpec.makeMeasureSpec(iconHeight, MeasureSpec.EXACTLY));
        icon.layout(x, y, x + iconWidth, y + iconHeight);

        for (int index = 0; index < getChildCount(); ++index) {
            android.view.View mark = getChildAt(index);
            if (mark == icon || mark.getVisibility() == GONE) continue;

            LayoutParams params = (LayoutParams) mark.getLayoutParams();
            mark.measure(
                    MeasureSpec.makeMeasureSpec(Math.max(0, params.width), MeasureSpec.EXACTLY)
                  , MeasureSpec.makeMeasureSpec(Math.max(0, params.height), MeasureSpec.EXACTLY));
            int markWidth = mark.getMeasuredWidth();
            int markHeight = mark.getMeasuredHeight();
            int horizontal = params.gravity & android.view.Gravity.HORIZONTAL_GRAVITY_MASK;
            android.graphics.Rect frame = MarkRect();
            int markLeft = horizontal == android.view.Gravity.RIGHT
                    ? frame.right - params.rightMargin - markWidth
                    : frame.left + params.leftMargin;
            int markTop = frame.top + params.topMargin;
            mark.layout(markLeft, markTop, markLeft + markWidth, markTop + markHeight);
        }
    }

    // Slot corners, kept inside the cell's rounded outline.
    android.graphics.Rect MarkRect() {
        int inset = (int) Math.ceil(0.293 * cornerRadius);
        int[] origin = OriginInCell();
        int left = origin != null ? Math.max(0, inset - origin[0]) : 0;
        int top = origin != null ? Math.max(0, inset - origin[1]) : 0;
        int right = origin != null
                ? Math.max(0, inset - (cell.getWidth() - origin[0] - getWidth())) : 0;
        return new android.graphics.Rect(left, top, getWidth() - right, getHeight());
    }

    private boolean Fits(int iconHeight, int width, int height, int[] origin) {
        int iconWidth = Math.round(iconHeight * aspectRatio);
        if (iconWidth > width) return false;

        int[] room = VerticalRoom(iconWidth, width, height, origin);
        return iconHeight <= height - room[0] - room[1];
    }

    // {top, bottom}: how far in from this slot's top and bottom an icon this
    // wide, centered, must stand for its corners to clear the cell's curve.
    private int[] VerticalRoom(int iconWidth, int width, int height, int[] origin) {
        if (origin == null || cornerRadius <= 0) return new int[] { 0, 0 };

        int leftInCell = origin[0] + (width - iconWidth) / 2;
        int rightGap = cell.getWidth() - (leftInCell + iconWidth);
        int depth = Math.max(CurveDepth(leftInCell), CurveDepth(rightGap));
        int topInCell = origin[1];
        int bottomGap = cell.getHeight() - (topInCell + height);
        return new int[] {
                Math.max(0, depth - topInCell)
              , Math.max(0, depth - bottomGap) };
    }

    // How far down from the cell's edge the curve still stands at this
    // distance in from its side.
    private int CurveDepth(int inFromSide) {
        if (inFromSide >= cornerRadius) return 0;

        double fromCentre = cornerRadius - Math.max(0, inFromSide);
        return (int) Math.ceil(cornerRadius
                - Math.sqrt((double) cornerRadius * cornerRadius - fromCentre * fromCentre));
    }

    // This slot's top left corner in the cell, its parents laid out already;
    // null outside a cell.
    private int[] OriginInCell() {
        if (cell == null) return null;

        int x = getLeft();
        int y = getTop();
        ViewParent parent = getParent();
        while (parent instanceof View && parent != cell) {
            View view = (View) parent;
            x += view.getLeft() - view.getScrollX();
            y += view.getTop() - view.getScrollY();
            parent = view.getParent();
        }
        return parent == cell ? new int[] { x, y } : null;
    }
}