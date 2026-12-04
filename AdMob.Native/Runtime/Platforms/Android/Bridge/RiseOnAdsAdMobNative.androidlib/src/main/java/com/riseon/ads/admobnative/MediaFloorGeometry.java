package com.riseon.ads.admobnative;

final class MediaFloorGeometry {
    final int width;
    final int height;
    final int top;
    final int left;

    private MediaFloorGeometry(int width, int height) {
        this(width, height, 0);
    }

    private MediaFloorGeometry(int width, int height, int top) {
        this(width, height, top, 0);
    }

    private MediaFloorGeometry(int width, int height, int top, int left) {
        this.width = width;
        this.height = height;
        this.top = top;
        this.left = left;
    }

    // Work in doubled coordinates so an odd panel width keeps its half-pixel
    // center without truncating either physical edge of the full interval.
    static int CenteredWidth(int width, int left, int right) {
        return Math.max(0, Math.min(width - 2 * left, 2 * right - width));
    }

    static MediaFloorGeometry Floor(int minimum, float aspect) {
        if (!(aspect > 0f) || Float.isInfinite(aspect)) aspect = 1f;
        int height = Math.max(minimum, (int) Math.ceil(minimum / (double) aspect));
        int width = Math.max(minimum, (int) Math.round(height * (double) aspect));
        return new MediaFloorGeometry(width, height);
    }

    static MediaFloorGeometry Fit(int width, int height, int minimum, float aspect) {
        MediaFloorGeometry floor = Floor(minimum, aspect);
        if (width < floor.width || height < floor.height) return null;
        // Keep the limiting pixel edge exact. Rounding height and multiplying
        // it back into width used to strand a pixel outside the MediaView.
        boolean widthBound = width / (double) aspect <= height;
        int fittedHeight = widthBound
                ? (int) Math.ceil(width / (double) aspect) : height;
        int fittedWidth = widthBound
                ? width : (int) Math.ceil(height * (double) aspect);
        return fittedWidth >= minimum && fittedHeight >= minimum
                ? new MediaFloorGeometry(fittedWidth, fittedHeight) : null;
    }

    static MediaFloorGeometry Panel(int width, int bandHeight, int seam,
            int minimum, float aspect, int controlReach, int controlHeight) {
        return Panel(width, bandHeight, seam, minimum, aspect, controlReach,
                controlHeight, true, true, true);
    }

    // Fit creative and configured control lanes as one placement, in safe
    // coordinates. Both stacked and side-media panels use this comparison.
    static MediaFloorGeometry Panel(int width, int bandHeight, int seam,
            int minimum, float aspect, int controlReach, int controlHeight,
            boolean centered, boolean leftControl, boolean rightControl) {
        int left = leftControl ? controlReach : 0;
        int right = rightControl ? controlReach : 0;
        MediaFloorGeometry box = Fit(width, bandHeight - seam, minimum, aspect);
        if (box == null) return null;
        int freeLeft = centered ? (width - box.width) / 2 : 0;
        int freeRight = width - box.width - freeLeft;
        if (freeLeft >= left && freeRight >= right)
            return new MediaFloorGeometry(box.width, box.height, 0, freeLeft);
        MediaFloorGeometry below = Fit(width, bandHeight - seam - controlHeight,
                minimum, aspect);
        int laneWidth = centered ? width - 2 * Math.max(left, right) : width - left - right;
        MediaFloorGeometry beside = Fit(Math.max(0, laneWidth),
                bandHeight - seam, minimum, aspect);
        if (beside != null && (below == null
                || (long) beside.width * beside.height >= (long) below.width * below.height)) {
            return new MediaFloorGeometry(beside.width, beside.height, 0,
                    centered ? (width - beside.width) / 2 : left);
        }
        return below == null ? null : new MediaFloorGeometry(below.width, below.height,
                controlHeight, centered ? (width - below.width) / 2 : 0);
    }
}