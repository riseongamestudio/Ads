# Native layout reference tests

`Cases[].Input` in `cases.json` holds 642 fixture inputs: 72 per full-screen
form, 360 collapsible and 66 in-feed. Check the layout rules against
`Core/Runtime/NativeLayout/NativeLayout.cs`, and enum values against its
definitions. The four capture pixel classes (600x600, 1016x300, 1016x200 and
600x1400) cover density 2.625 (Android/Editor) and 3 (iOS); other sizes use
2.625. Unspecified iOS insets are zero.

For collapsible inputs, the frame height in dp/pt is
`min(screenHeight, max(screenHeight * PanelPercent / 100 + bottomInset, 15 + bottomInset, 32))`:
a 15 dp/pt safe height floor (`PanelFloor`) and a 32 dp/pt floor for the whole
view (`AdMin`). Keep the bottom and both side panel insets, with top zero. Of
the 36 landscape 6% cases, check the 18 `phone-l` inputs at frame height 32 and
bottom inset 6 (safe height 26), and the 18 `ios-l` inputs at frame height 44.12
and bottom inset 20 (safe height 24.12). Only the `phone-l` group is raised by a
floor; `ios-l` keeps its requested height. Expect compact rows for the 30
non-video inputs (`expected=true`) and rejection for the six video inputs
(`expected=false`). At landscape 12%, check compact rows for non-video
creatives. Renderability is unspecified for the other cases.

Golden tests assert explicit expectations independently of the recorded golden
output. Image and video fixtures have a square identity icon, text-only fixtures
have no media or icon; use the synthetic English copy so results reproduce.

`Core/Tests/EditMode/FixedNativeTextMeasure.cs` is the only text measurer these
tests use, on every build target. It uses 0.55 x size per character and 1.3 x
size per line, wraps greedily at spaces, splits overlong words by character, and
returns the full line count, whatever the whole-line height limit. Explicit
newlines start new paragraphs. Empty text or a nonpositive width or size gives
zero lines; a positive width narrower than a character keeps one character per
line.

To compare Editor text with these results: the production renderer takes the
difference between the `topY` of the first and last retained `TextGenerator`
lines, adds the last line's height, and divides by the canvas pixel scale to get
the whole-line height. These tests use the fixed measurer above, not the Editor
font.

Provide Odin for both the runtime and the `RiseOn.Ads.Tests` EditMode assembly;
the tests use NUnit and Newtonsoft JSON. When you write tests, use the internal
access granted by `Runtime/NativeLayout/AssemblyInfo.cs`.

With the Core package in a Unity 6000.7.0f1 sandbox, add
`"testables": ["com.riseon.ads"]` to the sandbox manifest, install
`com.unity.test-framework` 1.9.0 and `com.unity.nuget.newtonsoft-json` 3.2.2,
and provide the normal Core dependencies and a licensed Odin.

Run each target (StandaloneWindows64, Android, iOS) with a finite external
process timeout:

```text
Unity.exe -batchmode -nographics -projectPath <sandbox> -buildTarget <target> -runTests -testPlatform EditMode -assemblyNames RiseOn.Ads.Tests -testResults <outside-repo>/tests-<target>.xml -logFile <outside-repo>/tests-<target>.log
```

Do not add `-quit` to the test runner command. These tests run in the Editor;
selecting a device target does not run a Java or Objective-C port on a device.

Compare `golden.json` with the reference engine, including explicit rejections.
Check the input fields against `NativeLayoutInput`: control state and placement
use `Control` and `ControlLeft`; fill dimensions, insets, assets, copy and
`ReturnWidth` from the fixture or host.

Check the fallback in this order: media at the recipe's text sizes, media at the
final tier, an icon stand-in only when `MediaAspect <= 0` and `IconAspect > 0`,
then Plain at recipe sizes and at the final tier. Each media attempt tries
Side/Stack, then Background for static panel images with safe height of at least
120 dp/pt. Stand-ins use only Side/Stack at recipe sizes, with the same 120 dp/pt
floor on both axes as media; they never use Background. For an image that cannot
fit, expect Plain, not an icon in its place. Keep the identity icon in the
listing, including stand-ins and Plain. Reject video when its media layout cannot
fit.

When both Side and Stack fit, expect Stack for portrait frames and Side for
landscape or square frames, unless the other gives more than 1.2 times the
creative area. With the creative and copy fixed, check each frame size;
increasing both dimensions can change the arrangement more than once. Check that
Stack keeps the 120 dp/pt creative floor before it keeps extra copy, and that
Column listing icons fit their region width.

