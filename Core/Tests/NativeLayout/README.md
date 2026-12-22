# Native layout reference tests

Maintainers use `Cases[].Input` in `cases.json` for 642 fixture inputs: 72 per
full-screen form, 360 collapsible inputs and 66 in-feed inputs. Check layout rules
against `Core/Runtime/NativeLayout/NativeLayout.cs` and enum values against its
definitions. The four capture pixel classes (600x600, 1016x300, 1016x200 and 600x1400)
cover both density 2.625 (Android/Editor) and 3 (iOS); additional sizes use 2.625.
Unspecified iOS insets are zero. Maintainers checking collapsible inputs should
resolve frame height in dp/pt as
`min(screenHeight, max(screenHeight * PanelPercent / 100 + bottomInset, 15 + bottomInset, 32))`:
use a 15 dp/pt safe-height floor (`PanelFloor`) and a 32 dp/pt whole-view floor (`AdMin`).
Retain the bottom and both side panel insets, with top zero. For the 36
landscape-screen 6% cases, check the 18 `phone-l` inputs at frame height 32 and
bottom inset 6 (safe height 26), and the 18 `ios-l` inputs at frame height 44.12
and bottom inset 20 (safe height 24.12). Only the `phone-l` group is raised by a
floor; the `ios-l` group keeps its requested height. Expect compact rows for the
30 non-video inputs (`expected=true`) and rejection for the six video inputs
(`expected=false`); at landscape 12%, check compact rows for non-video creatives.
Renderability is unspecified for the other cases. Golden tests
assert explicit expectations independently of the recorded golden output.
Maintainers check image/video fixtures with their square identity icon and
text-only fixtures without media or icon; use the synthetic English copy for
reproducibility.

`Core/Tests/EditMode/FixedNativeTextMeasure.cs` is the only text measurer used by these tests
on every selected build target. It uses 0.55 x size per character and 1.3 x size
per line, wraps greedily at spaces, splits overlong words by character, and
returns the full line count independently of the whole-line height limit.
Explicit newlines start new paragraphs. Empty text or nonpositive width/size
returns zero lines; a positive sub-character width keeps one character per line.

For maintainers comparing Editor text with these fixed-metric results, the
production renderer takes the difference between the first and last retained
`TextGenerator` lines' `topY`, adds the last line's height, and divides by the canvas
pixel scale to get whole-line height. These tests use the fixed measurer above,
not the Editor font measurer.

Maintainers provide Odin for both the runtime and the `RiseOn.Ads.Tests` EditMode
assembly; the tests use NUnit and Newtonsoft JSON. Use the internal-engine access
granted by `Runtime/NativeLayout/AssemblyInfo.cs` when writing tests.

With the Core package in a Unity 6000.7.0f1 sandbox, enable package tests with
`"testables": ["com.riseon.ads"]` in the sandbox manifest, install
`com.unity.test-framework` 1.9.0 and `com.unity.nuget.newtonsoft-json` 3.2.2,
and provide the normal Core dependencies and licensed Odin installation.

Run each selected target (StandaloneWindows64, Android, iOS) with a finite
external process timeout:

```text
Unity.exe -batchmode -nographics -projectPath <sandbox> -buildTarget <target> -runTests -testPlatform EditMode -assemblyNames RiseOn.Ads.Tests -testResults <outside-repo>/tests-<target>.xml -logFile <outside-repo>/tests-<target>.log
```

Do not add `-quit` to the test-runner command. These tests run in the Editor;
selecting a device target does not run a Java or Objective-C port on a device.

Maintainers compare `golden.json` with the reference engine, including explicit
rejections. Check the input fields against `NativeLayoutInput`: control state and
placement use `Control` and `ControlLeft`; populate dimensions, insets, assets,
copy and `ReturnWidth` from the fixture or host.

Maintainers check fallback in this order: media at recipe text sizes, media at
the final tier, an icon stand-in only when `MediaAspect <= 0` and `IconAspect > 0`,
then Plain at recipe sizes and the final tier. Each media attempt tries
Side/Stack, then Background for static panel images with safe height at least
120 dp/pt. Stand-ins use only Side/Stack at recipe sizes and the same 120 dp/pt
floor on both axes as media; exclude stand-ins from Background. For an image
that cannot fit, check Plain rather than an icon substitution. Keep the identity
icon in the listing, including stand-ins and Plain. Reject video when its media
layout cannot fit.

When both Side and Stack fit, maintainers check Stack for portrait frames and
Side for landscape or square frames, unless the other yields more than 1.2 times
the creative area. With creative and copy fixed, check each frame size;
increasing both dimensions can change the arrangement more than once. Check Stack preserving the 120 dp/pt
creative floor before retaining extra copy, and Column listing icons fitting
their region width.

