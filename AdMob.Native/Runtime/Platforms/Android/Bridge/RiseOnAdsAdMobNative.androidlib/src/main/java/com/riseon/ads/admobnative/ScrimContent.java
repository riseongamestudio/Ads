package com.riseon.ads.admobnative;

import android.graphics.Color;
import android.text.TextUtils;
import android.view.Gravity;
import android.view.View;
import android.view.ViewGroup;
import android.widget.Button;
import android.widget.ImageView;
import android.widget.LinearLayout;
import android.widget.TextView;

final class ScrimContent {
    private ScrimContent() { }
    static final Object INLINE_ACTION = new Object();

    static LinearLayout Arrange(LinearLayout block, TextView headline, TextView advertiser,
            TextView rating, TextView body, ImageView icon, Button action, int width, int height) {
        return Arrange(block, headline, advertiser, rating, body, icon, action, width, height, null);
    }

    static LinearLayout Arrange(LinearLayout block, TextView headline, TextView advertiser,
            TextView rating, TextView body, ImageView icon, Button action, int width, int height,
            TextView badge) {
        return Arrange(block, headline, advertiser, rating, body, icon, action,
                width, height, badge, height);
    }

    static LinearLayout Arrange(LinearLayout block, TextView headline, TextView advertiser,
            TextView rating, TextView body, ImageView icon, Button action, int width, int height,
            TextView badge, int surfaceHeight) {
        float density = block.getResources().getDisplayMetrics().density;
        int ink = Color.WHITE;
        int grey = 0xFFE6E6E6;
        block.setBackground(null);
        int pad = Math.round((surfaceHeight < 200 * density ? 12 : 16) * density);
        int gap = Math.round(12 * density);
        int bodyGap = Math.round(8 * density);
        int inner = Math.max(1, width - 2 * pad);
        boolean wide = inner >= 480 * density;
        for (View view : new View[] { headline, advertiser, rating, body, icon, action }) Detach(view);
        block.removeAllViews();
        block.setOrientation(LinearLayout.VERTICAL);
        block.setGravity(Gravity.BOTTOM | Gravity.LEFT);
        block.setPadding(pad, 0, pad, pad);
        block.setClipChildren(true);
        block.setClipToPadding(true);
        LinearLayout row = new LinearLayout(block.getContext());
        row.setGravity(Gravity.CENTER_VERTICAL);
        int iconSize = Math.round((surfaceHeight < 200 * density ? 36 : 40) * density);
        boolean keepIcon = icon != null && icon.getDrawable() != null;
        if (icon != null) icon.setVisibility(keepIcon ? View.VISIBLE : View.GONE);
        if (keepIcon) {
            icon.setVisibility(View.VISIBLE);
            icon.setMinimumWidth(0);
            icon.setMinimumHeight(0);
            LinearLayout.LayoutParams ip = new LinearLayout.LayoutParams(iconSize, iconSize);
            ip.rightMargin = gap;
            row.addView(icon, ip);
        }
        LinearLayout names = new LinearLayout(block.getContext());
        names.setOrientation(LinearLayout.VERTICAL);
        names.setGravity(Gravity.LEFT | Gravity.CENTER_VERTICAL);
        WhiteText(headline, ink, 1);
        names.addView(headline, new LinearLayout.LayoutParams(-1, -2));
        LinearLayout secondary = new LinearLayout(block.getContext());
        secondary.setGravity(Gravity.CENTER_VERTICAL);
        if (HasText(advertiser)) {
            WhiteText(advertiser, grey, 1);
            secondary.addView(advertiser, new LinearLayout.LayoutParams(0, -2, 1));
        }
        if (HasText(rating)) {
            if (HasText(advertiser)) {
                TextView dot = new NativeTextView(block.getContext());
                dot.setText(" \u00b7 ");
                dot.setTextColor(grey);
                dot.setTextSize(12);
                dot.setIncludeFontPadding(false);
                secondary.addView(dot);
            }
            rating.setText(NativeAdStarRatingView.OnScrim(rating.getText()));
            WhiteText(rating, grey, 1);
            secondary.addView(rating, new LinearLayout.LayoutParams(-2, -2));
        }
        if (badge != null) {
            Detach(badge);
            LinearLayout.LayoutParams bp = new LinearLayout.LayoutParams(
                    Math.round(26 * density), Math.round(18 * density));
            bp.rightMargin = Math.round(8 * density);
            secondary.addView(badge, 0, bp);
        }
        if (secondary.getChildCount() > 0) names.addView(secondary, new LinearLayout.LayoutParams(-1, -2));
        row.addView(names, new LinearLayout.LayoutParams(0, -2, 1));
        if (action != null) {
            action.setVisibility(View.VISIBLE);
            action.setTag(wide ? INLINE_ACTION : null);
            action.setMinHeight(Math.round(48 * density));
            action.setMinimumHeight(Math.round(48 * density));
            action.setPadding(Math.round(24 * density), 0, Math.round(24 * density), 0);
            action.setMinWidth(Math.round(112 * density));
            action.setMinimumWidth(Math.round(112 * density));
            action.setTextColor(Color.WHITE);
            if (wide) {
                LinearLayout.LayoutParams ap = new LinearLayout.LayoutParams(-2, -2);
                ap.leftMargin = gap;
                row.addView(action, ap);
            }
        }
        block.addView(row, new LinearLayout.LayoutParams(-1, -2));
        if (!wide && action != null) {
            LinearLayout.LayoutParams ap = new LinearLayout.LayoutParams(-1, -2);
            ap.topMargin = gap;
            block.addView(action, ap);
        }
        Measure(block, width);
        if (HasText(body)) {
            WhiteText(body, grey, 1);
            LinearLayout.LayoutParams bp = new LinearLayout.LayoutParams(-1, -2);
            bp.topMargin = bodyGap;
            // In a wide scrim the complete listing wraps to the left of the
            // action, which is centered beside the whole group.
            if (wide) names.addView(body, bp);
            else block.addView(body, 1, bp);
        } else if (body != null) {
            body.setVisibility(View.GONE);
        }
        NativeLayoutRules.Allocate(block, width, height, headline, advertiser, body, Integer.MAX_VALUE, 2);
        // A narrow name column can violate the required-title limit even at
        // two lines. Keep the supplied icon in the secondary identity row and
        // let the headline spend the full listing width before dropping body.
        if (keepIcon && !NativeLayoutRules.TextPermitted(headline, 25)) {
            Detach(icon);
            LinearLayout.LayoutParams ip = new LinearLayout.LayoutParams(iconSize, iconSize);
            ip.rightMargin = gap;
            secondary.addView(icon, 0, ip);
            NativeLayoutRules.Allocate(block, width, height, headline, advertiser, body,
                    Integer.MAX_VALUE, 2);
        }
        if (!wide && action != null && (Incomplete(headline)
                || Incomplete(advertiser) || Incomplete(body))) {
            LinearLayout.LayoutParams ap = (LinearLayout.LayoutParams) action.getLayoutParams();
            int minimumGap = Math.round(8 * density);
            if (ap.topMargin > minimumGap) {
                ap.topMargin = minimumGap;
                action.setLayoutParams(ap);
                NativeLayoutRules.Allocate(block, width, height, headline, advertiser, body, Integer.MAX_VALUE, 2);
            }
        }
        Measure(block, width);
        if (block.getParent() instanceof View && action != null)
            NativeLayoutRules.WatchAllocation(block, (View) block.getParent(), height,
                    headline, advertiser, body, action, 2);
        return secondary;
    }