Check Plain and Background Collapsible/InFeed panels against these rules:

- Anchor Ad/AdChoices to the panel's safe top corners. Put the X or timer below
  its own mark. Keep equal left and right corner exclusions, reserving both
  possible control positions when a control is present.
- At each content-shedding limit, test full-width content centered on the whole
  panel against both corner exclusions. If it clears them, center that same
  content below the corner band. Otherwise try a full-height centered band
  between the corners, then full width centered below them. Check all regions
  before raising the shedding limit.
- Limit the Background listing height to half the safe height. Keep the sharp
  image clear of both possible control positions, including the inactive side.
- For Plain with safe height below 120 dp/pt, check one Row between the corner
  groups. Center marks vertically when there is no control or the control is
  beside its mark. Check controls below marks when the safe height is at least
  32 dp/pt, and beside them below that.

For compact geometry, interpolate mark height / gap / control size from
18 / 4 / 30 to 15 / 2 / 15 dp/pt as the safe height falls from 52 to 32 dp/pt.
Below 32, check a 15 dp/pt control 2 dp/pt right of Ad or left of AdChoices, zero
vertical row padding, 11 sp/pt text, and a row-height CTA and identity icon when
present. At greater heights, check that padding yields to the CTA and Row icons
shrink before content is shed. Keep a mark gap between each corner group and the
row area; assess content area bounds separately from text positions.

For full-screen Plain layouts with safe height of at least 120 dp/pt, check the
marks above the centered listing and a control at the safe area corner. For app
open, check `HasControl=false` and the return pill as the exit; host captures
show a spinner while waiting and a chevron when ready, without an X. For Side,
check `Media` across the whole column including insets, and `Creative` centered
in its safe part. Anchor Side and Stack marks to the sharp creative's top
corners, stand-ins included, and keep sharp creatives clear of frame curves.

For text fallbacks, every attempt keeps the identity icon. Ordinarily the
headline keeps its first 25 characters plus an ellipsis, or the whole headline if
shorter. At the final tier, check retained text at 11 sp/pt and a labeled CTA
padding of 8 dp/pt per side. Positive text widths below the ordinary listing
floor are allowed. If the ordinary attempts within that tier fail, check a
squeezed Row with `HeadlineScroll` / `ActionScroll` as needed: the headline
scrolls on one line and the CTA keeps a text label. Check scrolling with timed
renderer checks. The recorded golden has no true scrolling flags, so agreeing
with it does not cover scrolling.

See [`tools/native-layout/README.md`](https://github.com/riseongamestudio/Ads/blob/6218b5a719053249f038dfeabb49d2eaeee2db63/tools/native-layout/README.md)
for capture evidence and the checker's limits. Golden agreement shows that the
solver reproduces its results. Compare public doubles within 0.01, and enums,
flags, counts and reason strings exactly; check the source SHA-256 separately.
Fail on unexpected matrix exceptions. The creative corner test checks renderable
`HasMedia` results with positive radius; assess other inputs and renderer
behavior separately. Check argument tests for null exceptions and `invalid-input`
on nonfinite or negative dimensions, insets, aspects and ReturnWidth, plus zero
frame dimensions; require finite, empty rejection geometry for those cases.

`tools/native-layout/run_java.py` first compiles the Java port alone with
`javac --release 8`, matching the Java 8 level of the Android library, then
compiles the test harness and compares all 642 cases with the golden output.

Golden generation is explicit and separate from the tests. In the sandbox, set
`NATIVE_LAYOUT_GOLDEN` to an output file outside the repo, then run:

```text
Unity.exe -batchmode -nographics -projectPath <sandbox> -executeMethod RiseOn.Ads.Tests.NativeLayoutGoldenTests.GenerateGolden -quit -logFile <outside-repo>/golden.log
```

Review the output before you copy it into this directory. The generator uses the
real reference engine and the same fixed measurer as the tests. When the
environment variable is unset, it writes beside `cases.json`.

To render the checked-in inputs and golden with Pillow, run from the Ads repo
root:

```text
python tools/native-layout/wireframe.py
```

Inspect `riseon-native-layout/wire` in the system temporary folder (or the
`--output` folder): 642 case PNGs at 2x, five form contact sheets, and HTML and
JSON indexes. Read geometry at 2 pixels per dp/pt, with an 8 dp/pt canvas margin
around the input frame. For failed cases, inspect the kept shell geometry and the
engine's reason. The labels annotate asset rectangles and kept line counts; they
do not simulate a platform font. Assess captures of the production renderer
separately from these wireframes.