Maintainers check Plain and Background Collapsible/InFeed panels against these
rules:

- Anchor Ad/AdChoices to the panel's safe top corners. Place X/timer below its
  own mark. Keep equal left/right corner exclusions, reserving both possible
  control positions when a control is present.
- At each content-shedding limit, test full-width content centered on the whole
  panel against both corner exclusions. If it clears them, center that same
  content below the corner band. Otherwise try a full-height centered band
  between the corners, then full width centered below them. Check all regions
  before raising the shedding limit.
- Limit Background listing height to half the safe height. Keep the sharp image
  clear of both possible control positions, including the inactive side.
- For Plain safe height below 120 dp/pt, check one Row between corner groups.
  Center marks vertically when no control is present or the control is beside
  its mark. Check controls below marks at safe height at least 32 dp/pt and
  beside them below that threshold.

Maintainers checking compact geometry interpolate mark height / gap / control
size from 18 / 4 / 30 to 15 / 2 / 15 dp/pt as safe height falls from 52 to 32 dp/pt.
Below 32, check a 15 dp/pt control 2 dp/pt right of Ad or left of AdChoices, zero
vertical row padding, 11 sp/pt text, and row-height CTA/identity icon when present.
At greater heights, check padding yielding to the CTA and smaller Row icons
before content shedding. Keep a mark gap between each corner group and the row
area; assess content-area bounds separately from text positions.

Maintainers check full-screen Plain layouts with safe height at least 120 dp/pt
for marks above the centered listing and a control at the safe-area corner.
For app open, check `HasControl=false` and the return pill as the exit; host
captures show a spinner while waiting and a chevron when ready, without an X.
For Side, check `Media` across the whole column including insets, and `Creative`
centered in its safe portion. Anchor Side/Stack marks to the sharp creative's
top corners, including stand-ins, and keep sharp creatives clear of frame curves.

Maintainers checking text fallbacks retain the identity icon in every attempt.
Check ordinary headline retention of the first 25 characters plus an ellipsis,
or the complete shorter headline. At the final tier, check 11 sp/pt retained
text and labeled CTA desired padding of 8 dp/pt per side. Allow positive text
widths below the ordinary listing floor. If ordinary attempts within that tier
fail, check a squeezed Row with `HeadlineScroll`/`ActionScroll` as needed: the
headline uses one scrolling line and the CTA keeps a text label. Use timed
renderer checks for scrolling. The recorded golden has no true scrolling flags;
its agreement does not establish scrolling coverage.

Maintainers use [`tools/native-layout/README.md`](https://github.com/riseongamestudio/Ads/blob/6218b5a719053249f038dfeabb49d2eaeee2db63/tools/native-layout/README.md)
for capture evidence and checker limits. Treat golden agreement as solver
reproducibility evidence. Compare public doubles within 0.01 and enums, flags,
counts and reason strings exactly; check source SHA-256 separately. Fail
unexpected matrix exceptions. The creative-corner test checks renderable
`HasMedia` results with positive radius; assess additional inputs and renderer
behavior separately. Check argument tests for null exceptions and `invalid-input`
on nonfinite or negative dimensions, insets, aspects and ReturnWidth, plus zero
frame dimensions; require finite, empty rejection geometry for those cases.

`tools/native-layout/run_java.py` first compiles the Java port alone with
`javac --release 8`, matching the Android library’s Java 8 compilation level,
then compiles the test harness and compares all 642 cases with the golden output.

Golden generation is explicit and separate from tests. In the sandbox, set
`NATIVE_LAYOUT_GOLDEN` to an output file outside the repo, then run:

```text
Unity.exe -batchmode -nographics -projectPath <sandbox> -executeMethod RiseOn.Ads.Tests.NativeLayoutGoldenTests.GenerateGolden -quit -logFile <outside-repo>/golden.log
```

Review that output before copying it into this directory. The generator uses the
actual reference engine and the same fixed measurer as the tests. The default
destination, when the environment variable is unset, is beside `cases.json`.

From the Ads repository root, render the checked-in inputs and golden with Pillow:

```text
python tools/native-layout/wireframe.py
```

Maintainers can inspect `riseon-native-layout/wire` in the system temporary folder (or the `--output` folder):
642 case PNGs at 2x, five form contact sheets, and HTML/JSON indexes. Read geometry
at 2 pixels per dp/pt, with an 8 dp/pt canvas margin around the input frame. For failed
cases, inspect the retained shell geometry and the engine's reason. The diagram
labels annotate asset rectangles and kept line counts; they do not simulate a
platform font. Maintainers assess production renderer captures separately from these wireframes.