    // Buy whole lines from the parent before applying its final limit.
    static void Grow(TextView text, View block, int width, int height) {
        NativeLayoutRules.Grow(text, block, width, height);
    }

    private static boolean Incomplete(TextView text) {
        return HasText(text) && (text.getVisibility() != View.VISIBLE
                || NativeLayoutRules.Truncated(text));
    }

    private static boolean HasText(TextView text) {
        return text != null && !TextUtils.isEmpty(text.getText());
    }

    private static void WhiteText(TextView text, int color, int lines) {
        text.setVisibility(View.VISIBLE);
        text.setTextColor(color);
        text.setGravity(Gravity.LEFT | Gravity.CENTER_VERTICAL);
        text.setPadding(0, 0, 0, 0);
        text.setIncludeFontPadding(false);
        text.setSingleLine(false);
        text.setHorizontallyScrolling(false);
        text.setMaxLines(lines);
        text.setEllipsize(TextUtils.TruncateAt.END);
        text.setSelected(false);
    }

    private static void Measure(View view, int width) {
        view.measure(View.MeasureSpec.makeMeasureSpec(width, View.MeasureSpec.EXACTLY),
                View.MeasureSpec.makeMeasureSpec(0, View.MeasureSpec.UNSPECIFIED));
    }

    private static void Detach(View view) {
        if (view != null && view.getParent() instanceof ViewGroup)
            ((ViewGroup) view.getParent()).removeView(view);
    }
}