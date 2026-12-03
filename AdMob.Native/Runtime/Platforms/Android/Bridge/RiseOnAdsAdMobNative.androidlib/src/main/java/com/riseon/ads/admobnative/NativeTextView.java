package com.riseon.ads.admobnative;

import android.content.Context;
import android.widget.TextView;

class NativeTextView extends TextView {
    NativeTextView(Context context) { super(context); NativeTextLayout.Watch(this); }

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
        NativeTextLayout.Restore(this);
        super.onMeasure(widthSpec, heightSpec);
        // Integer ink reserves only grow within bounded raster margins; measure until stable.
        while (NativeTextLayout.ReserveInk(this)) {
            super.onMeasure(widthSpec, heightSpec);
        }
    }


}