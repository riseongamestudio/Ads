# Native layout ports

`Core/Runtime/NativeLayout/NativeLayout.cs` is the reference. Do not edit it from a port change.
The Java and Objective-C solvers have no view or advertising SDK dependencies. Their enum
ordinals, constants, recipes, function names and comments follow the reference.

Regenerate with `python tools/native-layout/port.py`, then
`python tools/native-layout/objc_port.py`. Run both golden suites after regeneration:

```text
python tools/native-layout/run_java.py
bash tools/native-layout/run_objc.sh
```

The Java runner uses Unity 6000.3.19f1's JDK and cached JUnit 4.13.2, Hamcrest 1.3 and Gson
2.10.1 jars. The Objective-C runner uses the Mac's clang and Foundation; build output stays
under `/Volumes/SSD/BuildCache/native/`. Both cover every case, compare every result field,
and compare all rectangle edges within 0.01. Fixed text metrics belong only to tests.

Production text metrics live beside the renderers: Android's `NativeTextMeasure` shares its
typeface and StaticLayout settings with TextView; iOS's `RANNativeTextMeasure` shares its
UIFont and line-height attributes with UILabel; Editor's `EditorNativeTextMeasure` shares
its font, style and TextGenerator settings with the preview text.

`wireframe.py` draws recorded JSON rectangles; it does not test the production renderers.
