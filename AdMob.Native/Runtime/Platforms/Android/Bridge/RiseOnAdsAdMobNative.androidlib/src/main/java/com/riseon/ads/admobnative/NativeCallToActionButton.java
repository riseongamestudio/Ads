package com.riseon.ads.admobnative;

import android.content.Context;
import android.graphics.Typeface;
import android.text.TextUtils;
import android.util.TypedValue;
import android.view.Gravity;
import android.view.ViewGroup;
import android.widget.Button;
import android.widget.LinearLayout;

class NativeCallToActionButton extends Button {
    boolean compact;
    private boolean wrapsLabel;
    private int identityRowHeight;

    void SetIdentityRowHeight(int height) {
        if (identityRowHeight == height) return;
        identityRowHeight = height;
        requestLayout();
    }

    NativeCallToActionButton(Context context) {
        super(context);
        NativeTextLayout.Watch(this);
    }

    @Override
    protected void onDraw(android.graphics.Canvas canvas) {
        NativeTextLayout.FitWithin(this);
        if (!NativeTextLayout.DrawInk(this, canvas)) super.onDraw(canvas);
    }

    @Override
    public void requestLayout() {
        if (!NativeTextLayout.fitting) super.requestLayout();
    }



    @Override
    protected void onMeasure(int widthSpec, int heightSpec) {
        if (NativeTextLayout.fitting) {
            super.onMeasure(widthSpec, heightSpec);
            return;
        }
        NativeTextLayout.Restore(this);
        float density = getResources().getDisplayMetrics().density;
        int standard = Math.round(48 * density);
        // The compact exception belongs to the final safe identity row, not
        // to its ratio, orientation, label length or available button height.
        boolean compactIdentity = identityRowHeight > 0 && identityRowHeight < 120 * density;
        int height = compactIdentity ? Math.round(44 * density) : standard;
        ViewGroup.LayoutParams params = getLayoutParams();
        if (params != null && params.height > 0) height = Math.min(height, params.height);
        if (MeasureSpec.getMode(heightSpec) != MeasureSpec.UNSPECIFIED) {
            height = Math.min(height, MeasureSpec.getSize(heightSpec));
        }
        height = Math.max(Math.round(32 * density), height);
        int available = MeasureSpec.getSize(widthSpec);
        int cap = Math.round(360 * density);
        if (MeasureSpec.getMode(widthSpec) != MeasureSpec.UNSPECIFIED) cap = Math.min(cap, available);
        setTypeface(Typeface.create("sans-serif-medium", Typeface.NORMAL));
        setTextSize(TypedValue.COMPLEX_UNIT_SP, 16f * height / standard);
        int side = Math.round(24 * density);
        setPadding(side, 0, side, 0);
        setIncludeFontPadding(false);
        setMinHeight(0);
        setMinimumHeight(0);
        setMinWidth(0);
        setMinimumWidth(0);
        if (params instanceof LinearLayout.LayoutParams) {
            ((LinearLayout.LayoutParams) params).gravity = Gravity.CENTER;
        }
        cap = Math.min(cap, getMaxWidth());
        if (getParent() instanceof LinearLayout) {
            LinearLayout parent = (LinearLayout) getParent();
            boolean besideListing = false;
            int fixed = 0;
            for (int index = 0; index < parent.getChildCount(); ++index) {
                android.view.View sibling = parent.getChildAt(index);
                if (sibling == this || sibling.getVisibility() == GONE) continue;
                ViewGroup.LayoutParams siblingParams = sibling.getLayoutParams();
                if (siblingParams instanceof LinearLayout.LayoutParams
                        && ((LinearLayout.LayoutParams) siblingParams).weight > 0) {
                    besideListing = true;
                    LinearLayout.LayoutParams lp = (LinearLayout.LayoutParams) siblingParams;
                    fixed += lp.leftMargin + lp.rightMargin
                            + NativeLayoutRules.ListingOverhead(sibling);
                } else {
                    fixed += sibling.getMeasuredWidth();
                    if (siblingParams instanceof LinearLayout.LayoutParams) {
                        LinearLayout.LayoutParams lp = (LinearLayout.LayoutParams) siblingParams;
                        fixed += lp.leftMargin + lp.rightMargin;
                    }
                }
            }
            if (parent.getOrientation() == LinearLayout.HORIZONTAL && besideListing) {
                int gap = 0;
                if (params instanceof LinearLayout.LayoutParams) {
                    LinearLayout.LayoutParams lp = (LinearLayout.LayoutParams) params;
                    gap = lp.leftMargin + lp.rightMargin;
                }
                int content = parent.getWidth() > 0
                        ? parent.getWidth() - parent.getPaddingLeft() - parent.getPaddingRight()
                        : available + fixed + gap;
                // Reserve the listing once in the shared row, then obey this child's spec.
                cap = Math.min(cap, NativeLayoutRules.ActionCap(content - fixed, content, gap, density));
            }
        }
        if (!wrapsLabel) {
            setSingleLine(false);
            wrapsLabel = true;
        }
        setHorizontallyScrolling(false);
        setEllipsize(TextUtils.TruncateAt.END);
        int room = Math.max(1, height - getCompoundPaddingTop() - getCompoundPaddingBottom());
        int lines = Math.max(1, room / Math.max(1, getLineHeight()));
        if (getMaxLines() != lines) setMaxLines(lines);
        int mode = compact || compactIdentity ? MeasureSpec.AT_MOST : MeasureSpec.EXACTLY;
        super.onMeasure(MeasureSpec.makeMeasureSpec(cap, mode),
                MeasureSpec.makeMeasureSpec(height, MeasureSpec.EXACTLY));
        // Integer ink reserves only grow within bounded raster margins; measure until stable.
        while (NativeTextLayout.ReserveInk(this)) {
            super.onMeasure(MeasureSpec.makeMeasureSpec(cap, mode),
                    MeasureSpec.makeMeasureSpec(height, MeasureSpec.EXACTLY));
        }
    }
}