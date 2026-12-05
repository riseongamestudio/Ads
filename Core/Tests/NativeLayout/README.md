# Native layout reference tests

`cases.json` contains 642 inputs: 72 per full-screen form, 360 collapsible inputs,
and 66 in-feed inputs. Forms and controls use the enum values in the reference
engine. The four capture pixel classes (600x600, 1016x300, 1016x200 and 600x1400)
cover both density 2.625 (Android/Editor) and 3 (iOS); additional sizes use 2.625.
Unspecified iOS insets are zero. Collapsible content height is the percentage of the full screen height; its
frame height adds the bottom inset. Panel insets retain the bottom and both side
insets, with top zero. The 36 landscape-screen 6% cases have `expected=false`
and must reject; landscape 12% keeps a compact row for non-video creatives.
Renderability is unspecified for the other cases. Golden tests
assert explicit expectations independently of the recorded golden output.
Image and video creatives also have a square identity icon; text-only has neither
media nor icon. The English copy is synthetic AdMob-style test copy.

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

The neighboring package convention is an Odin-gated `RiseOn.Ads.Tests` EditMode
assembly using NUnit and Newtonsoft JSON. The runtime's existing Odin constraint
still applies. `Runtime/NativeLayout/AssemblyInfo.cs` grants access to the internal
engine without editing its source or exposing a public runtime API.

With the Core package in a Unity 6000.3.19f1 sandbox, enable package tests with
`"testables": ["com.riseon.ads"]` in the sandbox manifest, install
`com.unity.test-framework` 1.6.0 and `com.unity.nuget.newtonsoft-json` 3.2.2,
and provide the normal Core dependencies and licensed Odin installation.

Run each selected target (StandaloneWindows64, Android, iOS) with a finite
external process timeout:

```text
Unity.exe -batchmode -nographics -projectPath <sandbox> -buildTarget <target> -runTests -testPlatform EditMode -assemblyNames RiseOn.Ads.Tests -testResults <outside-repo>/tests-<target>.xml -logFile <outside-repo>/tests-<target>.log
```

Do not add `-quit` to the test-runner command. These tests run in the Editor;
selecting a device target does not run a Java or Objective-C port on a device.

For maintainers checking solver output, `golden.json` records the current reference
engine's output, including explicit layout rejections. Plain layouts center the listing
with a marks line above it, without a separate card. Their control stays at the safe-area corner. Compact and
Background layouts put controls on a tab above the frame; their host includes
the union of Frame and Tab. Stack creative clearance expands the control by 8 dp/pt.
Row identity icons shrink down to 32 dp/pt to preserve name width, and rows try
the smaller icon before shedding content. Icon stand-ins use a 72 dp/pt floor
and retain their identity icon; SDK MediaView uses a 120 dp/pt floor. Stacks
retry the height budget using a one-line headline estimate when the creative would
fall below its floor. The final listing can still retain multiple headline lines.
Side, Stack and Background layouts fit the sharp creative inside the frame's
rounded corners; Ad/AdChoices follow its top corners in every arrangement with a
creative. When a fitted creative corner falls outside the frame curve, all sides
of its region keep at least ceil(0.293 × radius) dp/pt from the frame. Marks anchored
to a rounded frame corner use the same inset on both axes. When a Plain listing
cannot fit its identity icon, it retries without that icon; a stand-in never
replaces its identity icon.
Golden agreement is reproducibility
evidence, not a visual acceptance check. Public result fields compare within
0.01 for doubles and exactly for enums, flags, counts, and reason strings.
Source SHA-256 is checked separately. Unexpected matrix exceptions fail tests.
The creative-corner test independently checks frame curves only for renderable
results with a sharp creative (`HasMedia`) and a positive frame radius from `cases.json`.
This does not guarantee coverage of every input or every Background variant.
Argument tests check null input/measurer exceptions and reject NaN, both infinities
and negative dimensions, insets, aspects and ReturnWidth as
`invalid-input`; zero dimensions also reject. Validation cases start with a
renderable baseline and require an empty, finite rejection result.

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

The default output is `D:/Temp/native_redesign/v3/wire`: 642 case PNGs at 2x,
five form contact sheets, and HTML/JSON indexes. Tab overhang gets extra canvas
above the input frame; the geometry scale remains 2 pixels per dp/pt. Failed
cases retain the shell geometry and display the engine's reason. The diagram
labels annotate asset rectangles and kept line counts; they do not simulate a
platform font. Current renderer verification is reported in
`D:/Temp/native_redesign/v3/B5.md`.
