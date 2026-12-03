package com.riseon.ads.admobnative;

final class MediaFloorGeometry {
    final int width;
    final int height;
    final int top;

    private MediaFloorGeometry(int width, int height) {
        this(width, height, 0);
    }

    private MediaFloorGeometry(int width, int height, int top) {
        this.width = width;
        this.height = height;
        this.top = top;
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
        int fittedHeight = Math.max(floor.height,
                Math.min(height, (int) Math.round(width / (double) aspect)));
        int fittedWidth = Math.min(width, (int) Math.round(fittedHeight * (double) aspect));
        return fittedWidth >= minimum && fittedHeight >= minimum
                ? new MediaFloorGeometry(fittedWidth, fittedHeight) : null;
    }

    static MediaFloorGeometry Panel(int width, int bandHeight, int seam,
            int minimum, float aspect, int controlReach, int controlHeight) {
        MediaFloorGeometry box = Fit(width, bandHeight - seam, minimum, aspect);
        if (box == null) return null;
        if ((width - box.width) / 2 >= controlReach) return box;
        // Compare complete placements. Never deduct a strip and then infer
        // its position again from the smaller box, releasing only its top.
        MediaFloorGeometry below = Fit(width, bandHeight - seam - controlHeight,
                minimum, aspect);
        MediaFloorGeometry beside = Fit(Math.max(0, width - 2 * controlReach),
                bandHeight - seam, minimum, aspect);
        if (beside != null && (below == null
                || (long) beside.width * beside.height >= (long) below.width * below.height)) {
            return beside;
        }
        return below == null ? null
                : new MediaFloorGeometry(below.width, below.height, controlHeight);
    }
}