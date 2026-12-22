# Native layout ports

Maintainers use `Core/Runtime/NativeLayout/NativeLayout.cs` as the reference; keep port edits in sync with it.
The Java and Objective-C solvers have no view or advertising SDK dependencies. Their enum
ordinals, constants, recipes, function names and comments follow the reference.

Maintainers regenerate with `python tools/native-layout/port.py`, then
`python tools/native-layout/objc_port.py`, then run both golden suites:

```text
python tools/native-layout/run_java.py
bash tools/native-layout/run_objc.sh
```

The Java runner uses the JDK that `JAVA_HOME` names and cached JUnit 4.13.2, Hamcrest 1.3 and Gson
2.10.1 jars. The Objective-C runner uses the Mac's clang and Foundation; build output stays
under `/Volumes/SSD/BuildCache/native/`. Both cover every case, compare every result field,
and compare all rectangle edges within 0.01. Fixed text metrics belong only to tests.

Maintainers check production text metrics beside the renderers: Android's
`NativeTextMeasure` shares its typeface and StaticLayout settings with TextView;
iOS's `RANNativeTextMeasure` shares its UIFont and line-height attributes with
UILabel; Editor's `EditorNativeTextMeasure` shares its font, style and
TextGenerator settings with the preview text.

Maintainers use `wireframe.py` to inspect recorded JSON rectangles and production
captures to assess the renderers.

Maintainers generate production capture requests and check evidence with:

```text
python tools/native-layout/capture_matrix.py <outside-repo>/matrix.json
python tools/native-layout/check_captures.py <outside-repo>/captures --output <outside-repo>/invariants.json
```

The checker needs Pillow and NumPy. There are 256 requests per platform: the
216 form/size/orientation/asset/control/theme combinations plus 40 explicit
static-still fixtures for collapsible Background/veil coverage. A served video
remains video in the ordinary matrix; static-still fixtures are labeled separately.
Golden agreement and renderability rejections are distinct from capture passes.

Each PNG has a JSON sidecar containing the complete engine `input` and `result`,
pixel `scale`, full window `screen`, real `safeInsets`, surface `origin` and `top`,
actual `views` in engine coordinates, measured drawn `texts`, and `surfaceColor`.
Text evidence includes line advances excluding undrawn trailing whitespace,
the whole-line count, overflow status, and final-line/SDK ellipsis evidence.
Maintainers check inputs against `NativeLayoutInput`: use `Control` and
`ControlLeft` for control state and placement, plus dimensions, insets, assets,
copy and `ReturnWidth` supplied by the host. Check media at recipe text sizes,
then the final tier; try an icon stand-in only when `MediaAspect <= 0` and `IconAspect > 0`,
then Plain at recipe sizes and the final tier. Stand-ins use only Side/Stack at
recipe sizes with the same 120 dp/pt floor on both axes as media; exclude them
from Background and keep the listing icon. For an image that cannot fit, check
Plain rather than an icon substitution. Reject video when no media layout fits.
At each media tier, check Side/Stack before Background; allow Background only
for static Collapsible/InFeed images with safe height at least 120 dp/pt.

When both Side and Stack fit, maintainers check Stack for portrait frames and
Side for landscape or square frames, unless the other yields more than 1.2 times
the creative area. With creative and copy fixed, check each frame size;
increasing both dimensions can change the arrangement more than once. Check Stack preserving the 120 dp/pt
creative floor before retaining extra copy, and Column listing icons fitting
their region width.

Maintainers checking Plain and Background Collapsible/InFeed panels should:

- Anchor Ad/AdChoices to the panel's safe top corners, with X/timer below its own
  mark. Keep equal corner exclusions and reserve both control positions when a
  control is present, including the side opposite the visible control.
- At each content-shedding limit, test full-width content centered on the whole
  panel against both corner exclusions. If it clears them, center that same
  content below the corner band. Otherwise try a full-height centered band
  between the corners, then full width centered below them. Check all regions
  before raising the shedding limit.
- Check Background listing height at most half the safe height and sharp images
  clear of both possible control positions.
- Check compact Plain safe height below 120 dp/pt as one Row between corner
  groups. Center marks vertically when no control is present or it sits beside
  its mark. At safe heights at least 32 dp/pt, check control below mark; below
  that threshold, check it right of Ad or left of AdChoices.

Maintainers checking compact sizes interpolate mark height / gap / control size
from 18 / 4 / 30 to 15 / 2 / 15 dp/pt over safe heights 52 down to 32 dp/pt. Below
32, check zero vertical padding, 11 sp/pt text and row-height CTA/icon sizing.
Keep a mark gap between each corner group and the row area. Check badge text,
control glyphs and countdown digits scaling with their rectangles. For host
sizing, distinguish the 15 dp/pt safe-height floor (`PanelFloor`) from the
32 dp/pt whole-view floor (`AdMin`).

Maintainers check Side blur over the entire media column, including insets,
with the sharp creative centered in its safe portion. Anchor Side/Stack marks
to the sharp creative's top corners, including stand-ins. For full-screen Plain
layouts with safe height at least 120 dp/pt, check marks above the listing and
controls at the safe-area corner. For app open, check the one-line “Continue to
app” exit pill, spinner during the wait and chevron afterward, without an X.

Maintainers checking listing fallbacks retain input identity icons and try
smaller Row icons before content shedding. At the final tier, check 11 sp/pt
retained text, labeled CTA padding of 8 dp/pt per side and positive text widths
below the ordinary listing floor. Check headline retention of its first
25 characters plus an ellipsis, or the complete shorter headline, in ordinary
attempts. For squeezed final-tier rows, check one-line `HeadlineScroll` and
text-label `ActionScroll` when needed, including movement over time. The recorded
golden has no true scrolling flags; assess this branch with separate inputs.

Maintainers check the Core rewarded Editor stub separately from the native
capture matrix: countdown completion calls `OnRewarded` once and shows a centered
Google-style end card over a blurred, darkened store page, with a “Reward granted ✕”
close pill and no Ad badge on the card. Check moving video bubbles and synthesized
music pausing with the countdown, plus the sound button muting audio. Check
creative blur with a 48-pixel long-side sample, radius 2 and three box-blur passes.
Maintainers validate SDK video taps opening the store/link on device. In Editor,
use Install for the Core rewarded stub's mediation URL and CTA for the AdMob Native
preview URL. Check click handlers separately: the rewarded video and Native
preview creative/icon surfaces have no URL click handler.

Maintainers use `check_captures.py` for visible marks, text evidence, one-line
return chrome, app-open contrast, one-pixel geometry agreement and fullscreen
bounds. Its control-clearance check allows 2–4 dp/pt vertical mark/control stacks
with horizontal overlap and same-Y side-by-side pairs; require at least 8 dp/pt
clearance for other pairs. Retain the PNG, truthful sidecar and every failure.
For scrolling text, the checker applies line-width and ellipsis rules without
reading `HeadlineScroll`/`ActionScroll`; record incompatible failures as checker
limitations with a separate timed visual assessment. Do not count a failing
capture as a pass or fabricate text evidence. Missing evidence fails; report
rejections separately from passes. Rotate raw iOS framebuffers into UIKit window
orientation before checking, preserving engine rectangles and pixel scale.
